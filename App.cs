using System;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using System.Threading.Tasks;
using Forms=System.Windows.Forms;

[assembly:AssemblyTitle("Gorgon Prodigy")]
[assembly:AssemblyProduct("Gorgon Prodigy")]
[assembly:AssemblyDescription("XP and loot tracker for Project Gorgon")]
[assembly:AssemblyVersion("1.25.0.0")]
[assembly:AssemblyFileVersion("1.25.0.0")]
namespace GorgonProdigy {
    public sealed partial class Overlay {
        readonly Window win;
        readonly Settings prefs;
        Reader feed,building;
        DispatcherTimer ticker=new DispatcherTimer();
        bool loading,locked,hotkey,saveError,testing,closed;
        bool returnToSettings;
        bool confirmingExit;
        double beforeExitOpacity;
        int version=-1,page,loadId;
        int chosenPeriod;
        static readonly int[] Periods={5,15,60,0};
        DateTime retry;
        Skill editing;
        long editId;
        IntPtr handle;
        const int keyId=8735;
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint mods,uint key);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd,int id);
        [DllImport("user32.dll",EntryPoint="GetWindowLongW")] static extern int GetStyle(IntPtr hwnd,int n);
        [DllImport("user32.dll",EntryPoint="SetWindowLongW")] static extern int PutStyle(IntPtr hwnd,int n,int style);
        T F<T>(string name) where T:class{return (T)win.FindName(name);}
        FrameworkElement El(string name){return F<FrameworkElement>(name);}
        TextBlock Tx(string name){return F<TextBlock>(name);}
        TextBox Box(string name){return F<TextBox>(name);}
        Button Btn(string name){return F<Button>(name);}
        void On(string name,Action a){Btn(name).Click+=delegate{a();};}
        void Vis(string name,bool yes){El(name).Visibility=yes?Visibility.Visible:Visibility.Collapsed;}
        public Overlay(Settings settings,bool test) {
            prefs=settings;testing=test;
            using(Stream stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Overlay.xaml"))win=(Window)XamlReader.Load(stream);
            SetupAppearance();
            SetupHotkeys();
            Tx("TitleText").SizeChanged+=(sender,e)=>{if(e.WidthChanged)FitTitle();};
            win.Topmost=prefs.OnTop;win.Opacity=prefs.Alpha/100.0;
            SetupTargets();
            SetupBuffs();
            SetupUpdates();
            SetupSessions();
            SetupFarm();SetupReminders();SetupShare();
            SetupListTools();SetupLoot();SetupTools();
            On("UndoButton",UndoRemoval);
            On("Exit",AskToClose);
            On("CancelExit",CancelExit);
            On("ConfirmExit",()=>{if(confirmingExit)win.Close();});
            On("Mini",()=>win.WindowState=WindowState.Minimized);
            On("Recent",()=>Choose(0));On("Pinned",()=>Choose(1));On("All",()=>Choose(2));
            On("Matches",()=>Choose(3));
            On("ReadAll",()=>Acknowledge(false));On("ReadColumn",()=>Acknowledge(true));
            F<CheckBox>("AutoShow").Checked+=delegate{ShowThresholdHelp();};
            F<CheckBox>("AutoShow").Unchecked+=delegate{ShowThresholdHelp();};
            Box("ShowPercent").TextChanged+=delegate{ShowThresholdHelp();};
            Box("ShowPercent").GotKeyboardFocus+=delegate{Box("ShowPercent").SelectAll();};
            On("Compact",Compact);On("Lock",ToggleLock);
            On("Gear",()=>{if(page==2 || returnToSettings)Back();else OpenOptions();});
            On("SettingsTarget",OpenTargets);
            F<TabControl>("SettingsTabs").SelectionChanged+=delegate{
                if(page==2)F<ScrollViewer>("Secondary").ScrollToTop();
            };
            Box("PathBox").TextChanged+=delegate{Vis("FolderError",false);};
            On("Back",NavigateBack);On("Cancel",Back);On("Save",SaveOptions);
            On("AddSkill",OpenPicker);
            Box("FindSkill").TextChanged+=delegate{
                if(page==3){ListSkills();F<ScrollViewer>("SkillScroll").ScrollToTop();}
            };
            On("SaveRank",SaveRank);
            On("Sync",Sync);On("Reset",()=>{
                if(editing==null || !ValidEdit())return;
                editing.Clear(prefs);
                if(editing.LastId==0 && !editing.FromSheet && !active.HasProdigyRecord(editing.Name)) {
                    active.Skills.Remove(editing.Name);prefs.Skills.Remove(editing.Pref);
                }
                Remember();Back();
            });
            On("Browse",Browse);On("Default",()=>Box("PathBox").Text=Reader.DefaultFolder);
            foreach(int minutes in Periods) {
                int value=minutes;
                On("Rate"+value,()=>SelectPeriod(value));
            }
            SetupSlider("Scale","%");
            SetupSlider("Limit","");
            SetupSlider("Rows","");
            SetupSlider("Alpha","%",()=>win.Opacity=F<Slider>("Alpha").Value/100.0);
            SetupSlider("TargetAlpha","%",()=>{
                if(floatWin!=null)floatWin.Opacity=TargetOpacity;
                if(prefs.TargetEnabled && !testing)opacityPreviewUntil=DateTime.UtcNow.AddSeconds(5);
            });
            SetupSlider("CombatAlpha","%",()=>{
                if(combatWin!=null)combatWin.Opacity=CombatOpacity;
            });
            El("Drag").MouseLeftButtonDown+=(o,e)=>{
                if(locked)return;
                if(e.ClickCount>1){if(page==0)Compact();else if(WorkspacePage)ToggleWorkspace();}
                else if(e.LeftButton==MouseButtonState.Pressed){win.DragMove();SnapHost(win);Remember();}
            };
            win.PreviewKeyDown+=(o,e)=>{
                if(confirmingExit){
                    if(e.Key==Key.Escape){CancelExit();e.Handled=true;}
                    return;
                }
                if(capturing>=0){CaptureKey(e);return;}
                if(WorkspaceSearchKey(e)){e.Handled=true;return;}
                if(HandleListKey(e)){e.Handled=true;return;}
                if(page==6 && renaming && (e.Key==Key.Enter || e.Key==Key.Escape)){
                    if(e.Key==Key.Enter)SaveRunName();else EditRunName(false);
                    e.Handled=true;
                }
                else if(e.Key==Key.Escape && page!=0){NavigateBack();e.Handled=true;}
                else if(e.Key==Key.Enter && page==1){
                    if(El("SaveRank").IsVisible && (Box("ManualRank").IsKeyboardFocused || Box("ManualRegular").IsKeyboardFocused))SaveRank();
                    else Sync();
                    e.Handled=true;
                }
                else if(e.Key==Key.Enter && page==3 && Box("FindSkill").IsKeyboardFocused){
                    var matches=F<UniformGrid>("Candidates").Children.Cast<Button>().Concat(F<UniformGrid>("SkillChoices").Children.Cast<Button>());
                    if(matches.Count()==1)matches.First().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    e.Handled=true;
                }
                else if(e.Key==Key.Enter && page==2 && (Box("ShowPercent").IsKeyboardFocused || Box("GoalBox").IsKeyboardFocused)){SaveOptions();e.Handled=true;}
            };
            win.SourceInitialized+=delegate{
                handle=new WindowInteropHelper(win).Handle;
                HwndSource.FromHwnd(handle).AddHook(Hook);
                BindHotkeys();
                Refresh();
            };
            win.Closed+=delegate{
                closed=true;ticker.Stop();if(noticeWin!=null)noticeWin.Close();if(floatWin!=null)floatWin.Close();
                if(combatWin!=null)combatWin.Close();if(goalWindow!=null)goalWindow.Close();
                CloseFields();UnbindHotkeys();Remember();if(archive!=null)archive.Save(feed,true);
            };
            win.SizeChanged+=delegate{KeepOnScreen();};
            AddHandles();
            Layout();
            var area=SystemParameters.WorkArea;
            win.Left=double.IsNaN(prefs.X)?area.Right-prefs.Width*prefs.Scale/100.0-26:prefs.X;
            win.Top=double.IsNaN(prefs.Y)?area.Top+64:prefs.Y;
            ticker.Interval=TimeSpan.FromMilliseconds(320);
            ticker.Tick+=delegate{Tick();TickLoot();TickNotices(DateTime.Now);TickField();TickFloating(DateTime.Now);TickTarget();TickBuffs();if(!testing)TickCombat();};
        }
        // The main X asks first. Automatic restarts use the normal close path.
        void AskToClose(){
            if(confirmingExit || installing || closed || locked)return;
            StopCapture();
            confirmingExit=true;
            beforeExitOpacity=win.Opacity;
            Tx("ExitMessage").Text=downloading!=null?"Closing will cancel the update download.":
                page==2 || page==1 || renaming?"Changes you haven’t saved will be lost.":
                "The tracker and its floating windows will close.";
            win.Opacity=1;
            El("TrackerBody").IsEnabled=false;
            Vis("ExitPrompt",true);
            Btn("CancelExit").Focus();
        }
        void CancelExit(){
            if(!confirmingExit)return;
            confirmingExit=false;
            Vis("ExitPrompt",false);
            El("TrackerBody").IsEnabled=true;
            win.Opacity=beforeExitOpacity;
            Btn("Exit").Focus();
        }
        void Compact() {
            if(page!=0)return;
            prefs.Compact=!prefs.Compact;Refresh();Remember();
        }
        void KeepOnScreen() {
            if(!win.IsLoaded || win.WindowState!=WindowState.Normal || testing)return;
            var src=PresentationSource.FromVisual(win);
            if(src==null)return;
            var scale=src.CompositionTarget.TransformToDevice;
            var rect=new System.Drawing.Rectangle((int)(win.Left*scale.M11),(int)(win.Top*scale.M22),Math.Max(1,(int)(win.ActualWidth*scale.M11)),Math.Max(1,(int)(win.ActualHeight*scale.M22)));
            var bounds=Forms.Screen.FromRectangle(rect).WorkingArea;
            FitTracker(new Rect(bounds.Left/scale.M11,bounds.Top/scale.M22,bounds.Width/scale.M11,bounds.Height/scale.M22));
        }
        void FitTracker(Rect bounds){
            win.Left=Math.Max(bounds.Left,Math.Min(win.Left,bounds.Right-win.ActualWidth));
            win.Top=Math.Max(bounds.Top,Math.Min(win.Top,bounds.Bottom-win.ActualHeight));
        }
        void AddHandles() {
            var handles=F<Grid>("Handles");
            foreach(int side in new[]{-1,1}) {
                int direction=side;
                var thumb=new Thumb{Width=6,HorizontalAlignment=side>0?HorizontalAlignment.Right:HorizontalAlignment.Left,Cursor=Cursors.SizeWE,Margin=new Thickness(0,7,0,7),Opacity=0};
                double start=0,initial=0,x=0;
                thumb.DragStarted+=delegate{start=Forms.Cursor.Position.X;initial=PanelWidth;x=win.Left;};
                thumb.DragDelta+=delegate{
                    double dp=PresentationSource.FromVisual(win).CompositionTarget.TransformToDevice.M11;
                    double scale=prefs.Scale/100.0;
                    double delta=(Forms.Cursor.Position.X-start)/dp/scale;
                    if(page!=0)SetPanelWidth(initial+delta*direction);
                    else prefs.Width=Math.Max(326,Math.Min(860,initial+delta*direction));
                    if(direction<0)win.Left=x+(initial-PanelWidth)*scale;
                    Layout();
                };
                thumb.DragCompleted+=delegate{FinishResize(initial);};
                handles.Children.Add(thumb);
            }
            var bottom=new Thumb{Height=8,Cursor=Cursors.SizeNS,VerticalAlignment=VerticalAlignment.Bottom,
                Opacity=0,Visibility=Visibility.Collapsed,Margin=new Thickness(8,0,8,0)};
            double top=0,height=0;
            bottom.DragStarted+=delegate{top=Forms.Cursor.Position.Y;height=El("ToolScroll").ActualHeight;};
            bottom.DragDelta+=delegate{
                double dy=(Forms.Cursor.Position.Y-top)/PresentationSource.FromVisual(win).CompositionTarget.TransformToDevice.M22;
                prefs.Field.ToolHeight=Settings.Clip((int)(height+dy*100/prefs.Scale),180,950);
                Layout();
            };
            bottom.DragCompleted+=delegate{Remember();};
            handles.Children.Add(bottom);toolResize=bottom;
        }
        Thumb toolResize;
        void Layout() {
            double scale=prefs.Scale/100.0;
            var frame=El("Frame");
            double extra=page==0 && sideBars.Count>0?El("ThresholdColumn").Width:0;
            frame.Width=extra>0?Math.Min(prefs.Width+extra,Math.Max(326+extra,SystemParameters.WorkArea.Width/scale)):PanelWidth;
            if(toolResize!=null)toolResize.Visibility=page==10 && !InMenu?Visibility.Visible:Visibility.Collapsed;
            El("Logo").Margin=new Thickness(0,0,prefs.Width<352?5:10,0);
            frame.LayoutTransform=new ScaleTransform(scale,scale);
            double available=SystemParameters.WorkArea.Height/scale-(El("TokenToast").Visibility==Visibility.Visible?35:0);
            El("Secondary").MaxHeight=Math.Max(160,available-107);
            // Leave room for each row to round up to a physical pixel at fractional DPI.
            El("SessionScroll").MaxHeight=Math.Max(126,Math.Min(6*63,available-433));
            El("CompareScroll").MaxHeight=Math.Max(150,Math.Min(400,available-460));
            El("EnemyScroll").MaxHeight=Math.Max(175,Math.Min(432,available-340));
            bool threshold=prefs.AutoShow && prefs.XpMode==0;
            bool icons=threshold && prefs.Width<370;
            Vis("SortLabel",!icons);Vis("FilterLabel",!icons);
            Vis("SortIcon",icons);Vis("FilterIcon",icons);
            Vis("Player",prefs.Width>=(threshold?421:365));
            SizeMenu(available);LayoutWorkspace();
            SizeShortcuts();
            El("LootScroll").MaxHeight=Math.Max(160,Math.Min(430,available-400));
            double row=BarHeight;
            double space=available-176-(El("QuickBar").Visibility==Visibility.Visible?41:0)-(El("UpdateBanner").Visibility==Visibility.Visible?44:0)-(prefs.BuffEnabled?162:0)-(mode==3?El("AlertTools").ActualHeight+El("PastAlerts").ActualHeight+20:0);
            El("SkillLog").MaxHeight=Math.Max(90,Math.Min(space,prefs.Rows*(prefs.Compact?46:77)+10));
            double capacity=Math.Max(1,Math.Min(prefs.Rows,Math.Floor(space/row)));
            El("ThresholdScroll").MaxHeight=sideBars.Count<=capacity?Double.PositiveInfinity:row*capacity;
            El("ColumnHeading").Height=prefs.Compact?30:36;
            // Avoid a one-pixel scrollbar when a newly promoted row exactly fills
            // the requested number of bars at fractional desktop scaling.
            El("Scroll").MaxHeight=bars.Count<=capacity?Double.PositiveInfinity:row*capacity;
            bool tight=prefs.Width<430 && threshold;
            El("T1").Margin=new Thickness(tight?1:7,0,tight?1:7,0);
            El("T3").Margin=new Thickness(0,0,tight?1:7,0);
            El("Drag").Height=prefs.Compact && page==0?38:46;
            El("Tabs").Height=prefs.Compact?31:37;
        }
        void RememberPosition(){
            if(trackerAnchor.HasValue){prefs.X=trackerAnchor.Value.X;prefs.Y=trackerAnchor.Value.Y;}
            else if(win.WindowState==WindowState.Normal && !Double.IsNaN(win.Left)) {prefs.X=win.Left;prefs.Y=win.Top;}
        }
        void Remember() {
            if(testing)return;
            RememberPosition();
            saveError=!prefs.Save(Settings.FileName);
        }
        IntPtr Hook(IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool handled) {
            if(msg==0x312){
                int command=wp.ToInt32()-keyId;
                if(command>=0 && command<bindings.Length){
                    RunHotkey(command);handled=true;
                }
            }
            return IntPtr.Zero;
        }
        void ToggleLock() {
            if(!hotkey || (page!=0 && !locked) || confirmingExit)return;
            locked=!locked;
            int flags=GetStyle(handle,-20);
            const int mask=0x08000020;
            PutStyle(handle,-20,locked?flags|mask:flags&~mask);
            El("Frame").IsHitTestVisible=!locked;
            CombatLock();GoalLock();
            foreach(var field in panels.Values)PanelInput(field);
            Refresh();
        }
        void SetupSlider(string name,string suffix,Action preview=null){
            var slider=F<Slider>(name);
            var label=Tx(name+"Val");
            label.Text=(int)slider.Value+suffix;
            slider.ValueChanged+=delegate{
                label.Text=(int)slider.Value+suffix;
                if(page==2 && preview!=null)preview();
            };
        }
        double TargetOpacity {get{return (page==2?F<Slider>("TargetAlpha").Value:prefs.TargetAlpha)/100.0;}}
        double CombatOpacity {get{return (page==2?F<Slider>("CombatAlpha").Value:prefs.CombatAlpha)/100.0;}}
        // Taller panels can be pushed up by KeepOnScreen. Save the dashboard's
        // position once, across nested panels, including intervening saves.
        Point? trackerAnchor;
        void Panel(int index){
            LeavingTools(index);
            if(page==0 && index!=0 && !double.IsNaN(win.Left) && !double.IsNaN(win.Top))
                trackerAnchor=new Point(win.Left,win.Top);
            CloseSkillMenu();
            if(index!=6)renaming=false;
            bool leavingSettings=page==2 && index!=2;
            if(index!=4 && index!=5)returnToSettings=false;
            else if(page==2)returnToSettings=true;
            Btn("Back").ToolTip=returnToSettings?"Back to settings":ReturnLabel;
            page=index;
            if(leavingSettings){
                opacityPreviewUntil=DateTime.MinValue;
                if(floatWin!=null)floatWin.Opacity=TargetOpacity;
                if(combatWin!=null)combatWin.Opacity=CombatOpacity;
            }
            Vis("Dashboard",index==0);Vis("Workspace",index!=0);Vis("Secondary",index!=0);Vis("Options",index==2);Vis("Edit",index==1);Vis("Picker",index==3);
            Vis("TargetOptions",index==4);
            Vis("BuffOptions",index==5);
            Vis("SessionPanel",index==6);
            Vis("FarmPanel",index==7);Vis("SharePanel",index==8);
            Vis("LootPanel",index==9);
            Vis("ToolsPanel",index==10);NavigationBar();
            Vis("SessionHeader",index==6);
            Vis("Compact",index==0);Vis("Lock",index==0);
            if(index!=0)F<ScrollViewer>("Secondary").ScrollToTop();
            win.Opacity=index==0?prefs.Alpha/100.0:1;
            Layout();
            if(index==0 && trackerAnchor.HasValue){
                win.UpdateLayout();
                win.Left=trackerAnchor.Value.X;win.Top=trackerAnchor.Value.Y;
                trackerAnchor=null;KeepOnScreen();
            }
        }
        void Back(){
            if(page==10 && ToolBack())return;
            if(page==9 && LootBack())return;
            if(page==8){F<System.Windows.Controls.Image>("SharePreview").Source=null;Tx("Subtitle").Text="Session";Panel(6);ShowSession();return;}
            if(page==2){
                ShowReminders(false);
                ShowHotkeys(false);
                ApplyAppearance(prefs.GorgonTheme);
            }
            editing=null;
            if(returnToSettings){
                Tx("Subtitle").Text="Settings";
                Panel(2);
                if(floatWin!=null)floatWin.Opacity=TargetOpacity;
                if(combatWin!=null)combatWin.Opacity=CombatOpacity;
                return;
            }
            if(backToHistory && page==2){
                backToHistory=false;
                OpenSession();
                RunTab("History");
                return;
            }
            if(ReturnToMenu())return;
            Panel(0);Refresh();
        }
        void SettingsTab(string name){
            F<TabItem>(name+"Tab").IsSelected=true;
        }
        void ShowThresholdHelp() {
            bool enabled=F<CheckBox>("AutoShow").IsChecked==true;
            Box("ShowPercent").IsEnabled=enabled;
            Box("ShowPercent").Opacity=enabled?1:.55;
            int value;
            bool valid=Settings.TryThreshold(Box("ShowPercent").Text,out value);
            Tx("ShowHelp").Foreground=enabled && !valid?Ink("FFBB91"):dim;
            Tx("ShowHelp").Text=!enabled?"Show a separate column beside Pinned.":
                !valid?"Enter 0.1 to 99.9 with up to one decimal place.":
                "Skills at "+(value/10m).ToString("0.#",US)+"% move beside Pinned. Click a red dot to clear it.";
        }
        void SelectPeriod(int minutes) {
            chosenPeriod=minutes;
            foreach(int n in Periods) {
                var button=Btn("Rate"+n);
                button.Background=n==minutes?gold:Surface("ButtonBrush");
                button.Foreground=n==minutes?Ink("151B25"):Surface("SoftInk");
            }
            Tx("RateInfo").Text=minutes==0?"Average gains since login.":
                "Average the last "+minutes+" minutes, or time since login if shorter.";
        }
        void OpenOptions() {
            editing=null;
            directSettingsEditor=false;
            Vis("HotkeyBack",true);Vis("AlertsBack",true);
            backToHistory=false;
            LoadRunOptions();
            LoadReminders();
            BeginHotkeyEdit();
            SettingsTab("Display");
            Tx("Subtitle").Text="Settings";
            SelectPeriod(prefs.RateMinutes);
            F<CheckBox>("SkillActiveTime").IsChecked=prefs.ActiveRates;
            Box("ShowPercent").Text=prefs.ShowAtText;
            F<CheckBox>("AutoShow").IsChecked=prefs.AutoShow;
            ShowThresholdHelp();
            F<CheckBox>("Always").IsChecked=prefs.OnTop;
            F<CheckBox>("ShowCombat").IsChecked=prefs.ShowCombatClock;
            F<CheckBox>("AutoUpdateCheck").IsChecked=prefs.CheckUpdatesAtStartup;
            F<Slider>("Scale").Value=prefs.Scale;F<Slider>("Alpha").Value=prefs.Alpha;
            F<Slider>("TargetAlpha").Value=prefs.TargetAlpha;F<Slider>("CombatAlpha").Value=prefs.CombatAlpha;
            F<Slider>("Limit").Value=prefs.Recent;F<Slider>("Rows").Value=prefs.Rows;
            Box("PathBox").Text=prefs.Folder;
            Vis("FolderError",false);
            RefreshSheetStatus();
            ApplyAppearance(prefs.GorgonTheme);
            Panel(2);
        }
        void RefreshSheetStatus(){
            var data=feed==null?null:feed.Data;
            bool ready=active!=null && data!=null && feed.Issue==null && !feed.NeedReload;
            Tx("LogHeading").Text=ready?active.Name+"  ·  "+(data.Online?"This login":"Last login"):"Chat log setup";
            Tx("LogStatus").Text=feed==null?"Reading log history…":feed.Issue??(!ready?"Waiting for a login record.":
                (data.LoginAwards==0?"No Prodigy XP messages yet.":Num(data.LoginAwards)+" Prodigy XP "+(data.LoginAwards==1?"message":"messages")+" read.")+
                "   ·   "+Num(data.LoginRegular)+" regular gains");
            Tx("LogGuide").Text=!ready?"In Project Gorgon, enable Chat Log under GUI, then log in again. Basic tracking works without VIP.":
                !data.Online?"Tracking resumes when the game logs your next login.":
                data.LoginAwards==0 && data.LoginRegular>0?"Skill XP is active. Prodigy tokens and progress use separate awards.":
                data.LoginAwards==0?"Keep English XP status messages on. Use All → Add skill to enter your current bar before the first gain.":
                "XP tracking is active. Select a skill to sync its balance or use All → Add skill to start another.";
            Tx("ExtraStatus").Text=ready?(data.HasCombat?"Combat records found.":"No combat records yet. Kill estimates need matching hits.")+
                (data.HasDetailedXP?" Detailed levels found.":" You can enter missing levels by hand."):"Combat records help match XP to enemies.";
            var sheet=active==null?null:active.Report;
            string status=(feed==null?null:feed.SheetIssue)??"A character sheet is optional.";
            if(sheet!=null) {
                int usable=sheet.Skills.Values.Count(x=>x.Current>=0);
                status=sheet.Player+"  ·  "+sheet.Area+"  ·  "+sheet.At.ToString("MMM d, HH:mm",US)+"\n"+
                    (usable==0?"The sheet contains no Prodigy balances. Using log estimates and your synced values.":usable+" Prodigy balances from the character sheet.");
            }
            Tx("SheetStatus").Text=status;
        }
        void Browse(){
            using(var d=new Forms.FolderBrowserDialog {Description="Choose the Project Gorgon ChatLogs folder",ShowNewFolderButton=false,SelectedPath=Box("PathBox").Text}) {
                if(d.ShowDialog(new Owner(handle))==Forms.DialogResult.OK)Box("PathBox").Text=d.SelectedPath;
            }
        }
        class Owner:Forms.IWin32Window {public IntPtr Handle{get;private set;}public Owner(IntPtr h){Handle=h;}}
        void SaveOptions() {
            ShowReminders(false);
            if(capturing>=0)StopCapture();
            ShowHotkeys(false);
            bool auto=F<CheckBox>("AutoShow").IsChecked==true;
            int threshold;
            if(!Settings.TryThreshold(Box("ShowPercent").Text,out threshold)) {
                if(auto) {
                    SettingsTab("Tracking");
                    ShowThresholdHelp();
                    El("SettingsTabs").UpdateLayout();
                    Box("ShowPercent").Focus();Box("ShowPercent").SelectAll();return;
                }
                threshold=prefs.ShowAtTenths;
            }
            int goal;
            if(!ReadGoal(out goal))return;
            string folder=Box("PathBox").Text.Trim().Trim('"');
            bool change=!String.Equals(folder,prefs.Folder,StringComparison.OrdinalIgnoreCase);
            if(change && !Directory.Exists(folder)){
                SettingsTab("Logs");
                Tx("FolderError").Text="Choose an existing ChatLogs folder.";Vis("FolderError",true);
                El("SettingsTabs").UpdateLayout();Box("PathBox").Focus();return;
            }
            if(!SaveHotkeys())return;
            prefs.GorgonTheme=gorgon;
            SaveReminders();
            if(goal==0 && prefs.DailyGoal>0){
                int previous=prefs.DailyGoal;
                OfferUndo("Removed daily token goal",()=>{if(prefs.DailyGoal!=0)return false;prefs.DailyGoal=previous;return true;});
            }
            prefs.DailyGoal=goal;
            prefs.PauseIdle=F<CheckBox>("IdleCheck").IsChecked==true;
            prefs.TokenBanner=F<CheckBox>("BannerCheck").IsChecked==true;
            prefs.TokenSound=F<CheckBox>("SoundCheck").IsChecked==true;
            if(!prefs.TokenBanner)Vis("TokenToast",false);
            prefs.OnTop=F<CheckBox>("Always").IsChecked==true;
            prefs.ShowCombatClock=F<CheckBox>("ShowCombat").IsChecked==true;
            prefs.CheckUpdatesAtStartup=F<CheckBox>("AutoUpdateCheck").IsChecked==true;
            prefs.AutoShow=auto;prefs.ShowAtTenths=threshold;
            if(!auto)prefs.ThresholdViews.Clear();
            prefs.RateMinutes=chosenPeriod;
            prefs.ActiveRates=F<CheckBox>("SkillActiveTime").IsChecked==true;
            prefs.Folder=folder;prefs.Scale=(int)F<Slider>("Scale").Value;prefs.Alpha=(int)F<Slider>("Alpha").Value;
            prefs.TargetAlpha=(int)F<Slider>("TargetAlpha").Value;prefs.CombatAlpha=(int)F<Slider>("CombatAlpha").Value;
            prefs.Recent=(int)F<Slider>("Limit").Value;prefs.Rows=(int)F<Slider>("Rows").Value;
            win.Topmost=prefs.OnTop;
            Remember();Back();if(change)Load();
        }
        void OpenPicker() {
            if(!CanAdd()){Back();return;}
            Tx("Subtitle").Text="Add skill";
            Box("FindSkill").Clear();
            ListSkills();
            Panel(3);
            F<ScrollViewer>("SkillScroll").ScrollToTop();
            Box("FindSkill").Focus();
        }
        void ListSkills(){
            if(!CanAdd()){Back();return;}
            var report=active.Report;
            Tx("ReportInfo").Text="Choose a skill with Prodigy unlocked for "+active.Name+". Enter its current XP to start tracking.";
            string query=Box("FindSkill").Text.Trim();
            var capped=F<UniformGrid>("Candidates");
            var others=F<UniformGrid>("SkillChoices");
            capped.Children.Clear();others.Children.Clear();
            foreach(string name in Hunt.ProdigySkills.OrderBy(x=>x,StringComparer.OrdinalIgnoreCase)){
                if(!CanSyncNew(name) || name.IndexOf(query,StringComparison.OrdinalIgnoreCase)<0)continue;
                SheetSkill info=null;
                if(report!=null)report.Skills.TryGetValue(name,out info);
                var rank=active.Levels(name);
                string label=name+(rank.Regular<0 && rank.Prodigy<0?"":"  "+rank.Text);
                var row=new Button {Content=new TextBlock{Text=label,TextWrapping=TextWrapping.Wrap,TextAlignment=TextAlignment.Center},
                    Background=Surface("ButtonBrush"),Margin=new Thickness(2),Padding=new Thickness(3,7,3,7)};
                row.Click+=delegate{
                    Skill skill;
                    if(!active.Skills.TryGetValue(name,out skill)){
                        skill=new Skill(name,active.Key,prefs);
                        if(info!=null)skill.ApplySheet(info,report.At);
                    }
                    OpenSkill(skill);
                };
                (info!=null && info.Capped?capped:others).Children.Add(row);
            }
            Vis("SheetHeading",capped.Children.Count>0);
            Vis("OtherHeading",others.Children.Count>0);
            Tx("OtherHeading").Text=capped.Children.Count>0?"Other skills":"Prodigy skills";
            Vis("NoSkill",capped.Children.Count+others.Children.Count==0);
        }
        void DetailStats(Skill s) {
            long gained=s.Session==feed.Data.Session?s.LoginXP:0;int tokens=s.Session==feed.Data.Session?s.LoginTokens:0;
            string source=s.NeedsBalance?"Prodigy XP":s.FromSheet?"Character sheet":s.Synced?"Manually synced":s.Exact?"Log balance":s.Minimum?"Minimum logged XP":"Log estimate";
            var rank=active.Levels(s.Name);
            string level="   ·   Level "+rank.Text;
            bool regular=rank.Regular<0 || rank.RegularManual,prodigy=rank.Prodigy<0 || rank.Manual;
            Vis("RegularInput",regular);Vis("ProdigyInput",prodigy);
            Vis("MissingRank",regular || prodigy);
            Vis("SaveRank",active.Skills.ContainsKey(s.Name));
            var pace=s.Measure(feed.Data,rateTime,prefs.RateMinutes);
            string rate=pace.Seconds==0?"— XP/h":RateText(pace.PerHour,true);
            string eta=EtaText(pace.EtaSeconds,s.Minimum);
            Tx("Stats").Text=s.NeedsBalance?source+level+"\nCurrent XP unknown":source+level+"\n"+s.Prefix+Num(s.Current)+" / "+Num(s.Target)+" XP\nThis login    +"+Num(gained)+" XP   ·   "+tokens+(tokens==1?" token":" tokens")+
                "\n"+Period+"    "+rate+"\nNext token at this pace    "+eta+(pace.XP>0?"\n"+pace.Quality+"   ·   "+pace.Samples+" earning seconds":"");
        }
        void SaveRank(){
            Tick();
            if(page!=1 || !ValidEdit() || !active.Skills.ContainsKey(editing.Name))return;
            if(!ApplyLevels())return;
            Remember();Back();
        }
        bool ReadLevel(string field,out int level){
            string text=Box(field).Text.Trim();
            level=-1;
            if(text.Length==0 || Int32.TryParse(text,System.Globalization.NumberStyles.None,US,out level))return true;
            Tx("RankHint").Text="Use whole numbers starting at 0, or leave blank.";
            Box(field).Focus();Box(field).SelectAll();return false;
        }
        bool ApplyLevels(){
            var current=active.Levels(editing.Name);
            bool regular=current.Regular<0 || current.RegularManual,prodigy=current.Prodigy<0 || current.Manual;
            int skillLevel=-1,prodigyLevel=-1;
            if(regular && !ReadLevel("ManualRegular",out skillLevel))return false;
            if(prodigy && !ReadLevel("ManualRank",out prodigyLevel))return false;
            if(regular && skillLevel!=editing.Pref.ManualRegular){
                editing.Pref.ManualRegular=skillLevel;
                editing.SaveSetting(prefs);
            }
            if(prodigy && prodigyLevel!=editing.ManualLevel)editing.SetManualLevel(prefs,prodigyLevel);
            return true;
        }
        void OpenSkill(Skill s) {
            editing=s;editId=s.LastId;
            Tx("Subtitle").Text=s.Name;
            DetailStats(s);
            var rank=active.Levels(s.Name);
            Box("ManualRegular").Text=rank.RegularManual?rank.Regular.ToString(US):"";
            Box("ManualRank").Text=rank.Manual?rank.Prodigy.ToString(US):"";
            Tx("RankHint").Text="Optional. Leave a level blank if unknown. Game records take priority.";
            Box("Balance").Text=s.Exact?Num(s.Current):"";
            Box("Threshold").Text=Num(s.Target);
            Tx("Explain").Text=s.Exact?"Tracked from the last known value.":s.Minimum?"Earlier XP is unknown. The bar shows the minimum logged amount.":"Possible range from the logs   "+Num(s.Low)+" – "+Num(s.High);
            bool adding=s.NeedsBalance;
            Btn("Sync").Content=adding?"Sync and pin":"Sync XP";
            if(adding) {
                Tx("Stats").Text=active.Name+"   ·   "+active.Server+(rank.Regular<0 && rank.Prodigy<0?"":"   ·   Level "+rank.Text);
                Tx("Explain").Text="Enter your current Prodigy XP from the game. Enter 0 only for a new bar.";
            }
            Tx("Validation").Text=s.Conflict?"A token award disagreed with the synced amount. Check the current in-game value.":"";
            Vis("Validation",s.Conflict);Vis("Reset",s.Pref.SyncTicks!=0 || s.Pref.Target>0);
            Panel(1);Box("Balance").Focus();Box("Balance").SelectAll();
        }
        bool ValidEdit(){
            if(editing==null || active==null || editing.Player!=active.Key || feed.NeedReload || feed.Issue!=null)return false;
            Skill current;
            if(active.Skills.TryGetValue(editing.Name,out current) && current!=editing) {
                OpenSkill(current);
                Tx("Validation").Text="A new balance arrived. Check the current XP before syncing.";
                Vis("Validation",true);
                return false;
            }
            if(editId==editing.LastId)return true;
            editId=editing.LastId;
            if(active.Levels(editing.Name).Manual)Box("ManualRank").Text=editing.ManualLevel.ToString(US);
            Tx("Validation").Text="XP changed while editing. Check the new in-game value and try again.";
            Vis("Validation",true);Box("Balance").SelectAll();return false;
        }
        bool Number(string name,out long value) {
            string text=Box(name).Text.Trim().Replace(",","").Replace(" ","");
            return long.TryParse(text,System.Globalization.NumberStyles.None,US,out value);
        }
        void Sync(){
            Tick();
            if(page!=1 || !ValidEdit())return;
            long now,target;
            if(!Number("Threshold",out target) || target<=0 || target>10000000000L) {
                Tx("Validation").Text="Enter a positive XP target up to 10,000,000,000.";Vis("Validation",true);return;
            }
            if(!Number("Balance",out now) || now>=target) {
                Tx("Validation").Text="Enter XP from 0 to "+Num(target-1)+".";Vis("Validation",true);return;
            }
            if(!ApplyLevels())return;
            bool firstBalance=editing.NeedsBalance;
            editing.Calibrate(prefs,now,target);
            if(firstBalance) {
                editing.Pref.Pinned=true;
                active.Skills[editing.Name]=editing;
                Choose(1);
            }
            Remember();Back();
        }
        async void Load(){
            int id=++loadId;
            if(feed!=null){
                feed.Data.TokenEarned-=TokenArrived;feed.Data.RecordBroken-=BestArrived;
                feed.Data.PickedUp-=LootArrived;
                if(archive!=null)archive.Save(feed,true);
            }
            ClearFloating();
            ClearNotices();
            loading=true;feed=null;version=-1;
            if(page==1 || page==3)Back();
            building=new Reader(prefs);
            if(!testing)building.CacheRoot=Path.Combine(Path.GetDirectoryName(Settings.FileName),"History");
            var next=building;
            Refresh();
            var history=testing?null:new LootArchive(Path.Combine(Path.GetDirectoryName(Settings.FileName),"Loot"));
            await Task.Run(()=>{next.Load();if(history!=null)history.Restore(next);});
            if(closed || id!=loadId)return;
            archive=history;
            feed=next;loading=false;building=null;
            // Establish any already completed opening windows before enabling live alerts.
            if(feed.Data.Online && feed.Data.Player!=null){
                long now=SecondsAt(DateTime.Now);
                foreach(var view in feed.Data.Player.Views)view.Sessions[0].FirstFive(view,now);
            }
            feed.Data.ActivityAdded=ActivityArrived;feed.Data.ChatReceived=ChatArrived;
            feed.Data.TokenEarned+=TokenArrived;
            feed.Data.RecordBroken+=BestArrived;
            feed.Data.PickedUp+=LootArrived;
            version=feed.Data.Version;
            retry=DateTime.UtcNow.AddSeconds(5);
            Refresh();SyncActivity();
        }
        void Tick(){
            TickUndo();
            if(loading){
                if(building!=null)Tx("Empty").Text="Reading history…   "+building.Progress+"%"+(building.CachedFiles>0?"  ·  "+building.CachedFiles+" days reused":"");
                return;
            }
            if(feed==null)return;
            if(feed.NeedReload){
                if(DateTime.UtcNow>=retry)Load();
                return;
            }
            var issue=feed.Issue;
            feed.Poll(false);
            if(feed.NeedReload && feed.Issue==null){Load();return;}
            if(issue!=feed.Issue || version!=feed.Data.Version) {
                version=feed.Data.Version;
                if((editing!=null || page==3) && (active!=feed.Data.Player || feed.Issue!=null))Back();
                if(page==3)ListSkills();
                Refresh();SyncActivity();
            } else {
                DateTime now=DateTime.Now;
                if(now.Ticks/TimeSpan.TicksPerSecond!=rateTime.Ticks/TimeSpan.TicksPerSecond)RefreshRates(now);
            }
        }
        public Window Start(){
            ticker.Start();
            win.Loaded+=delegate{Load();KeepOnScreen();if(!testing)CheckOnStartup();};
            return win;
        }
    }
    public static class Program {
        [STAThread] public static void Main(string[] args) {
            Application app=null;
            Overlay ui=null;
            Action prepare=()=>{
                app=new Application();
                ui=new Overlay(Settings.Read(Settings.FileName),false);
            };
            // Validate the new UI before asking the previous process to exit.
            // Wait for its mutex and keyboard shortcut to be released before showing it.
            if(UpdateInstaller.IsRestart(args) && !UpdateInstaller.AcceptRestart(args,prepare))return;
            bool first;
            using(var mutex=new System.Threading.Mutex(true,@"Local\GorgonProdigy_1",out first)){
                if(!first){MessageBox.Show("Gorgon Prodigy is already running. Restore it from the taskbar. The footer shows the shortcut for unlocking it.","Gorgon Prodigy");return;}
                try {
                    if(ui==null)prepare();
                    app.Run(ui.Start());
                } catch(Exception ex){MessageBox.Show(ex.GetBaseException().Message,"Gorgon Prodigy",MessageBoxButton.OK,MessageBoxImage.Error);}
            }
        }
    }
}
