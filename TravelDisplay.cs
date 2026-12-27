using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        List<GearReport> account;
        int accountRead;
        bool readingAccount;
        string accountError;
        async void ScanAccount(){
            if(active==null || testing || feed==null)return;
            int request=++accountRead;var owner=active;var folder=feed.Folder;
            readingAccount=true;accountError=null;
            List<GearReport> found=null;
            try{found=await System.Threading.Tasks.Task.Run(()=>GearReport.Account(folder,owner.Server));}
            catch(Exception){if(request==accountRead)accountError="Couldn’t read the reports folder.";}
            if(request!=accountRead || active!=owner || closed)return;
            account=found;readingAccount=false;
            if(page==10 && tool!=null && tool.Title=="Account inventory")DrawTool(false);
        }
        void AccountPage(){
            string mode="All items",who="All characters";
            if(account==null)ScanAccount();
            Navigate("Account inventory",()=>{
                if(!HasPlayer())return;
                var reports=account??new List<GearReport>();
                var opt=ActivityOptions;
                Pick(mode,mode,new[]{"All items","Duplicate stacks","Project supplies","Storage space","Transfers"},v=>mode=v);
                Pick(who,who,new[]{"All characters"}.Concat(reports.Select(g=>g.Character)),s=>who=s);
                LootAction("Refresh",false,()=>{ReadInventory();ScanAccount();DrawTool(false);});
                var owners=reports.Where(g=>who=="All characters" || g.Character==who).ToList();
                if(mode=="Transfers"){
                    ToolList(opt.Transfers.Where(t=>(who=="All characters" || t.Owner==who) && (MatchesTool(t.Owner) || MatchesTool(ItemName(t.Item)))),t=>{
                        var row=new DockPanel();
                        var remove=Chip("×",false,()=>{opt.Transfers.Remove(t);RepaintActivity();});
                        remove.ToolTip="Remove from transfer list";DockPanel.SetDock(remove,Dock.Right);row.Children.Add(remove);
                        var check=new CheckBox{Content=LootLine(ItemName(t.Item)+" ×"+Num(t.Count)+"   ·   "+t.Owner+" → "+active.Name,13,t.Done?green:Surface("TextInk")),IsChecked=t.Done,Margin=new Thickness(1,5,2,4)};
                        check.Click+=delegate{t.Done=check.IsChecked==true;RepaintActivity();};row.Children.Add(check);
                        LootRows.Children.Add(row);
                    },"Select an item on another character to plan a transfer.");
                    Foot("This is a checklist. Move the items yourself in game.");return;
                }
                if(readingAccount)Detail("Reading same-server reports…");
                if(accountError!=null)Detail(accountError,gold);
                if(reports.Count==0){if(!readingAccount)LootMessage("Export a storage JSON report on each character on "+active.Server+".");return;}
                Detail(Joined(active.Server,Num(owners.Count)+" reports","To "+active.Name),gold);
                if(mode=="Storage space"){
                    foreach(var g in owners){
                        Section(Joined(g.Character,EventTime(SecondsAt(g.At))));
                        foreach(var place in g.UsedSlots.Keys.Union(g.Capacity.Keys).OrderBy(p=>p).Where(p=>MatchesTool(Discovery.Vault(p)))){
                            int used,cap;g.UsedSlots.TryGetValue(place,out used);
                            bool known=g.Capacity.TryGetValue(place,out cap);
                            bool fixedSize=!known && World.Slots.TryGetValue(place,out cap);
                            Detail(Joined(Discovery.Vault(place),Num(used)+" stacks",known?Num(Math.Max(0,cap-used))+" free":fixedSize?Num(Math.Max(0,cap-used))+" free (est.)":"Capacity unknown"));
                        }
                    }
                    Foot("Fixed vault estimates use the game catalog. Other free space requires a reported capacity.");return;
                }
                var needs=mode=="Project supplies"?ShoppingShortages().Where(x=>x.Id>0).ToDictionary(x=>x.Id,x=>x.Missing):new Dictionary<int,long>();
                var total=reports.SelectMany(g=>g.Stacks).GroupBy(p=>p.Key).ToDictionary(g=>g.Key,g=>g.Sum(p=>p.Value));
                var entries=owners.SelectMany(g=>g.Owned.Select(k=>new{Owner=g,Id=k.Key,Count=k.Value,Name=ItemName(k.Key)}))
                    .Where(x=>(mode!="Project supplies" || needs.ContainsKey(x.Id) && x.Owner.Character!=active.Name) &&
                        (mode!="Duplicate stacks" || total[x.Id]>1) && (MatchesTool(x.Name) || MatchesTool(x.Owner.Character) ||
                        x.Owner.Places[x.Id].Keys.Any(p=>MatchesTool(Discovery.Vault(p)))))
                    .OrderBy(x=>x.Name).ThenBy(x=>x.Owner.Character);
                ToolList(entries,x=>{
                    var g=x.Owner;
                    var places=String.Join(", ",g.Places[x.Id].Select(p=>Discovery.Vault(p.Key)+" ×"+Num(p.Value)));
                    string need=needs.ContainsKey(x.Id)?"Need "+Num(needs[x.Id]):g.Stacks[x.Id]+(g.Stacks[x.Id]==1?" stack":" stacks");
                    LootRow(x.Name,"×"+Num(x.Count),Joined(g.Character,need,places,EventTime(SecondsAt(g.At))),()=>{
                        if(g.Character==active.Name)ItemDetails(x.Id);
                        else TransferPage(g,x.Id,needs.ContainsKey(x.Id)?needs[x.Id]:x.Count);
                    },x.Id);
                },mode=="Project supplies"?"No matching supplies on alts. Check your saved shopping lists and reports.":"No matching stacks.");
                Foot("Latest export per character. Shared vaults may appear in more than one report. Select an alt’s item to plan a transfer.");
            },"Item, owner or storage");
        }
        void TransferPage(GearReport g,int item,long desired){
            Navigate("Plan transfer",()=>{
                var list=ActivityOptions.Transfers;
                var existing=list.FirstOrDefault(t=>t.Owner==g.Character && t.Item==item);
                LootHeading(ItemName(item),g.Character+" → "+active.Name,item);
                foreach(var place in g.Places[item])Detail(Discovery.Vault(place.Key)+"   ×"+Num(place.Value));
                int max=(int)Math.Min(999999999,g.Count(item));
                ToolNumber("Quantity",(int)Math.Min(max,existing==null?desired:existing.Count),1,max,n=>{
                    if(existing==null){existing=new Transfer{Owner=g.Character,Item=item};list.Add(existing);}
                    existing.Count=n;existing.Done=false;Remember();ToolBack();
                },existing==null?"Add":"Save");
                LootAction("Item details",false,()=>ItemDetails(item));
                Foot("Check binding restrictions before moving equipment. Find the checklist under Transfers.");
            });
        }
        sealed class ChatHit {internal string Channel,Body,Match;internal long At;}
        readonly List<ChatHit> chatLines=new List<ChatHit>();
        long chatRedraw;
        bool chatChanged,entryHistoryVisible;
        IEnumerable<string> TradeNeeds(){
            return ShoppingShortages().SelectMany(s=>s.Id>0?new[]{s.Id}:s.Options).Distinct().Select(ItemName);
        }
        void ChatArrived(Character ch,string channel,string line,long at){
            if(ch!=active || at<=0 || !ActivityOptions.Monitor || String.IsNullOrWhiteSpace(line))return;
            var opt=ActivityOptions;
            string match=opt.Watch(channel,line,MyGoals().Where(g=>active.Loot.Count(g)<g.Amount).Select(g=>ItemName(g.Type)),
                channel=="Trade" && opt.Missing?TradeNeeds():Enumerable.Empty<string>());
            chatLines.Insert(0,new ChatHit{Channel=channel,Body=line,At=at,Match=match});chatChanged=true;
            if(chatLines.Count>500)chatLines.RemoveAt(chatLines.Count-1);
            if(match==null || Math.Abs(at-SecondsAt(DateTime.Now))>60)return;
            EnqueueRule(new AlertRule{Kind=channel+"   ·   "+match,Sound=opt.Sound,Color=opt.Color,Seconds=6},line.Length<=140?line:line.Substring(0,137)+"…");
        }
        void ChatPage(){
            string channel="All channels";bool setup=active==null || !ActivityOptions.Monitor,only=true;
            Navigate("Chat alerts",()=>{
                if(!HasPlayer())return;
                var opt=ActivityOptions;
                LootAction(setup?"History":"Settings",false,()=>{setup=!setup;DrawTool();});
                LootAction(opt.Monitor?"Stop watching":"Start watching",opt.Monitor,()=>{opt.Monitor=!opt.Monitor;if(!opt.Monitor)chatLines.Clear();RepaintActivity();});
                entryHistoryVisible=!setup;
                Vis("ToolSearchBar",!setup);
                if(!setup){
                    Pick(channel,channel,new[]{"All channels","Trade","Global","Party","Guild","Nearby","Help","LFG","LookingForGroup"},s=>channel=s);
                    LootAction(only?"Matches":"All messages",only,()=>{only=!only;tool.Index=0;DrawTool();});
                    LootAction("Clear",false,()=>{chatLines.Clear();DrawTool();});
                    ToolList(chatLines.Where(l=>(!only || l.Match!=null) && (channel=="All channels" || channel==l.Channel) &&
                        (MatchesTool(l.Body) || MatchesTool(l.Match))),l=>{
                        Detail(Joined(LootTime(l.At).ToString("HH:mm:ss"),l.Channel,l.Match),l.Match==null?HintInk:gold);Detail(l.Body);
                    },opt.Monitor?"Waiting for new messages. Switch to All messages to see more.":"Select Start watching to start a new history.");
                    Foot("Up to 500 messages in memory. Clears on character switch, exit or turning off.");return;
                }
                Detail(opt.Monitor?"Watching new channel messages. Whispers are excluded.":"Select Start watching to receive local alerts.",gold);
                Section("Words or phrases");
                var box=EntryBox("",64);
                Action add=()=>{
                    string word=box.Text.Trim();
                    if(word.Length==0 || opt.Words.Contains(word,StringComparer.OrdinalIgnoreCase))return;
                    opt.Words.Add(word);RepaintActivity();
                };
                box.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){e.Handled=true;add();}};
                var chips=new WrapPanel();chips.Children.Add(Chip("Add word",true,add));
                foreach(string w in opt.Words)chips.Children.Add(Chip(w+" ×",false,()=>{opt.Words.Remove(w);RepaintActivity();}));
                LootRows.Children.Add(chips);
                Section("Other matches");
                WindowCheck("Trade • Wishlist",opt.Wish,b=>opt.Wish=b);
                WindowCheck("Trade • Missing materials",opt.Missing,b=>opt.Missing=b);
                WindowCheck("Trade • Skill books",opt.Books,b=>opt.Books=b);
                WindowCheck("Group recruitment",opt.Groups,b=>opt.Groups=b);
                Pick(colorNames[opt.Color],colorNames[opt.Color],colorNames,s=>{opt.Color=Array.IndexOf(colorNames,s);Remember();});
                Pick(soundNames[opt.Sound],soundNames[opt.Sound],soundNames,s=>{opt.Sound=Array.IndexOf(soundNames,s);Remember();});
                LootAction("Test",false,()=>ShowRule(new AlertRule{Kind="Trade",Sound=opt.Sound,Color=opt.Color},"A watched item is for sale.",true));
                Foot("Only watchwords and preferences are saved. History stays in memory.");
            },"Search live history");
        }
        List<TripStop> BuildTrip(){
            var tasks=new List<TripStop>();
            var journal=MyJourney;
            var opts=ActivityOptions;
            if(journal!=null){
                foreach(var q in journal.Active.Select(Journey.Quest).Where(q=>q!=null)){
                    if(Plans.Tasks.Any(t=>t.Kind=="Quest" && t.Key==q.Key && t.Done))continue;
                    tasks.Add(new TripStop{Key="Q"+q.Key,Area=LocationName(Place(q)),Title=q.Name,Hint=Joined("Quest",Who(q)),Open=()=>QuestPage(q)});
                }
                foreach(var d in Deliveries()){
                    var q=d.Quest;
                    if(Plans.Tasks.Any(t=>t.Kind=="Order" && t.Key==q.Key && t.Done))continue;
                    tasks.Add(new TripStop{Key="O"+q.Key,Area=LocationName(Place(q)),Title=q.Name,Hint=Joined("Deliver",q.Delivery,GoodsLabel(d)),Open=()=>OrderPage(q)});
                }
                foreach(var key in Plans.Favorites.Concat(Plans.Tasks.Where(t=>t.Kind=="NPC" && !t.Done).Select(t=>t.Key)).Distinct()){
                    Contact n;if(!journal.People.TryGetValue(key,out n))continue;
                    var gift=n.GiftIdeas(storage);
                    tasks.Add(new TripStop{Key="G"+key,Area=LocationName(n.Area),Title=n.Name,
                        Hint=gift.Count>0?"Gift • "+ItemName(gift[0]):"Visit • Check gift ideas",Open=()=>FriendPage(key)});
                }
            }
            var current=CurrentPlace()??"";
            foreach(var supply in ShoppingShortages().Where(x=>x.Id>0)){
                var places=SupplyPlaces(supply.Id);
                var area=places.Keys.OrderByDescending(x=>x==current).ThenByDescending(x=>tasks.Any(t=>t.Area==x))
                    .ThenByDescending(x=>opts.Teleports.Contains(x)).ThenBy(x=>x).First();
                tasks.Add(new TripStop{Key="S"+supply.Id,Area=area,Title=ItemName(supply.Id)+" ×"+Num(supply.Missing),
                    Hint="Collect • "+places[area],Open=()=>ItemDetails(supply.Id)});
            }
            foreach(var t in tasks)t.Done=opts.Stops.Contains(t.Key);
            return TripStop.Route(tasks,current,opts.Teleports);
        }
        void TripPage(){
            bool done=false;string filter="Everything";
            Navigate(TripWindow,()=>{
                if(!HasPlayer())return;
                var opt=ActivityOptions;
                var all=BuildTrip();
                Pick(filter,filter,new[]{"Everything","Quests","Deliveries","Shopping","Gifts"},s=>filter=s);
                LootAction("Teleports",false,TeleportPage);
                LootAction("Window",FieldEnabled(TripWindow),()=>WindowSettings(TripWindow,-1));
                LootAction(done?"Show open":"Show all",done,()=>{done=!done;DrawTool();});
                var rows=all.Where(t=>(done || !t.Done) && (filter=="Everything" || t.Key[0]==(filter=="Deliveries"?'O':filter[0])) &&
                    (MatchesTool(t.Area) || MatchesTool(t.Title) || MatchesTool(t.Hint))).ToList();
                if(opt.Stops.Count>0)LootAction("Reset checks",false,()=>{opt.Stops.Clear();RepaintActivity();});
                Detail(Joined("Start • "+LocationName(CurrentPlace()),rows.Select(t=>t.Area).Distinct().Count()+" stops",rows.Count+" tasks"),gold);
                if(rows.Count==0)Detail("Add quests, orders, shopping lists or favorite NPCs. Completed tasks disappear from the open route.");
                foreach(var group in rows.GroupBy(t=>t.Area)){
                    if(!Fold(Joined(group.Key,group.First().Via),group.Count(),rows.Count<32 || group.Key==rows[0].Area || tool.Query!=""))continue;
                    foreach(var task in group){
                        var row=new DockPanel();
                        var check=new CheckBox{IsChecked=task.Done,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(2,0,9,0),ToolTip="Done for this trip"};
                        check.Click+=delegate{if(!opt.Stops.Remove(task.Key))opt.Stops.Add(task.Key);RepaintActivity();};
                        DockPanel.SetDock(check,Dock.Left);row.Children.Add(check);
                        var body=new StackPanel();body.Children.Add(CardLabel(task.Title,13.5,task.Done?HintInk:Surface("TextInk"),true));
                        body.Children.Add(LootLine(task.Hint,12,HintInk));
                        var button=new Button{Content=body,Style=(Style)win.FindResource("MenuChoice"),Background=Surface("CardBrush"),Margin=new Thickness(0,2,0,2)};
                        button.Click+=delegate{task.Open();};row.Children.Add(button);LootRows.Children.Add(row);
                    }
                }
                Foot("Suggested order by zone connections. Quests update from logs and supplies from exports. Check off gifts and visits yourself.");
            },"Zone, errand, NPC or item");
        }
        void TeleportPage(){
            Navigate("Known teleports",()=>{
                var known=ActivityOptions.Teleports;
                Detail("Select the destinations you can teleport to. Each counts as one step from any zone.");
                foreach(var place in World.Roads.Keys.Where(MatchesTool).OrderBy(x=>x))
                    WindowCheck(place,known.Contains(place),b=>{if(b)known.Add(place);else known.Remove(place);adventureRevision++;});
                Foot("The planner does not check reagents, cooldowns or travel restrictions.");
            },"Find a destination");
        }
        void DrawTrip(FieldPanel panel){
            var tasks=BuildTrip().Where(t=>!t.Done).ToList();
            panel.Label.Text="Trip planner   ·   "+tasks.Count+" left";
            if(tasks.Count==0)panel.Body.Children.Add(PanelButton("Plan a trip","›",TripPage));
            foreach(var group in tasks.Take(5).GroupBy(t=>t.Area)){
                panel.Body.Children.Add(LootLine(Joined(group.Key,group.First().Via),12.5,gold,true));
                foreach(var t in group)panel.Body.Children.Add(PanelButton(t.Title,"›",t.Open));
            }
        }
    }
}
