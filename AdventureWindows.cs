using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        const string ZoneWindow="Zone assistant",TodoWindow="To Do",VendorWindow="Vendor timers";
        readonly List<Action> adventureClocks=new List<Action>();
        readonly List<Action> panelClocks=new List<Action>();
        long zoneUntil,lastAdventureTick;
        int adventureRevision,previousDue;
        bool adventureNotice;
        Sheet lastBook;
        string lastPlace;
        long lastRemaining=-1;
        readonly HashSet<string> sentVendors=new HashSet<string>();
        void ResetAdventure(){
            if(adventureNotice)ClearFloating();
            previousDue=-1;lastBook=null;lastPlace=null;lastRemaining=-1;zoneUntil=lastAdventureTick=0;adventureRevision++;
            adventureClocks.Clear();panelClocks.Clear();sentVendors.Clear();
        }
        void AdventureChanged(){
            adventureRevision++;fieldSecond=-1;Remember();
            if(page==10 && tool!=null)DrawTool(false);
        }
        bool WatchAdventureInventory(long now){
            return active!=null && (zoneUntil>now || FieldEnabled(TodoWindow) ||
                page==10 && tool!=null && adventurePages.Contains(tool.Title) && inventoryPages.Contains(tool.Title));
        }
        static readonly string[] adventurePages={"My quests","Quest details","NPC details","Work orders","Order details","NPC favor","Friendship",
            ZoneWindow,"Vendors & hangouts","Character progress","To Do","Skill milestones","Prodigy milestones","Unlocked titles","Shopping lists","Local supplies"};
        string CurrentPlace(){
            string area=active==null?"":active.Hunt.Area??"";
            if(area=="" && MyJourney!=null)area=MyJourney.Area;
            string friendly;
            return World.Areas.TryGetValue(area,out friendly)?friendly:area;
        }
        void TickAdventure(long now){
            if(active==null)return;
            bool changed=lastBook!=active.Report;
            bool viewing=page==10 && tool!=null && adventurePages.Contains(tool.Title);
            bool zoneChanged=lastPlace!=active.Hunt.Area;
            lastBook=active.Report;lastPlace=active.Hunt.Area;
            if(changed || zoneChanged)adventureRevision++;
            bool zoneVisible=zoneUntil>now,vendorVisible=FieldEnabled(VendorWindow);
            int due=vendorVisible || zoneVisible || viewing && (tool.Title==ZoneWindow || tool.Title=="Vendors & hangouts")?DueCount():-1;
            if(viewing){
                if(changed || zoneChanged && tool.Title==ZoneWindow || previousDue>=0 && due>=0 && due!=previousDue &&
                    (tool.Title==ZoneWindow || tool.Title=="Vendors & hangouts"))DrawTool(false);
                foreach(var update in adventureClocks.ToArray())update();
            }
            previousDue=due;
            if(MyJourney!=null)AdventureNotices(now);
            lastAdventureTick=now;
            string rev=active.Key+"|"+adventureRevision+"|"+storageRevision+"|"+projectRevision;
            DisplayField(ZoneWindow,zoneVisible,rev+"|"+zoneUntil+"|"+due,DrawZone);
            DisplayField(TodoWindow,FieldEnabled(TodoWindow),rev,DrawTodo);
            DisplayField(VendorWindow,vendorVisible,rev+"|"+due,DrawTimers);
            if(vendorVisible)foreach(var update in panelClocks)update();
        }
        int DueCount(){
            return MyJourney==null?0:MyJourney.People.Values.Count(x=>x.Reset!=default(DateTime) && x.Reset<=DateTime.UtcNow);
        }
        void AdventureNotice(string title,string text){
            if(noticeOwner!=null && noticeOwner!=active)ClearFloating();
            noticeOwner=active;adventureNotice=true;QueueNotice(title,text);
        }
        void AdventureNotices(long now){
            var plan=Plans;
            var utc=DateTime.UtcNow;
            if(plan.VendorAlerts && lastAdventureTick!=0 && now>lastAdventureTick){
                foreach(var n in MyJourney.People.Values.Where(x=>x.Reset!=default(DateTime) && x.Reset<=utc && (utc-x.Reset).TotalSeconds<=now-lastAdventureTick+1)){
                    if(sentVendors.Add(n.Key+"|"+n.Reset.Ticks))AdventureNotice("Vendor reset due",n.Name+"   ·   "+n.Area);
                }
            }
            long left=MyJourney.HasHangout?active.Away.Remaining(active.Report,now):-1;
            if(plan.HangoutAlerts && left==0 && lastRemaining>0){
                string marker=MyJourney.Host+"|"+MyJourney.Activity+"|"+active.Report.At.Ticks;
                if(plan.LastHangout!=marker){
                    plan.LastHangout=marker;Remember();AdventureNotice("Hangout time reached",MyJourney.Host+"   ·   Check in game");
                }
            }
            lastRemaining=left;
            if(plan.LoginReminder && feed!=null && feed.Data.Online && feed.Data.LoginSecond>plan.LastLogin &&
                now>=feed.Data.LoginSecond && now-feed.Data.LoginSecond<=60){
                plan.LastLogin=feed.Data.LoginSecond;Remember();
                AdventureNotice("Hangout reminder",left<0?"Choose an activity before logging out.":MyJourney.Host+"   ·   "+(left==0?"Check completion in game":Countdown(left)+" left offline"));
            }
        }
        static string Countdown(long seconds){
            seconds=Math.Max(0,seconds);
            return (seconds>=86400?seconds/86400+"d ":"")+(seconds/3600%24).ToString("00")+":"+(seconds/60%60).ToString("00")+":"+(seconds%60).ToString("00");
        }
        static string ResetLabel(Contact n){
            long left=(long)Math.Ceiling((n.Reset-DateTime.UtcNow).TotalSeconds);
            return left<=0?"Reset due":Countdown(left);
        }
        string HangLabel(){
            if(MyJourney==null || !MyJourney.HasHangout)return "No activity reported";
            long left=active.Away.Remaining(active.Report,SecondsAt(DateTime.Now));
            return left==0?"Time reached · Check in game":Countdown(left)+(active.Away.Since>0?" left":" left offline");
        }
        TextBlock LiveTime(Func<string> read){
            var label=CardLabel(read(),12.5,gold,true);
            adventureClocks.Add(()=>label.Text=read());return label;
        }
        void VendorLine(Contact n){
            var body=new StackPanel();
            body.Children.Add(Pair(CardLabel(n.Name,13.5,Surface("TextInk"),true),LiveTime(()=>ResetLabel(n))));
            body.Children.Add(LootLine(Joined(n.Area,n.Spent<0?"":Num(n.Spent)+"c spent",n.Reset.ToLocalTime().ToString("MMM d, HH:mm",US)),12,HintInk));
            var btn=new Button{Content=body,Style=(Style)win.FindResource("MenuChoice"),Background=Surface("CardBrush"),
                Margin=new Thickness(0,1,0,3),Padding=new Thickness(9,7,9,7)};
            btn.Click+=delegate{FriendPage(n.Key);};
            LootRows.Children.Add(btn);
        }
        IEnumerable<Contact> Vendors(){
            return MyJourney==null?Enumerable.Empty<Contact>():MyJourney.People.Values.Where(n=>n.Reset!=default(DateTime)).OrderBy(n=>n.Reset);
        }
        void TimerPage(string area,bool due){
            Navigate("Vendors & hangouts",()=>{
                if(!HaveBook())return;
                AreaPick(area,Vendors().Select(n=>n.Area),s=>area=s);
                LootAction("Due",due,()=>{due=!due;tool.Index=0;DrawTool();});
                LootAction("Window",FieldEnabled(VendorWindow),()=>WindowSettings(VendorWindow,-1));
                if(Fold("Reminders",3,false)){
                    WindowCheck("Vendor reset due",Plans.VendorAlerts,b=>Plans.VendorAlerts=b);
                    WindowCheck("Hangout time reached",Plans.HangoutAlerts,b=>Plans.HangoutAlerts=b);
                    WindowCheck("Hangout reminder at login",Plans.LoginReminder,b=>Plans.LoginReminder=b);
                }
                if(area=="" && tool.Query==""){
                    Section("Hangout");
                    if(MyJourney.HasHangout){
                        Detail(Joined(MyJourney.Host,MyJourney.Activity));
                        LootRows.Children.Add(LiveTime(HangLabel));
                        Detail("Estimated from recorded offline time since the report.");
                        PinAction("Hangout","current","Hangout");
                    }else Detail("No hangout in this report.");
                }
                Section("Vendor resets");
                ToolList(Vendors().Where(n=>(area=="" || area==n.Area) && (!due || n.Reset<=DateTime.UtcNow) &&
                    (MatchesTool(n.Name) || MatchesTool(n.Area))),VendorLine,"No matching vendor timers.");
                Foot(Snapshot(false)+"   ·   Reset times are local estimates.");
            },"Vendor or zone");
        }
        void PinAction(string kind,string key,string label){
            if(active==null)return;
            bool on=Plans.Pinned(kind,key);
            LootAction(on?"✓  Pinned":"Pin to To Do",on,()=>{
                Plans.Toggle(kind,key,label);AdventureChanged();
            });
        }
        void OpenErrand(Errand t){
            var q=Journey.Quest(t.Key);
            if(t.Kind=="Quest" && q!=null)QuestPage(q);
            else if(t.Kind=="Order" && q!=null)OrderPage(q);
            else if(t.Kind=="NPC")FriendPage(t.Key);
            else if(t.Kind=="Hangout")TimerPage("",false);
            else if(t.Kind=="Shopping")Shopping();
            else TodoPage();
        }
        string TaskHint(Errand t){
            if(t.Done)return "Done";
            if(MyJourney==null)return t.Kind;
            if(t.Kind=="NPC" && MyJourney.People.ContainsKey(t.Key))return RankName(MyJourney.People[t.Key]);
            if(t.Kind=="Hangout")return MyJourney.HasHangout?MyJourney.Host:"Hangout";
            if(t.Kind=="Quest" || t.Kind=="Order"){
                var q=Journey.Quest(t.Key);
                if(q!=null){
                    if(t.Kind=="Order" && MyJourney.Orders.Contains(q.Key)){
                        var d=Deliveries().FirstOrDefault(x=>x.Quest==q);
                        if(d!=null)return GoodsLabel(d);
                    }
                    return Joined(MyJourney.Status(q),Place(q));
                }
            }
            return t.Kind;
        }
        void ToggleTask(Errand t){t.Done=!t.Done;AdventureChanged();}
        void TodoPage(){
            string draft="";
            Navigate(TodoWindow,()=>{
                if(!HasPlayer())return;
                LootAction("Window",FieldEnabled(TodoWindow),()=>WindowSettings(TodoWindow,-1));
                LootAction(Plans.HideDone?"Show done":"Hide done",Plans.HideDone,()=>{Plans.HideDone=!Plans.HideDone;AdventureChanged();});
                bool on=Plans.Pinned("Shopping","lists");
                LootAction(on?"Unpin lists":"Pin lists",on,()=>{Plans.Toggle("Shopping","lists","Shopping lists");AdventureChanged();});
                var add=new DockPanel{Margin=new Thickness(0,3,0,6)};
                var note=new TextBox{Text=draft,MaxLength=100,Padding=new Thickness(5,4,5,4),ToolTip="New task"};
                note.TextChanged+=delegate{draft=note.Text;};
                Action save=()=>{
                    string label=note.Text.Trim();if(label==""){note.Focus();return;}
                    draft="";Plans.Toggle("Note",Guid.NewGuid().ToString("N"),label);AdventureChanged();
                };
                var button=Chip("Add task",true,save);DockPanel.SetDock(button,Dock.Right);add.Children.Add(button);
                note.KeyDown+=(s,e)=>{if(e.Key==Key.Enter){e.Handled=true;save();}};
                add.Children.Add(note);LootRows.Children.Add(add);
                var tasks=Plans.Tasks.Where(t=>!Plans.HideDone || !t.Done).ToList();
                if(tasks.Count==0)Detail("Pin a quest, delivery, NPC or hangout, or type your own task above.");
                foreach(var t in tasks){
                    var line=new DockPanel{Margin=new Thickness(0,2,0,2)};
                    var check=new CheckBox{IsChecked=t.Done,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(3,0,6,0),ToolTip="Mark done"};
                    check.Click+=delegate{ToggleTask(t);};line.Children.Add(check);
                    var remove=Chip("×",false,()=>{Plans.Tasks.Remove(t);AdventureChanged();});
                    remove.ToolTip="Remove from To Do";DockPanel.SetDock(remove,Dock.Right);line.Children.Add(remove);
                    var move=Chip("↑",false,()=>{Plans.Tasks.Remove(t);Plans.Tasks.Insert(0,t);AdventureChanged();});
                    move.ToolTip="Move to top";DockPanel.SetDock(move,Dock.Right);line.Children.Add(move);
                    var body=new StackPanel();
                    body.Children.Add(LootLine(t.Label,13,t.Done?HintInk:Surface("TextInk"),true));
                    body.Children.Add(LootLine(TaskHint(t),12,HintInk));
                    var open=new Button{Style=(Style)win.FindResource("MenuChoice"),Content=body,Padding=new Thickness(7,4,7,4),Background=Surface("CardBrush")};
                    open.Click+=delegate{if(t.Kind=="Note")ToggleTask(t);else OpenErrand(t);};
                    line.Children.Add(open);LootRows.Children.Add(line);
                }
                Foot("Check tasks off here or in the floating window. ↑ moves a task to the top.");
            });
        }

        void AdventureWindowSettings(string name){
            if(name==ZoneWindow){
                LootAction("Show now",false,()=>{zoneUntil=SecondsAt(DateTime.Now)+prefs.Field.AreaSeconds;fieldSecond=-1;});
                ToolNumber("Area panels (s)",prefs.Field.AreaSeconds,3,120,n=>{prefs.Field.AreaSeconds=n;SaveWindows();DrawTool(false);});
                Detail("Shares the display time with Area summary. Closing this card hides it until your next area.");
            }
            if(name==TodoWindow && active!=null)
                ToolNumber("Visible tasks",Plans.Rows,2,12,n=>{Plans.Rows=n;AdventureChanged();});
            if(name==VendorWindow)Detail("Shows the nearest upcoming resets and your current hangout.");
        }
        void FromCard(Action open){
            if(locked || confirmingExit || choosing || page>=1 && page<=5 || page==8 || renaming || goalEditing && page==9)return;
            trackerOnlyHidden=false;SetTrackerHidden(false);win.Activate();
            if(page!=10)OpenTools();
            open();
        }
        Button PanelButton(string text,string value,Action click){
            var row=Pair(CardLabel(text,12.5,Surface("TextInk"),true),CardLabel(value,12.5,gold,true));
            var button=new Button{Style=(Style)win.FindResource("MenuChoice"),Content=row,Padding=new Thickness(7,5,7,5),
                Background=Surface("CardBrush"),Margin=new Thickness(0,2,0,1),Focusable=false};
            button.Click+=delegate{FromCard(click);};return button;
        }
        void DrawTodo(FieldPanel p){
            var list=Plans.Tasks.Where(t=>!Plans.HideDone || !t.Done).ToList();
            p.Label.Text="To Do   ·   "+Plans.Tasks.Count(t=>!t.Done)+" left";
            foreach(var t in list.Take(Plans.Rows)){
                var line=new DockPanel();
                var check=new CheckBox{IsChecked=t.Done,Focusable=false,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(1,0,4,0)};
                check.Click+=delegate{ToggleTask(t);};
                line.Children.Add(check);
                var btn=PanelButton(t.Label,t.Done?"✓":"›",()=>OpenErrand(t));btn.ToolTip=t.Label+"   ·   "+TaskHint(t);
                line.Children.Add(btn);p.Body.Children.Add(line);
            }
            p.Body.Children.Add(PanelButton("Manage tasks",list.Count>Plans.Rows?"+"+(list.Count-Plans.Rows):"›",TodoPage));
        }
        void DrawTimers(FieldPanel p){
            panelClocks.Clear();
            if(MyJourney==null){p.Body.Children.Add(LootLine("Waiting for a character report.",12,HintInk));return;}
            if(MyJourney.HasHangout){
                p.Body.Children.Add(LootLine(MyJourney.Host,13,Surface("TextInk"),true));
                var hang=LootLine(HangLabel(),12,green);p.Body.Children.Add(hang);
                panelClocks.Add(()=>hang.Text=HangLabel());
            }
            foreach(var n in Vendors().Where(x=>x.Reset>DateTime.UtcNow).Take(5)){
                var button=PanelButton(n.Name,ResetLabel(n),()=>FriendPage(n.Key));
                var timer=(TextBlock)((DockPanel)button.Content).Children[0];
                panelClocks.Add(()=>timer.Text=ResetLabel(n));
                p.Body.Children.Add(button);
            }
            p.Body.Children.Add(PanelButton("View timers",DueCount()+" due",()=>TimerPage("",false)));
        }
        List<Supply> LocalNeeds(string area){
            var missing=new List<Supply>();
            if(storage==null || active==null)return missing;
            foreach(var s in MaterialPlan.Build(ProjectLists(),storage,Crafts).Parts.Where(x=>x.Missing>0 && x.Id>0)){
                string[] places;
                if(World.Places.TryGetValue(s.Id.ToString(),out places) && places.Contains(area))missing.Add(s);
            }
            foreach(var d in Deliveries().Where(x=>Plans.Shopping.Contains(x.Quest.Key) && x.Missing>0 && x.Item>0)){
                string[] places;
                if(World.Places.TryGetValue(d.Item.ToString(),out places) && places.Contains(area))
                    missing.Add(new Supply{Id=d.Item,Missing=d.Missing});
            }
            return missing;
        }
        void SupplyPage(string area){
            Navigate("Local supplies",()=>{
                if(!HaveBook())return;
                LootHeading(area,"Shortages with local NPC or quest sources");
                ToolList(LocalNeeds(area),s=>LootRow(PartName(s),"×"+Num(s.Missing),"View sources",()=>ItemDetails(s.Id),s.Id),"No known local shortages.");
                Foot(Snapshot(true));
            });
        }
        void ZoneLinks(string area,Action<string,string,Action> row){
            int quests=MyJourney.Active.Select(Journey.Quest).Count(q=>q!=null && Place(q)==area);
            var orders=Deliveries().Where(d=>d.Quest.DropArea==area).ToList();
            var due=Vendors().Count(n=>n.Area==area && n.Reset<=DateTime.UtcNow);
            row("Active quests",MyJourney.HasQuests?Num(quests):"Unknown",()=>JournalPage(area));
            row("Work orders",!MyJourney.HasOrders?"Unknown":storage==null?orders.Count+" listed":orders.Count(d=>d.Ready)+" / "+orders.Count+" ready",()=>OrdersPage(area,false));
            row("NPCs with gifts",!MyJourney.HasPeople || storage==null?"Unknown":Num(MyJourney.People.Values.Count(n=>n.Area==area && n.GiftIdeas(storage).Any())),()=>FavorPage(area,true));
            row("Vendor resets due",MyJourney.HasPeople?Num(due):"Unknown",()=>TimerPage(area,true));
            row("Shopping list",storage==null?"Unknown":Num(LocalNeeds(area).Count),()=>SupplyPage(area));
        }
        void ZonePage(string place){
            Navigate(ZoneWindow,()=>{
                var area=place==""?CurrentPlace():place;
                LootAction("Window",FieldEnabled(ZoneWindow),()=>WindowSettings(ZoneWindow,-1));
                Pick(place==""?"My zone":place,place==""?"My zone":place,new[]{"My zone"}.Concat(World.People.Select(n=>n.Area)
                    .Concat(World.Quests.Select(Place)).Where(x=>x!="").Distinct().OrderBy(x=>x)),s=>place=s=="My zone"?"":s);
                if(!HaveBook())return;
                if(String.IsNullOrEmpty(area)){LootMessage("Choose a zone or wait for the next area entry.");return;}
                LootHeading(area,Snapshot(true));
                ZoneLinks(area,(label,value,action)=>LootRow(label,value,"",action));
                if(Fold("Local contacts",MyJourney.People.Values.Count(n=>n.Area==area),false))
                    foreach(var n in MyJourney.People.Values.Where(n=>n.Area==area).OrderBy(x=>x.Name))LootRow(n.Name,RankName(n),"",()=>FriendPage(n.Key));
                Foot("Select a row to open its filtered list. Turn on the window to see this card on entry.");
            });
        }
        void DrawZone(FieldPanel p){
            string area=CurrentPlace();
            p.Label.Text=String.IsNullOrEmpty(area)?ZoneWindow:area;
            if(MyJourney==null || String.IsNullOrEmpty(area))p.Body.Children.Add(LootLine("Waiting for a character report and zone.",12,HintInk));
            else ZoneLinks(area,(label,value,action)=>p.Body.Children.Add(PanelButton(label,value,action)));
            p.Body.Children.Add(PanelButton("View activities","›",()=>ZonePage(area)));
        }
    }
}
