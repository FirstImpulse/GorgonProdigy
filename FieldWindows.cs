using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

using System.Windows.Interop;
using System.Windows.Input;
using Forms=System.Windows.Forms;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        sealed class FieldPanel {
            internal Window Host;
            internal Border Frame;
            internal StackPanel Body;
            internal TextBlock Label;
            internal WindowOption Option;
            internal bool Dragging;
            internal string Key;
        }
        readonly Dictionary<string,FieldPanel> panels=new Dictionary<string,FieldPanel>();
        readonly List<TickerLine> pickups=new List<TickerLine>();
        readonly string[] dashboardLabels={"Kills","Kills / h","XP","XP / h","Loot value","Councils / h","Tokens","Wishlist"};
        long fieldSecond=-1,areaEnd;
        int observedVisit=-1;
        string observedArea;
        FarmPeriod farmTotal;
        LoginSummary dashboardRun;
        Action refreshDashboard;
        long farmRevision=-1,farmStart;
        void ResetFields(){
            ResetLootPrices();
            dashboardRun=null;refreshDashboard=null;
            ResetAdventure();pickups.Clear();observedArea=null;observedVisit=-1;areaEnd=0;farmRevision=-1;
            ResetRules();HideFields();
        }
        void HideFields(){foreach(var p in panels.Values)p.Host.Hide();}
        void CloseFields(){foreach(var p in panels.Values)p.Host.Close();}
        void FieldKey(int command){
            if(command==13 || command==15 || command==16){
                if(page>=1 && page<=5 || page==8 || renaming || goalEditing && page==9)return;
                bool visible=!allHidden && win.WindowState!=WindowState.Minimized;
                allHidden=trackerOnlyHidden=false;SetTrackerHidden(false);
                string name=command==13?"Item search":command==15?"Recipes":"Inventory";
                if(page==10 && tool!=null && tool.Title==name && visible){JumpTo(false);return;}
                if(locked)ToggleLock();
                win.Activate();OpenTools();
                OpenTask(destinations[command==13?"items":command==15?"recipes":"inventory"]);
                Box("ToolSearch").Focus();return;
            }
            if(command==12){
                areaEnd=areaEnd>SecondsAt(DateTime.Now)?0:SecondsAt(DateTime.Now)+prefs.Field.AreaSeconds;
            }else ToggleField(actions[command]);
            fieldSecond=-1;TickField();
        }
        bool FieldEnabled(string name){
            switch(name){
                case "Loot goals":return prefs.ShowLootGoals;
                case "Combat timer":return prefs.ShowCombatClock;
                case "Target XP":return prefs.TargetEnabled;
                case "Area summary":return prefs.Field.AutoArea;
                default:return prefs.Field.Window(name).Visible;
            }
        }
        void ToggleField(string name){
            bool on=!FieldEnabled(name);
            switch(name){
                case "Loot goals":prefs.ShowLootGoals=on;goalRevision=-1;break;
                case "Combat timer":prefs.ShowCombatClock=on;combatSecond=-1;break;
                case "Target XP":prefs.TargetEnabled=on;ResetSight();UpdateTargetOptions();break;
                case "Area summary":prefs.Field.AutoArea=on;areaEnd=on?SecondsAt(DateTime.Now)+prefs.Field.AreaSeconds:0;break;
                default:prefs.Field.Window(name).Visible=on;break;
            }
            if(name==ZoneWindow)zoneUntil=on?SecondsAt(DateTime.Now)+prefs.Field.AreaSeconds:0;
            SaveWindows();
            if(page==10 && tool!=null && (tool.Title==name || tool.Title=="Windows"))DrawTool(false);
        }
        void SaveWindows(){
            fieldSecond=-1;GoalLock();CombatLock();floatKey=null;goalRevision=-1;
            foreach(var p in panels.Values)p.Key=null;
            if(combatWin!=null)combatWin.Opacity=CombatOpacity;
            if(floatWin!=null)floatWin.Opacity=TargetOpacity;
            Remember();
        }
        void WindowsPage(){
            bool enabledOnly=false;
            Navigate("Windows",()=>{
                LootAction("Enabled only",enabledOnly,()=>{enabledOnly=!enabledOnly;DrawTool();});
                LootAction("Layouts",false,LayoutsPage);
                LootAction("Edit hotkeys",false,()=>{OpenOptions();ShowHotkeys(true);});
                WindowGroup("Combat",enabledOnly,actions[4],actions[3],WisdomWindow);
                WindowGroup("Adventure & crafting",enabledOnly,ZoneWindow,TripWindow,TodoWindow,VendorWindow,CraftWindow,StockWindow,PlanWindow);
                WindowGroup("Farming & loot",enabledOnly,actions[10],actions[11],actions[14],actions[12]);
                if(LootRows.Children.Count==0)LootMessage(enabledOnly?"No matching windows are enabled. Turn off Enabled only to see all.":"No matching windows.");
                Foot("Click On or Off to toggle a window. Select its name for size, opacity and click-through.");
            },"Find a window");
        }
        void WindowGroup(string title,bool enabledOnly,params string[] names){
            var list=names.Where(n=>(MatchesTool(n) || MatchesTool(title)) && (!enabledOnly || FieldEnabled(n))).ToList();
            if(!Fold(title,list.Count))return;
            foreach(string name in list){
                int key=Array.IndexOf(actions,name);
                bool on=FieldEnabled(name);
                string hint=key>=0?KeyLabel(bindings[key]):name==TodoWindow?"Pinned tasks and notes":name==VendorWindow?"Resets and hangouts":
                    name==WisdomWindow?"Earnings and boss timers":name==TripWindow?"Next stops and errands":name==CraftWindow?"Tracked ingredients":name==PlanWindow?"Recipes for your XP target":
                    name==StockWindow?"Materials and storage locations":"";
                if(name==ZoneWindow || key==12)hint=Joined("On zone entry",hint);
                var row=new DockPanel{Margin=new Thickness(0,0,1,4)};
                var toggle=Chip(on?"On":"Off",on,()=>ToggleField(name));
                toggle.Tag=name;toggle.MinWidth=53;toggle.Margin=new Thickness(5,0,0,0);
                toggle.Foreground=on?green:HintInk;
                toggle.ToolTip=(on?"Disable ":"Enable ")+name;
                System.Windows.Automation.AutomationProperties.SetName(toggle,(string)toggle.ToolTip);
                DockPanel.SetDock(toggle,Dock.Right);row.Children.Add(toggle);
                var body=new StackPanel();
                body.Children.Add(CardLabel(name,13.5,Surface("TextInk"),true));
                if(hint!="")body.Children.Add(LootLine(hint,12,HintInk));
                var edit=new Button{Content=body,Tag="›",Style=(Style)win.FindResource("DropChoice"),Background=Surface("CardBrush"),
                    Padding=new Thickness(9,6,8,6),ToolTip="Configure "+name};
                edit.Click+=delegate{WindowSettings(name,key);};row.Children.Add(edit);
                LootRows.Children.Add(row);
            }
        }
        void WindowSlider(string text,int n,int low,int high,Action<int> update){
            var box=new DockPanel{Margin=new Thickness(0,8,0,9)};
            var value=LootLine(n+"%",12,gold,true);value.Width=49;value.TextAlignment=TextAlignment.Right;
            DockPanel.SetDock(value,Dock.Right);box.Children.Add(value);
            var label=LootLine(text,13,Surface("TextInk"));label.Width=84;box.Children.Add(label);
            var slider=new Slider{Minimum=low,Maximum=high,Value=n,TickFrequency=1,IsSnapToTickEnabled=true};
            slider.ValueChanged+=delegate{value.Text=(int)slider.Value+"%";update((int)slider.Value);SaveWindows();};
            box.Children.Add(slider);LootRows.Children.Add(box);
        }
        void WindowCheck(string name,bool on,Action<bool> set){
            var check=new CheckBox{Content=name,IsChecked=on,Foreground=Surface("TextInk"),Margin=new Thickness(1,4,0,5)};
            check.Click+=delegate{set(check.IsChecked==true);SaveWindows();};
            LootRows.Children.Add(check);
        }
        void WindowSettings(string name,int key){
            var opt=prefs.Field.Window(name);
            Navigate(name,()=>{
                bool on=FieldEnabled(name);
                LootAction((key==12 || name==ZoneWindow?"On entry   ":"Visible   ")+(on?"On":"Off"),on,()=>ToggleField(name));
                if(key==12)LootAction("Show now",false,()=>{areaEnd=SecondsAt(DateTime.Now)+prefs.Field.AreaSeconds;fieldSecond=-1;});
                if(key>=0)LootMessage(KeyLabel(bindings[key]));
                else if(name==WisdomWindow)LootAction("Boss timers",false,WisdomPage);
                else if(name==TripWindow)LootAction("Plan trip",false,TripPage);
                else if(name==CraftWindow)ProjectSettings();
                else AdventureWindowSettings(name);
                WindowSlider("Opacity",key==3?prefs.CombatAlpha:key==4?prefs.TargetAlpha:opt.Alpha,10,100,n=>{
                    if(key==3)prefs.CombatAlpha=n;else if(key==4)prefs.TargetAlpha=n;else opt.Alpha=n;
                });
                WindowSlider("Scale",opt.Scale,60,175,n=>opt.Scale=n);
                WindowCheck("Click through to game",opt.Pass,b=>opt.Pass=b);
                if(key==10){
                    Section("Dashboard rows");
                    for(int i=0;i<dashboardLabels.Length;i++){
                        int bit=1<<i;
                        WindowCheck(dashboardLabels[i],(prefs.Field.DashboardRows&bit)!=0,b=>{
                            if(b)prefs.Field.DashboardRows|=bit;else prefs.Field.DashboardRows&=~bit;
                        });
                    }
                }
                if(key==11){
                    WindowCheck("Wishlist only",prefs.Field.OnlyWishlist,b=>{prefs.Field.OnlyWishlist=b;pickups.Clear();});
                    ToolNumber("Minimum value (c)",prefs.Field.MinimumValue,0,999999999,n=>{prefs.Field.MinimumValue=n;SaveWindows();DrawTool();});
                    ToolNumber("Fade after (s)",prefs.Field.FadeSeconds,3,120,n=>{prefs.Field.FadeSeconds=n;SaveWindows();DrawTool();});
                    Detail("Only verified mob pickups. Filters use combined loot value. Choose an item in search to add a custom alert.");
                }
                if(key==12)ToolNumber("Display seconds",prefs.Field.AreaSeconds,3,120,n=>{prefs.Field.AreaSeconds=n;SaveWindows();DrawTool();});
                if(key==14)Detail("Add at least one wishlist goal to see this window.");
                Foot("Changes are saved immediately. Global click-through takes priority.");
            });
        }
        FieldPanel MakeField(string name){
            var p=new FieldPanel{Option=prefs.Field.Window(name)};
            p.Body=new StackPanel();
            var stack=new StackPanel();var header=new DockPanel{Height=27};
            var close=new Button{Content="\uE8BB",Style=(Style)win.FindResource("Icon"),Width=22,Height=22,FontSize=11,Foreground=HintInk,Focusable=false,ToolTip="Hide "+name};
            Action hide=()=>{if(name=="Area summary")areaEnd=0;else if(name==ZoneWindow)zoneUntil=0;else ToggleField(name);p.Host.Hide();};
            close.Click+=delegate{hide();};DockPanel.SetDock(close,Dock.Right);header.Children.Add(close);
            p.Label=CardLabel(name,14,gold,true);p.Label.Cursor=Cursors.SizeAll;
            p.Label.MouseLeftButtonDown+=(s,e)=>{
                if(locked || p.Option.Pass || e.LeftButton!=MouseButtonState.Pressed)return;
                p.Dragging=true;e.Handled=true;
                try{p.Host.DragMove();}finally{p.Dragging=false;}
                SnapHost(p.Host);p.Option.X=p.Host.Left;p.Option.Y=p.Host.Top;PlaceField(p);Remember();
            };
            header.Children.Add(p.Label);stack.Children.Add(header);stack.Children.Add(p.Body);
            p.Frame=new Border{Child=stack,Padding=new Thickness(11,5,9,10),Width=name=="Area summary" || name==ZoneWindow?300:266,BorderThickness=new Thickness(1)};
            p.Host=new Window{Title="Gorgon "+name,WindowStyle=WindowStyle.None,AllowsTransparency=true,Background=Brushes.Transparent,
                Content=p.Frame,ResizeMode=ResizeMode.NoResize,SizeToContent=SizeToContent.WidthAndHeight,WindowStartupLocation=WindowStartupLocation.Manual,
                ShowInTaskbar=false,ShowActivated=false,FontFamily=sans};
            p.Host.SourceInitialized+=delegate{PanelInput(p);};
            p.Host.SizeChanged+=delegate{PlaceField(p);};
            p.Host.Closing+=(s,e)=>{if(!closed){e.Cancel=true;win.Dispatcher.BeginInvoke(hide);}};
            panels.Add(name,p);return p;
        }
        void PanelInput(FieldPanel p){
            bool pass=locked || p.Option.Pass;
            var hwnd=new WindowInteropHelper(p.Host).Handle;
            if(hwnd==IntPtr.Zero)return;
            int original=GetStyle(hwnd,-20),style=original|0x08000080;
            int changed=pass?style|0x20:style&~0x20;
            if(changed!=original)PutStyle(hwnd,-20,changed);
            p.Frame.IsHitTestVisible=!pass;
        }
        void PlaceField(FieldPanel p){
            if(p.Dragging)return;
            if(testing){p.Host.Left=p.Host.Top=-12000;return;}
            var src=PresentationSource.FromVisual(win);if(src==null)return;
            var dpi=src.CompositionTarget.TransformToDevice;
            var screen=Forms.Screen.FromHandle(handle).WorkingArea;
            double w=p.Frame.Width*p.Option.Scale/100.0,h=Math.Max(40,p.Host.ActualHeight);
            double x=IsCoordinate(p.Option.X)?p.Option.X:screen.Left/dpi.M11+(p.Option.Name==StockWindow || p.Option.Name==PlanWindow?26:p.Option.Name==CraftWindow?340:p.Option.Name==ZoneWindow?650:p.Option.Name==TodoWindow || p.Option.Name==VendorWindow?Math.Max(20,screen.Width/dpi.M11-w-24):25);
            double y=IsCoordinate(p.Option.Y)?p.Option.Y:screen.Top/dpi.M22+(p.Option.Name==TodoWindow || p.Option.Name==ZoneWindow || p.Option.Name=="Dashboard" || p.Option.Name==CraftWindow?60:p.Option.Name==TripWindow?290:p.Option.Name==WisdomWindow?510:p.Option.Name==StockWindow?60:p.Option.Name==PlanWindow?329:p.Option.Name==VendorWindow?460:p.Option.Name=="Loot ticker"?345:645);
            var area=Forms.Screen.FromRectangle(new System.Drawing.Rectangle((int)(x*dpi.M11),(int)(y*dpi.M22),(int)(w*dpi.M11),(int)(h*dpi.M22))).WorkingArea;
            p.Host.Left=Math.Max(area.Left/dpi.M11,Math.Min(x,area.Right/dpi.M11-w));
            p.Host.Top=Math.Max(area.Top/dpi.M22,Math.Min(y,area.Bottom/dpi.M22-h));
        }
        void DisplayField(string name,bool show,string key,Action<FieldPanel> draw){
            FieldPanel p;panels.TryGetValue(name,out p);
            if(!show){if(p!=null && p.Host.IsVisible)p.Host.Hide();return;}
            if(p==null)p=MakeField(name);
            if(p.Dragging)return;
            p.Host.Topmost=prefs.OnTop;p.Host.Opacity=testing?0:p.Option.Alpha/100.0;
            PanelInput(p);
            key+=gorgon?"|g":"|d";
            if(p.Key!=key){
                p.Key=key;ApplyFloatingStyle(p.Frame);p.Label.FontFamily=gorgon?serif:sans;
                p.Frame.LayoutTransform=new ScaleTransform(p.Option.Scale/100.0,p.Option.Scale/100.0);
                p.Body.Children.Clear();draw(p);
            }
            if(!p.Host.IsVisible){PlaceField(p);p.Host.Show();}
        }
        void TickDashboard(){
            bool show=FieldEnabled("Dashboard");
            var run=show && active!=null?active.Combined.Sessions.FirstOrDefault():null;
            FieldPanel panel;
            if(run!=dashboardRun && panels.TryGetValue("Dashboard",out panel))panel.Key=null;
            string key=run==null?"waiting":active.Loot.Last+"|"+run.AfterId+"|"+prefs.Field.DashboardRows;
            DisplayField("Dashboard",show,key,DrawDashboard);
            if(show && refreshDashboard!=null && run==dashboardRun)refreshDashboard();
        }
        void DrawDashboard(FieldPanel p){
            var run=active==null?null:active.Combined.Sessions.FirstOrDefault();
            dashboardRun=run;refreshDashboard=null;
            if(run==null){p.Label.Text="Dashboard";p.Body.Children.Add(CardLabel("Waiting for login",12,HintInk));return;}
            if(farmRevision!=active.Loot.Last || farmStart!=run.AfterId || farmTotal==null){
                farmStart=run.AfterId;farmRevision=active.Loot.Last;
                farmTotal=FarmPeriod.Bins(Enumerable.Empty<FieldGain>(),CurrentLoot(farmStart),0,long.MaxValue,1,LootMarket)[0];
            }
            int mask=prefs.Field.DashboardRows;
            var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
            var cells=new TextBlock[7];
            for(int i=0;i<cells.Length;i++)if((mask&(1<<i))!=0){
                var cell=new StackPanel{Margin=new Thickness(1,4,3,1)};
                cell.Children.Add(CardLabel(dashboardLabels[i],11,HintInk));
                cells[i]=CardLabel("",14,i==4 || i==5?gold:green,true);
                cell.Children.Add(cells[i]);grid.Children.Add(cell);
            }
            // Keep the same controls while the clock and XP change.
            long previousSeconds=-1,previousXP=-1,previousTokens=-1;
            bool live=run.Live;
            refreshDashboard=()=>{
                long seconds=run.Seconds(DateTime.Now,prefs.PauseIdle)??0;
                if(seconds==previousSeconds && run.XP==previousXP && run.Tokens==previousTokens && run.Live==live)return;
                previousSeconds=seconds;previousXP=run.XP;previousTokens=run.Tokens;live=run.Live;
                p.Label.Text=(run.Live?"Farm session    ":"Last session    ")+SessionDuration(seconds);
                double multiplier=seconds>0?3600.0/seconds:0;
                string[] values={Num(farmTotal.Kills),Num((long)Math.Round(farmTotal.Kills*multiplier)),Short(run.XP),Short((long)(run.XP*multiplier)),
                    CoinText(farmTotal.Value)+"c",CoinText(farmTotal.Value*multiplier)+"c",Num(run.Tokens)};
                for(int i=0;i<cells.Length;i++)if(cells[i]!=null && cells[i].Text!=values[i])cells[i].Text=values[i];
            };
            refreshDashboard();
            if(grid.Children.Count>0)p.Body.Children.Add(grid);
            if((mask&128)==0)return;
            foreach(var goal in MyGoals().OrderBy(g=>active.Loot.Count(g)>=g.Amount).Take(3)){
                long n=active.Loot.Count(goal);
                var row=new DockPanel{Margin=new Thickness(0,8,0,4)};
                var value=CardLabel(Num(n)+" / "+Num(goal.Amount),12,green,true);
                DockPanel.SetDock(value,Dock.Right);row.Children.Add(value);row.Children.Add(CardLabel(goal.Name,12,Surface("TextInk")));
                p.Body.Children.Add(row);
                var rail=new Grid{Height=4,Background=Surface("TrackBrush")};
                rail.Children.Add(new Border{Background=green,HorizontalAlignment=HorizontalAlignment.Left,Width=240*Math.Min(1,n/(double)Math.Max(1,goal.Amount))});
                p.Body.Children.Add(rail);
            }
        }
        IEnumerable<LootEvent> CurrentLoot(long start){
            var history=active.Loot.Entries;
            for(int i=history.Count-1;i>=0 && history[i].Id>start;i--)
                if(history[i].Session==start)yield return history[i];
        }
        void DrawTicker(FieldPanel p){
            foreach(var pick in pickups.Where(x=>x.Value>=prefs.Field.MinimumValue).Take(6)){
                var line=new DockPanel{Margin=new Thickness(0,4,0,2),Tag=pick,Background=Brushes.Transparent};
                line.Children.Add(ItemArt(LootItem.Find(pick.Type),30));
                var count=CardLabel(" ×"+Num(pick.Quantity),13,green,true);
                DockPanel.SetDock(count,Dock.Right);line.Children.Add(count);
                line.Children.Add(CardLabel(pick.Name,12.5,Surface("TextInk"),true));
                ItemTip(line,pick.Type,pick.Name,pick.Flags);p.Body.Children.Add(line);
            }
            if(p.Body.Children.Count==0)p.Body.Children.Add(CardLabel("Waiting for mob loot",12,HintInk));
        }
        void DrawArea(FieldPanel p){
            if(active==null || String.IsNullOrEmpty(active.Hunt.Area)){
                p.Body.Children.Add(LootLine("Waiting for an area in ChatLogs.",12,HintInk));return;
            }
            var a=AreaIntel.Build(active,active.Hunt.Area,MyGoals(),LootMarket);p.Label.Text=a.Name;
            p.Body.Children.Add(LootLine(AreaReport(a),12.5,Surface("TextInk")));
            var items=a.Rows.Where(x=>x.Pickup).GroupBy(x=>x.Name).OrderByDescending(g=>g.Count()).Take(4);
            if(items.Any())p.Body.Children.Add(LootLine("Past finds   "+String.Join(", ",items.Select(g=>g.Key)),12,green));
        }
        void TickField(){
            if(closed)return;
            if(choosing || allHidden){HideFields();ResetRules();return;}
            long now=SecondsAt(DateTime.Now);
            if(fieldSecond==now)return;
            fieldSecond=now;
            if(active!=null && (active.Visit!=observedVisit || active.Hunt.Area!=observedArea)){
                if(prefs.Field.AutoArea && !String.IsNullOrEmpty(active.Hunt.Area) && feed!=null && feed.Data.Online &&
                    now-active.LastVisitAt<=15 && now>=active.LastVisitAt-2)areaEnd=now+prefs.Field.AreaSeconds;
                zoneUntil=FieldEnabled(ZoneWindow) && !String.IsNullOrEmpty(active.Hunt.Area) && feed!=null && feed.Data.Online &&
                    now-active.LastVisitAt<=15 && now>=active.LastVisitAt-2?now+prefs.Field.AreaSeconds:0;
                observedVisit=active.Visit;observedArea=active.Hunt.Area;
            }
            CheckRules(now);
            if(testing)return;
            TickCraft(now);TickCompanions(now);
            TickAdventure(now);TickActivity(now);
            TickDashboard();
            pickups.RemoveAll(x=>now-x.At>=prefs.Field.FadeSeconds);
            string key=pickups.Count==0?"empty":pickups.Count+"/"+pickups[0].At+"/"+pickups[0].Quantity+"/"+pickups[0].Type;
            DisplayField("Loot ticker",FieldEnabled("Loot ticker"),key,DrawTicker);
            FieldPanel panel;
            if(panels.TryGetValue("Loot ticker",out panel) && panel.Host.IsVisible)
                foreach(FrameworkElement child in panel.Body.Children){
                    var item=child.Tag as TickerLine;
                    if(item!=null)child.Opacity=Math.Max(.15,Math.Min(1,(prefs.Field.FadeSeconds-now+item.At)*3.0/prefs.Field.FadeSeconds));
                }
            DisplayField("Area summary",areaEnd>now,observedArea+"|"+observedVisit+"|"+areaEnd,DrawArea);
        }
    }
}
