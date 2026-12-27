using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        Journey MyJourney {get{return active==null?null:active.Report==null?active.Events.Partial:active.Report.Journal;}}
        AdventurePrefs Plans {get{return prefs.Field.Adventure(active.Key);}}
        string Snapshot(bool stock){
            string sheet=active.Report==null?(MyJourney==null?"No character report":"Log entries only"):"Character  "+active.Report.At.ToString("MMM d, HH:mm",US);
            return sheet+(stock?(storage==null?"   ·   No storage report":"   ·   "+StockAge):"");
        }
        bool HaveBook(){
            if(!HasPlayer())return false;
            if(MyJourney!=null)return true;
            LootMessage("No matching character sheet. Export a character report in game or enable automatic reports on zone entry.");
            LootAction("World Guide",false,()=>Universal(""));
            return false;
        }
        void Pick(string label,string selected,IEnumerable<string> values,Action<string> apply){
            Button button=null;
            button=Chip(label+"  ▾",false,()=>{
                var menu=new ContextMenu{PlacementTarget=button,Placement=PlacementMode.Bottom,MaxHeight=350,
                    Background=Surface("CardBrush"),Foreground=Surface("TextInk"),BorderBrush=Surface("Separator")};
                foreach(string name in values.Distinct()){
                    var entry=new MenuItem{Header=(selected==name?"✓  ":"     ")+name.Replace("_","__"),
                        Foreground=selected==name?gold:Surface("TextInk"),Background=Surface("CardBrush")};
                    entry.Click+=delegate{apply(name);tool.Index=0;DrawTool();};
                    menu.Items.Add(entry);
                }
                menu.IsOpen=true;
            });
            button.MaxWidth=178;button.ToolTip=selected;
            LootActions.Children.Add(button);
        }
        void AreaPick(string area,IEnumerable<string> places,Action<string> apply){
            Pick(area==""?"All zones":area,area==""?"All zones":area,
                new[]{"All zones"}.Concat(places.Where(x=>!String.IsNullOrEmpty(x)).Distinct().OrderBy(x=>x)),
                x=>apply(x=="All zones"?"":x));
        }
        static string Who(GuideQuest q){
            GuideNpc npc;
            if(q.Order)return q.Delivery;
            return World.ByNpc.TryGetValue(q.Npc,out npc) || World.ByNpc.TryGetValue(q.Favor,out npc)?npc.Name:
                Sheet.ShowName(q.Npc.Replace("NPC_",""));
        }
        static string Place(GuideQuest q){
            if(q.Order)return q.DropArea;
            GuideNpc npc;
            return q.Area!=""?q.Area:World.ByNpc.TryGetValue(q.Favor,out npc)?npc.Area:"";
        }
        static string Joined(params string[] values){return String.Join("   ·   ",values.Where(x=>!String.IsNullOrWhiteSpace(x)));}
        string QuestLabel(GuideQuest q){return MyJourney==null?"":MyJourney.Status(q);}
        static bool RewardType(GuideQuest q,string kind){
            return q.Rewards.Any(x=>x.IndexOf(kind,StringComparison.OrdinalIgnoreCase)>=0);
        }
        static string Prize(GuideQuest q){
            return String.Join("   ·   ",q.Rewards.Where(x=>x.StartsWith("Recipe") || x.StartsWith("Ability") ||
                x.IndexOf(" favor",StringComparison.OrdinalIgnoreCase)>=0).Take(2));
        }
        void JournalPage(string area,string status="Active"){
            string reward="Any reward",npc="Any NPC";
            Navigate("My quests",()=>{
                LootAction("Changes",false,JournalChanges);
                if(!HaveBook())return;
                if(!MyJourney.HasQuests){LootMessage("Quest history is missing from this report.");return;}
                var quests=MyJourney.Active.Union(MyJourney.Completed).Select(Journey.Quest).Where(q=>q!=null).ToList();
                Pick(status,status,new[]{"Active","Completed","All reported","Pinned"},s=>status=s);
                AreaPick(area,quests.Select(Place),s=>area=s);
                Pick(npc=="Any NPC"?"NPC":npc,npc,new[]{"Any NPC"}.Concat(quests.Select(Who).Where(n=>n!="").Distinct().OrderBy(n=>n)),s=>npc=s);
                Pick(reward,reward,new[]{"Any reward","Recipe","Ability","Favor","XP","Councils"},s=>reward=s);
                var rows=quests.Where(q=>(status=="All reported" || status=="Pinned" && Plans.Pinned("Quest",q.Key) ||
                    status=="Active" && MyJourney.Active.Contains(q.Key) || status=="Completed" && MyJourney.Completed.Contains(q.Key)) &&
                    (npc=="Any NPC" || Who(q)==npc) && (area=="" || Place(q)==area) && (reward=="Any reward" || RewardType(q,reward)) &&
                    (MatchesTool(q.Name) || MatchesTool(Place(q)) || MatchesTool(Who(q)) || q.Rewards.Any(MatchesTool) || q.Steps.Any(MatchesTool)))
                    .OrderByDescending(q=>Plans.Pinned("Quest",q.Key)).ThenBy(q=>q.Name).ToList();
                LootMessage(Num(rows.Count)+" shown    ·    "+Num(MyJourney.Active.Count)+" active    ·    "+Num(MyJourney.Completed.Count)+" completed");
                ToolList(rows,q=>{
                    var body=new StackPanel();
                    body.Children.Add(LootLine((Plans.Pinned("Quest",q.Key)?"◆  ":"")+q.Name,14,Surface("TextInk"),true));
                    body.Children.Add(LootLine(Joined(Place(q),Who(q),status=="All reported"?QuestLabel(q):""),12,HintInk));
                    if(Prize(q)!="")body.Children.Add(LootLine(Prize(q),12,gold));
                    var card=new Button{Style=(Style)win.FindResource("MenuChoice"),Content=body,Background=Surface("CardBrush"),
                        Padding=new Thickness(9,7,9,7),Margin=new Thickness(0,0,0,4)};
                    card.Click+=delegate{QuestPage(q);};LootRows.Children.Add(card);
                },"No quests match these filters.");
                UnknownQuests(MyJourney.Active.Union(MyJourney.Completed));
                Foot(Snapshot(false));
            },"Quest, objective, NPC, zone or reward");
        }
        void UnknownQuests(IEnumerable<string> keys){
            var unknown=keys.Where(k=>Journey.Quest(k)==null && MatchesTool(k)).ToList();
            if(Fold("Missing catalog entries",unknown.Count,false))foreach(var key in unknown)Detail(Sheet.ShowName(key));
        }
        void QuestHeader(GuideQuest q){
            LootHeading(q.Name,Joined(Place(q),QuestLabel(q)));
            if(active!=null)PinAction(q.Order?"Order":"Quest",q.Key,q.Name);
            if(q.Order)LootAction("Delivery",true,()=>OrderPage(q));
        }
        void QuestLinks(GuideQuest q){
            var next=q.Next.Distinct().ToList();
            if(Fold("Requirements",q.Previous.Length+q.Requirements.Length)){
                foreach(string key in q.Previous)ChainLink(key);
                foreach(string s in q.Requirements)Detail(s);
            }
            if(Fold("Next quests",next.Count))foreach(string key in next)ChainLink(key);
        }
        void ChainLink(string key){
            var other=Journey.Quest(key);
            if(other==null)Detail(Sheet.ShowName(key));
            else LootRow(other.Name,QuestLabel(other),Place(other),()=>QuestPage(other));
        }
        List<Delivery> Deliveries(){
            return MyJourney==null?new List<Delivery>():Delivery.For(MyJourney.Orders.Select(Journey.Quest),storage).ToList();
        }
        string GoodsLabel(Delivery d){
            return d.Owned<0?"Need ×"+d.Quest.Units+"   ·   Owned unknown":d.InBag?"Ready to deliver":d.Ready?"In storage   ·   Collect ×"+Num(d.Quest.Units-d.Carried):
                Num(d.Owned)+" / "+d.Quest.Units+"   ·   Need "+d.Missing;
        }
        void OrderRow(Delivery d){
            var q=d.Quest;
            LootRow((d.InBag?"✓  ":"")+q.Name,Cash(q.Pay),GoodsLabel(d),()=>OrderPage(q),d.Item);
        }
        void OrdersPage(string area,bool ready){
            string state=ready?"Ready":"Active";
            Navigate("Work orders",()=>{
                if(!HaveBook())return;
                if(!MyJourney.HasOrders){LootMessage("Work order history is missing from this report.");return;}
                var all=state=="Completed"?Delivery.For(MyJourney.Delivered.Select(Journey.Quest),null).ToList():Deliveries();
                Pick(state,state,new[]{"Active","Ready","In storage","Missing","Completed"},s=>state=s);
                AreaPick(area,all.Select(d=>d.Quest.DropArea),s=>area=s);
                LootAction("Shopping lists",false,Shopping);
                var rows=all.Where(d=>(area=="" || d.Quest.DropArea==area) && (state!="Ready" || d.InBag) && (state!="In storage" || d.Ready && !d.InBag) &&
                    (state!="Missing" || d.Owned>=0 && !d.Ready) &&
                    (MatchesTool(d.Quest.Name) || MatchesTool(d.Quest.Delivery) || MatchesTool(d.Quest.DropArea) || MatchesTool(d.Quest.Trade))).ToList();
                LootHeading(rows.Count+" orders   ·   "+Cash(rows.Sum(x=>(double)x.Quest.Pay)),state=="Completed"?"Listed rewards":
                    storage==null?"Export storage to check what you have.":rows.Count(x=>x.InBag)+" ready   ·   "+rows.Count(x=>x.Ready && !x.InBag)+" in storage   ·   "+rows.Count(x=>x.Owned>=0 && !x.Ready)+" missing");
                foreach(var group in rows.GroupBy(x=>Joined(x.Quest.DropArea,x.Quest.Delivery)).OrderBy(g=>g.Key)){
                    if(!Fold(group.Key,group.Count()))continue;
                    foreach(var d in group.OrderByDescending(x=>x.InBag).ThenByDescending(x=>x.Ready).ThenBy(x=>x.Quest.Name)){
                        if(state=="Completed")LootRow(d.Quest.Name,Cash(d.Quest.Pay),"Completed",()=>OrderPage(d.Quest),d.Item);
                        else OrderRow(d);
                    }
                }
                UnknownQuests(state=="Completed"?MyJourney.Delivered:MyJourney.Orders);
                Foot(Snapshot(true));
            },"Order, skill, delivery NPC or zone");
        }
        void OrderShopping(){
            if(MyJourney==null || Plans.Shopping.Count==0)return;
            if(Fold("Work order supplies",Plans.Shopping.Count)){
                var orders=Deliveries();
                foreach(string key in Plans.Shopping.ToArray()){
                    var d=orders.FirstOrDefault(x=>x.Quest.Key==key);
                    if(d!=null)OrderRow(d);
                    else LootRows.Children.Add(Chip("Remove  ·  "+(Journey.Quest(key)??new GuideQuest{Name=key}).Name,false,()=>{
                        RemoveOrder(key);AdventureChanged();
                    }));
                }
            }
        }
        void OrderPage(GuideQuest q){
            string message="";
            Navigate("Order details",()=>{
                if(!HaveBook())return;
                var d=Deliveries().FirstOrDefault(x=>x.Quest==q)??Delivery.For(new[]{q},storage).Single();
                PinAction("Order",q.Key,q.Name);
                if(MyJourney.Orders.Contains(q.Key)){
                    bool saved=Plans.Shopping.Contains(q.Key);
                    LootAction(saved?"Remove supplies":"Add supplies to list",saved,()=>{
                        if(saved)RemoveOrder(q.Key);else Plans.Shopping.Add(q.Key);
                        message=saved?"":"Added the delivery goods to Crafting → Shopping lists.";AdventureChanged();
                    });
                }
                LootHeading(q.Name+"   ×"+q.Units,Joined(q.Delivery,q.DropArea,Cash(q.Pay),QuestLabel(q)));
                Detail(q.Notes);
                if(message!="")Detail(message,gold);
                if(MyJourney.Orders.Contains(q.Key))Detail(GoodsLabel(d),d.InBag?green:gold);
                foreach(int id in q.Goods) LootRow(ItemName(id),storage==null?"":Num(storage.Count(id))+" owned",LocationHint(id),()=>ItemDetails(id),id);
                if(d.Item!=0){
                    var market=new Market(Crafts);
                    var routes=MaterialPlan.Routes(d.Item).OrderBy(r=>d.Cost(r,market,SavedList(r))??double.MaxValue).ToList();
                    if(routes.Count==0){
                        Detail("No guaranteed crafting recipe listed. Open the item for other sources.");
                        double? cost=market.Unit(d.Item)*q.Units;
                        if(cost.HasValue)Detail("Item value  "+Cash(cost)+"   ·   Payout less value  "+Cash(q.Pay-cost),gold);
                    }
                    if(Fold("Crafting options",routes.Count)){
                        Detail("Estimates use "+(Crafts.Personal?"your prices with base fallbacks":"base prices")+" for all batches in a full order. Extra fees leave cost unknown.");
                        foreach(var r in routes){
                            double? cost=d.Cost(r,market,SavedList(r));
                            LootRow(r.Name,"",RecipeSkill(r)+"   ·   "+d.Batches(r,true)+" batches\nCost "+Cash(cost)+"   ·   Est. profit "+Cash(q.Pay-cost),()=>Materials(r,d.Item));
                            int runs=d.Batches(r,false);
                            if(runs<=0)continue;
                            foreach(var s in Supply.List(r,runs,CraftBook.Choices(r,SavedList(r)),CraftStock).Where(x=>x.Missing>0))
                                Detail((storage==null?"Required  ":"Missing  ")+PartName(s)+"   ×"+Num(s.Missing));
                            LootRows.Children.Add(Chip("Add "+runs+(runs==1?" batch":" batches")+" to shopping lists",true,()=>{
                                Delivery.AddProject(prefs.Field.Shopping,active.Key,r,runs);
                                CraftChanged();message="Saved "+r.Name+". Existing larger quantities were kept.";DrawTool(false);
                            }));
                        }
                    }
                }
                LootRows.Children.Add(Chip("Open shopping lists",false,Shopping));
                Foot(Snapshot(true));
            });
        }

        void FavorPage(string area,bool gifts){
            string kind=gifts?"Gifts on hand":"All NPCs",sort="Name";
            Navigate("NPC favor",()=>{
                if(!HaveBook())return;
                if(!MyJourney.HasPeople){LootMessage("NPC relationships are missing from this report.");return;}
                LootAction("Changes",false,JournalChanges);
                var people=MyJourney.People.Values;
                Pick(kind,kind,new[]{"All NPCs","Favorites","Gifts on hand","Has vendor timer"}.Concat(Contact.Ranks.Select(Sheet.ShowName)),s=>kind=s);
                AreaPick(area,people.Select(x=>x.Area),s=>area=s);
                Pick("Sort",sort,new[]{"Name","Location","Relationship","Most favor","Next rank"},s=>sort=s);
                var rows=people.Where(n=>(area=="" || n.Area==area) && (MatchesTool(n.Name) || MatchesTool(n.Area) || MatchesTool(Sheet.ShowName(n.Level))) &&
                    (kind=="All NPCs" || kind=="Favorites" && Plans.Favorites.Contains(n.Key) ||
                    kind=="Gifts on hand" && n.GiftIdeas(storage).Count>0 || kind=="Has vendor timer" && n.Reset!=default(DateTime) ||
                    kind==Sheet.ShowName(n.Level)));
                var ordered=rows.OrderBy(n=>sort=="Name" && n.Person==null).ThenBy(n=>sort=="Location"?n.Area:"")
                    .ThenBy(n=>sort=="Relationship"?-n.Rank:sort=="Next rank"?(n.Next=="" || n.Fraction<0?int.MaxValue:n.Gap):0)
                    .ThenByDescending(n=>sort=="Most favor"?n.Favor:0).ThenBy(n=>n.Name);
                ToolList(ordered,n=>{
                    var body=new StackPanel();
                    body.Children.Add(Pair(CardLabel(n.Name,14,Surface("TextInk"),true),CardLabel(RankName(n),12,gold,true)));
                    body.Children.Add(LootLine(Joined(n.Area,FavorText(n),FavorGain(n.Key)),12,HintInk));
                    if(n.Fraction>=0)body.Children.Add(Gauge(n.Fraction,green));
                    StarRow(body,CraftStar(Plans.Favorites,n.Key,n.Name),()=>FriendPage(n.Key),n.Name);
                },kind=="Gifts on hand" && storage==null?"Export storage to see gifts you have.":"No matching NPCs.");
                Foot(Snapshot(true));
            },"NPC, area or relationship");
        }
        static string RankName(Contact n){return n.Level==""?"Unknown":Sheet.ShowName(n.Level);}
        static string FavorText(Contact n){
            if(Double.IsNaN(n.Favor))return "Favor unknown";
            return n.Favor.ToString("#,0.##",US)+" favor"+(n.Fraction>=0 && n.Next!=""?"   ·   "+Num(n.Gap)+" to "+n.Next:"");
        }
        void FriendPage(string key){
            Navigate("Friendship",()=>{
                if(!HaveBook())return;
                Contact n;if(!MyJourney.People.TryGetValue(key,out n)){LootMessage("No longer in the latest report.");return;}
                PinAction("NPC",key,n.Name);
                if(n.Person!=null)LootAction("World Guide",false,()=>NpcPage(n.Person));
                LootHeading(n.Name,Joined(n.Area,RankName(n)));
                Detail(Joined(FavorText(n),FavorGain(n.Key)),gold);
                if(n.Fraction>=0)LootRows.Children.Add(Gauge(n.Fraction,green));
                Detail("Gifts this week   "+(n.Gifts<0?"Unreported":Num(n.Gifts)));
                if(n.Spent>=0)Detail("Councils spent   "+Num(n.Spent));
                if(n.Remaining>=0)Detail("Council budget left   "+Num(n.Remaining));
                if(n.Reset!=default(DateTime)){
                    var reset=Pair(LootLine("Reset   "+n.Reset.ToLocalTime().ToString("MMM d, HH:mm",US),12,HintInk),LiveTime(()=>ResetLabel(n)));
                    LootRows.Children.Add(reset);
                }
                if(n.Person==null){Detail("No matching World Guide entry.");Foot(Snapshot(false));return;}
                var ideas=n.GiftIdeas(storage);
                if(storage==null)Detail("Export storage to see gift suggestions.");
                else if(ideas.Count==0)Detail("No matching gifts in this storage report.");
                else if(Fold("Gifts on hand",ideas.Count)){
                    foreach(int id in ideas.Take(6)){
                        var g=n.Person.Gifts.Where(x=>x.Wanted && x.Items.Contains(id)).OrderByDescending(x=>x.Like=="Love").First();
                        LootRow(ItemName(id),"×"+Num(storage.Count(id)),g.Like+"   ·   "+g.Name,()=>ItemDetails(id),id);
                    }
                    if(ideas.Count>6)LootRows.Children.Add(Chip("See all gifts",false,()=>Navigate("Gift ideas",()=>{
                        ToolList(n.GiftIdeas(storage).Where(id=>MatchesTool(ItemName(id))),id=>LootRow(ItemName(id),"×"+Num(storage.Count(id)),"View locations",()=>ItemDetails(id),id));
                    },"Item name")));
                    Detail("Keyword matches, with loved items first. Check gift restrictions in game.");
                }
                var unlocks=n.Person.Unlocks;
                if(Fold("Favor unlocks",unlocks.Length))foreach(string text in unlocks)Detail(text);
                Foot(Snapshot(true));
            });
        }
        void ProgressCard(string title,int value,int total,string subtitle,Brush ink,Action open){
            var body=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center};
            var ring=new Grid{Width=72,Height=72};
            var dial=new Canvas{Width=144,Height=144};
            dial.Children.Add(new System.Windows.Shapes.Path{Data=SessionSlice(0,0,true),Fill=total>0?Surface("TrackBrush"):ink,Opacity=total>0?1:.28});
            if(total>0 && value>0)dial.Children.Add(new System.Windows.Shapes.Path{Data=SessionSlice(0,Math.PI*2*value/total,value>=total),Fill=ink});
            ring.Children.Add(new Viewbox{Child=dial});
            var label=CardLabel(Num(value),value>999?13:15,ink,true);
            label.HorizontalAlignment=HorizontalAlignment.Center;label.VerticalAlignment=VerticalAlignment.Center;ring.Children.Add(label);
            body.Children.Add(ring);
            var name=CardLabel(title,13,Surface("TextInk"),true);name.HorizontalAlignment=HorizontalAlignment.Center;body.Children.Add(name);
            var desc=LootLine(subtitle,11.5,HintInk);desc.TextAlignment=TextAlignment.Center;body.Children.Add(desc);
            var button=new Button{Content=body,Style=(Style)win.FindResource("MenuChoice"),Padding=new Thickness(3,7,3,6),
                Background=Surface("CardBrush"),Margin=new Thickness(3)};
            button.Click+=delegate{open();};
            ((UniformGrid)LootRows.Children[0]).Children.Add(button);
        }
        void CompletionPage(){
            Navigate("Character progress",()=>{
                if(!HaveBook())return;
                var sheet=active.Report;
                if(sheet==null){LootMessage("Export a character sheet for milestones.");return;}
                var grid=new UniformGrid{Columns=2,Margin=new Thickness(-3,0,-3,2)};LootRows.Children.Add(grid);
                int quests=MyJourney.Active.Union(MyJourney.Completed).Count();
                var counts=FieldGuide.Data.Recipes.Values.Select(r=>CraftBook.Count(sheet,r)).Where(v=>v>=0).ToList();
                var contacts=MyJourney.People.Values.Where(n=>n.Person!=null && n.Rank>=0).ToList();
                int skills=sheet.Skills.Values.Count(x=>x.Level>x.BonusLevels);
                var ranks=active.Skills.Keys.Select(s=>active.Levels(s).Prodigy).Where(x=>x>=0).ToList();
                long levels=ranks.Sum(x=>(long)x);
                ProgressCard("Quests done",MyJourney.Completed.Count,quests,MyJourney.HasQuests?"of "+Num(quests)+" reported":"No report",gold,()=>JournalPage("","Completed"));
                ProgressCard("Recipes made",counts.Count(x=>x>0),counts.Count,"of "+Num(counts.Count)+" reported",green,Collection);
                ProgressCard("Friends or closer",contacts.Count(x=>x.Rank>=6),contacts.Count,"of "+Num(contacts.Count)+" known NPCs",Ink("E097B6"),()=>FavorPage("",false));
                ProgressCard("Titles",MyJourney.Titles.Count,0,MyJourney.HasTitles?"Unlocked":"No report",Ink("9DBDFF"),TitlePage);
                ProgressCard("Skills leveled",skills,sheet.Skills.Count,"of "+Num(sheet.Skills.Count)+" reported",Ink("62D9CD"),()=>Milestones(false));
                ProgressCard("Prodigy",active.Skills.Count,0,ranks.Count==0?"Ranks unreported":Num(levels)+" known ranks",gold,()=>Milestones(true));
                Detail("Rings compare reported entries only. Titles and Prodigy show counts without a target.");
                Foot(Snapshot(false));
            });
        }
        void TitlePage(){
            Navigate("Unlocked titles",()=>{
                if(!HaveBook())return;
                ToolList(MyJourney.Titles.Select(id=>World.Titles.ContainsKey(id)?World.Titles[id]:"Title #"+id).OrderBy(x=>x).Where(MatchesTool),name=>Detail(name,gold),"No matching titles.");
            },"Title");
        }
        void Milestones(bool prodigy){
            Navigate(prodigy?"Prodigy milestones":"Skill milestones",()=>{
                if(!HaveBook())return;
                if(!prodigy && active.Report==null){LootMessage("Export a character sheet for skill levels.");return;}
                IEnumerable<string> names=prodigy?(IEnumerable<string>)active.Skills.Keys:active.Report.Skills.Keys;
                ToolList(names.Where(MatchesTool).OrderByDescending(s=>prodigy?active.Levels(s).Prodigy:active.Levels(s).Regular).ThenBy(s=>s),s=>{
                    var label=active.Levels(s);
                    var skill=World.Skills.FirstOrDefault(x=>Sheet.ShowName(x.Key)==s);
                    string note=prodigy?(label.Prodigy<0?"Rank unknown":"Prodigy rank "+label.Prodigy):"Level "+label.Regular;
                    if(skill==null)Detail(s+"   ·   "+note);
                    else LootRow(s,note,"View skill guide",()=>SkillPage(skill));
                },"No matching skills.");
            },"Skill");
        }
    }
}
