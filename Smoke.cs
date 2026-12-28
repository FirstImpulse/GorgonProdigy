using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Diagnostics;
using System.Threading.Tasks;
namespace GorgonProdigy {
    public sealed partial class Overlay {
        static void Pass(bool ok,string label){if(!ok)throw new Exception(label);Console.WriteLine("PASS "+label);}
        void Press(string name){Btn(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));win.UpdateLayout();}
        void PressShortcut(string id){
            var button=F<UniformGrid>("QuickBar").Children.OfType<Button>().Single(x=>(string)x.Tag==id);
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));win.UpdateLayout();
        }
        void SelectSettings(string tab){
            SettingsTab(tab);win.UpdateLayout();
            Pass(F<TabItem>(tab+"Tab").IsSelected && El("Save").IsVisible && El("Cancel").IsVisible,
                tab+" tab has shared Save and Cancel controls");
        }
        void VerifyCombat(){
            var clock=feed.Data.Clock;
            clock.Clear();
            long now=DateTime.Now.Ticks/TimeSpan.TicksPerSecond;
            clock.Use(CombatAbility.FromId("FirstAid7"),now-14,true);
            clock.Use(CombatAbility.FromId("CorruptHate11"),now-6,true);
            EnsureCombat();
            Pass(combatWin.Opacity==prefs.CombatAlpha/100.0,"combat timer uses its own saved opacity on creation");
            combatWin.Opacity=0;combatWin.Left=-12000;combatWin.Top=-12000;
            TickCombat();combatWin.UpdateLayout();
            var hwnd=new WindowInteropHelper(combatWin).Handle;
            Console.WriteLine("Combat {0} {1}x{2} focused {3} active label '{4}' rows {5} idle {6}",
                combatWin.IsVisible,combatWin.ActualWidth,combatWin.ActualHeight,combatWin.IsActive,combatCount.Text,combatRows.Count,combatIdle.IsVisible);
            Pass(combatWin.IsVisible && Math.Abs(combatWin.ActualWidth-CombatWidth)<1 && combatWin.ActualHeight>100 && combatWin.ActualHeight<155 &&
                 !combatWin.IsActive && combatCount.Text=="2 active" && combatRows.Count==2 && !combatIdle.IsVisible,
                 "independent compact combat window displays two skill timers without taking focus");
            Pass((string)combatRows[1].Body.ToolTip!=null && combatRows[1].Body.ToolTip.ToString().Contains("Corrupt Hate 11"),
                 "hover detail identifies the last ability");
            bool original=hotkey;hotkey=true;
            Press("Lock");
            Pass((GetStyle(hwnd,-20)&0x20)!=0 && !combatFrame.IsHitTestVisible,"click-through applies to both windows");
            ToggleLock();hotkey=original;
            Pass((GetStyle(hwnd,-20)&0x20)==0 && combatFrame.IsHitTestVisible,"unlock restores combat window interaction");
            DrawCombat(clock.Active(now+50),now+50,"Idle");combatWin.UpdateLayout();
            Pass(combatCount.Text=="1 active" && combatRows[0].Body.IsVisible && !combatRows[1].Body.IsVisible,
                 "expiring a skill collapses its row");
            DrawCombat(clock.Active(now+60),now+60,"Idle");combatWin.UpdateLayout();
            Pass(combatIdle.IsVisible && combatWin.ActualHeight<90,"combat window shrinks on idle");
            combatClose.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Pass(!prefs.ShowCombatClock && !combatWin.IsVisible,"close hides only the combat window");
            Press("Gear");win.Opacity=0;F<CheckBox>("ShowCombat").IsChecked=true;Press("Save");win.Opacity=0;
            TickCombat();combatWin.UpdateLayout();
            Pass(prefs.ShowCombatClock && combatWin.IsVisible && combatCount.Text=="2 active" && new WindowInteropHelper(combatWin).Handle==hwnd,
                 "Settings restores the existing window with both timers still running");
            combatWin.Hide();clock.Clear();
        }
        void VerifyFloatingTarget(){
            Press("TargetButton");win.Opacity=0;
            Pass(page==4 && !prefs.TargetEnabled && !prefs.HasNameArea && El("TargetOptions").IsVisible,"opt-in target setup from crosshair");
            Press("TargetDone");win.Opacity=0;
            Press("Gear");SelectSettings("Tracking");Press("SettingsBuffs");win.Opacity=0;
            Pass(page==5 && !prefs.BuffEnabled && El("BuffOptions").IsVisible,"buff controls start off and appear in Settings");
            Press("BuffDone");win.Opacity=0;
            Pass(page==2 && El("SettingsBuffs").IsVisible,"return from buffs to the open Tracking tab");
            Press("Cancel");win.Opacity=0;
            var blank=new EffectReader();
            var shared=new IconMatch{Id=3667,Score=.98,Names=new[]{"Moment of Resolve","Unfettered"},Box=new System.Drawing.Rectangle(4,4,40,40)};
            using(var empty=new System.Drawing.Bitmap(108,48)){
                Pass(blank.Scan(empty).Count==0,"empty patch does not produce buffs");
                var matches=new System.Collections.Generic.List<IconMatch>{shared};
                MergeIcons(matches,empty,1);MergeIcons(matches,empty,2);
                DrawEffects(new System.Collections.Generic.List<Cast>(),2,null);
                Pass(F<StackPanel>("EffectRows").Children.Count==0,"only show repeated high-confidence icon matches");
                MergeIcons(matches,empty,3);
                DrawEffects(new System.Collections.Generic.List<Cast>(),3,null);
                var iconRow=(DockPanel)F<StackPanel>("EffectRows").Children[0];
                Pass(iconRow.Children.OfType<TextBlock>().Any(t=>t.Text.StartsWith("Choose effect")),"a shared icon alone never guesses the buff name");
                var casts=new System.Collections.Generic.List<Cast>{new Cast{Icon=3667,Name="Unfettered",Start=1,End=21}};
                DrawEffects(casts,2,null);
                Pass(F<StackPanel>("EffectRows").Children.Count==1 && Tx("BuffSummary").Text=="1 icon   ·   1 cast timer","matching cast and shared icon combine into one row");
                MergeIcons(blank.Scan(empty),empty,3);Pass(icons.Count==1,"one missed buff scan does not clear the row");
                MergeIcons(blank.Scan(empty),empty,4);MergeIcons(blank.Scan(empty),empty,5);DrawEffects(casts,5,null);
                Pass(icons.Count==0 && F<StackPanel>("EffectRows").Children.Count==1 && Tx("BuffSummary").Text=="1 cast timer","losing an icon leaves the combat timer running");
                ClearIcons();
            }
            prefs.BuffEnabled=true;prefs.BuffIcons=false;
            long now=DateTime.Now.Ticks/TimeSpan.TicksPerSecond;
            active.Effects.Read("[Combat] Ally #122: Moment of Resolve 9 on Test!","Test",DateTime.Now.ToString("yy-MM-dd HH:mm:ss"));
            TickBuffs();win.UpdateLayout();
            Pass(F<StackPanel>("EffectRows").Children.Count==1 && iconReader==null,"timers work independently with screen detection off");
            var castRow=(DockPanel)F<StackPanel>("EffectRows").Children[0];
            castRow.Children.OfType<Button>().Single().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Pass(active.Effects.Active(now+1).Count==0 && F<StackPanel>("EffectRows").Children.Count==0,"dismiss an expired buff without turning tracking off");
            prefs.BuffEnabled=false;prefs.BuffIcons=true;Vis("BuffPanel",false);ClearIcons();
            var rect=new System.Drawing.Rectangle(55,40,1920,1080);
            var cfg=new Settings{GameW=1280,GameH=720,NameX=400,NameY=100,NameW=200,NameH=20};
            var region=GameHud.Region(cfg,rect);
            cfg.BuffX=200;cfg.BuffY=100;cfg.BuffW=300;cfg.BuffH=40;cfg.BuffGameW=1280;cfg.BuffGameH=720;
            Pass(GameHud.BuffArea(cfg,rect)==new System.Drawing.Rectangle(355,190,450,60),"independent scaled icon strip coordinates");
            cfg.BuffH=1300;Pass(GameHud.BuffArea(cfg,rect).IsEmpty,"oversized buff areas are rejected");
            Pass(region.X==655 && region.Y==190 && region.Width==300 && region.Height==30,"target crop follows game movement and resolution changes");
            cfg.NameH=1000;Pass(GameHud.Region(cfg,rect).IsEmpty && GameHud.Capture(IntPtr.Zero,region)==null,"reject oversized and non-game captures");
            var book=active.Hunt;book.Reset("Statehelm");
            string stamp=DateTime.Now.ToString("yy-MM-dd HH:mm:ss");
            foreach(string name in new[]{"Ratkin Mugger","Feverish Bloodscum","City Slime","Grimalkin"}){
                book.Collect("Priest",812344,true,stamp);
                book.Combat("Spell on "+name+" #305! Dmg: 999 health. (FATALITY!)",stamp);
                using(var bitmap=new System.Drawing.Bitmap(340,38))
                using(var graphics=System.Drawing.Graphics.FromImage(bitmap))
                using(var font=new System.Drawing.Font("Georgia",14,System.Drawing.FontStyle.Bold)){
                    graphics.Clear(System.Drawing.Color.FromArgb(28,24,17));
                    graphics.DrawString(name,font,name=="City Slime"?System.Drawing.Brushes.Red:System.Drawing.Brushes.Wheat,11,6);
                    var lines=System.Threading.Tasks.Task.Run(()=>vision.Read(bitmap,false)).GetAwaiter().GetResult();
                    Recognized(book,lines);Recognized(book,lines);
                    string selection=sight.At(elapsed.ElapsedMilliseconds);
                    Pass(selection==name && book.Estimate(selection).Gains.Single().XP==812344,"local OCR, name match and XP prediction for "+name);
                }
            }
            Recognized(book,new string[0]);Recognized(book,new string[0]);
            Pass(sight.At(elapsed.ElapsedMilliseconds)=="Grimalkin" && sight.At(elapsed.ElapsedMilliseconds+3000)==null,"brief gaps hold the last good read then expire");
            EnsureCard();DrawCard(book.Estimate("City Slime"),"SELECTED TARGET",book.LastKill);
            Pass(floatWin.Opacity==prefs.TargetAlpha/100.0,"target window uses its own saved opacity on creation");
            Pass(killLabels.Count==2,"live kills-left labels for current and awarded skills");
            floatWin.Left=-12000;floatWin.Top=-12000;floatWin.Opacity=0;
            floatWin.Show();floatWin.UpdateLayout();
            var windowHandle=new WindowInteropHelper(floatWin).Handle;
            int flags=GetStyle(windowHandle,-20);
            Pass(floatWin.ActualWidth>=290 && floatWin.ActualHeight>180 && !floatWin.IsActive && (flags&0x08000020)==0x08000020,
                "floating target window has a size, stays unfocused and passes mouse clicks");
            var point=CardPosition(rect,region,CardWidth,320);
            var frame=new System.Drawing.Rectangle(point.X,point.Y,CardWidth,320);
            Pass(!region.IntersectsWith(frame) && rect.Contains(frame),"display is outside the name reader and inside the game");
            prefs.BuffEnabled=true;prefs.BuffGameW=rect.Width;prefs.BuffGameH=rect.Height;
            prefs.BuffX=point.X-rect.X;prefs.BuffY=point.Y-rect.Y;prefs.BuffW=400;prefs.BuffH=60;
            var shifted=CardPosition(rect,region,CardWidth,320);
            frame=new System.Drawing.Rectangle(shifted.X,shifted.Y,CardWidth,320);
            Pass(!region.IntersectsWith(frame) && !GameHud.BuffArea(prefs,rect).IntersectsWith(frame) && rect.Contains(frame),"display avoids the marked buff area");
            prefs.BuffEnabled=false;
            floatWin.Hide();ResetSight();
        }
        void SimulateKey(int command){
            bool handled=false;
            Hook(handle,0x312,new IntPtr(keyId+command),IntPtr.Zero,ref handled);
            if(!handled)throw new Exception("Shortcut was not handled");
            win.Opacity=0;win.UpdateLayout();
        }
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        void VerifyInactive(){
            var foreground=GetForegroundWindow();
            Pass(foreground!=handle && !win.IsActive,"floating tracker starts outside the foreground");
            SimulateKey(2);SimulateKey(2);
            Pass(foreground==GetForegroundWindow() && win.WindowState==WindowState.Normal && !win.IsActive,
                "restore main window without taking focus");
            SimulateKey(1);SimulateKey(1);
            Pass(foreground==GetForegroundWindow() && !allHidden && win.WindowState==WindowState.Normal && !win.IsActive,
                "restore all windows without taking focus");
        }
        void VerifyInterface(){
            Pass(gorgon && El("BronzeTrim").IsVisible && Tx("TitleText").FontFamily==serif &&
                combatFrame.CornerRadius.TopLeft==2 && floatFrame.CornerRadius.TopLeft==2,
                "Gorgon appearance covers all three windows");
            Press("Gear");win.Opacity=0;Press("ThemeClassic");
            Pass(!gorgon && prefs.GorgonTheme && !El("BronzeTrim").IsVisible && combatFrame.CornerRadius.TopLeft==10 &&
                floatFrame.CornerRadius.TopLeft==10,"Classic preview styles both floating windows without committing");
            Press("Cancel");win.Opacity=0;
            Pass(gorgon && El("BronzeTrim").IsVisible,"cancel rolls back the preview");
            Press("Gear");win.Opacity=0;Press("ThemeClassic");Press("HotkeyOpen");
            Pass(El("HotkeyPanel").IsVisible && !El("SettingsTabs").IsVisible && keyButtons.Length==18 &&
                keyButtons[1].Content.ToString()=="Ctrl + Alt + G","window shortcuts appear on a separate settings page");
            keyButtons[2].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            AssignKey(bindings[1]);
            Pass(capturing==2 && Tx("KeyHelp").Text.Contains("Already assigned"),"duplicate shortcut cannot replace a binding");
            AssignKey((int)'V');
            Pass(capturing==2 && !AllowedKey(0x7B) && !AllowedKey(0x800+'L'),"block bare typing keys, F12 and Windows shortcuts");
            AssignKey(0x700+'V');
            Pass(capturing==-1 && pendingKeys[2]!=bindings[2] && KeyLabel(pendingKeys[2])=="Ctrl + Alt + Shift + V",
                "custom shortcuts remain pending before save");
            Press("Back");
            Pass(El("ThemeGorgon").IsVisible && pendingKeys[2]==0x700+'V',"return to Display without losing a pending shortcut");
            Press("HotkeyOpen");
            keyButtons[2].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));AssignKey(0);
            Press("Save");win.Opacity=0;
            Pass(!gorgon && !prefs.GorgonTheme && bindings[2]==0 && !registered[2],"save Classic and disable one global shortcut");
            string settings=Path.Combine(prefs.Folder,"interface-test.xml");
            Pass(prefs.Save(settings) && !Settings.Read(settings).GorgonTheme && BindingsFor(Settings.Read(settings)).SequenceEqual(bindings),
                "appearance and key assignments survive a restart");
            Press("Gear");win.Opacity=0;Press("ThemeGorgon");Press("HotkeyOpen");Press("HotkeyReset");
            Press("Save");win.Opacity=0;
            if(page==2 && editingKeys){
                // A running tracker may already own one or more defaults on this PC.
                Pass(Tx("KeyHelp").Text.Contains("unavailable") && bindings[2]==0,"unavailable shortcut leaves previous bindings intact");
                Press("Cancel");win.Opacity=0;Press("Gear");win.Opacity=0;Press("ThemeGorgon");Press("Save");win.Opacity=0;
            }
            Pass(gorgon && page==0 && BindingsFor(new Settings{Hotkeys=new[]{1,1}}).SequenceEqual(defaults),
                "restore the new theme and handle invalid saved shortcuts");
            var otherWindow=new WindowInteropHelper(combatWin).Handle;
            bool reserved=RegisterHotKey(otherWindow,keyId+20,0x4007,'Q');
            try{
                var prior=(int[])bindings.Clone();
                Press("Gear");win.Opacity=0;Press("HotkeyOpen");
                keyButtons[4].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));AssignKey(0x700+'Q');
                Press("Save");win.Opacity=0;
                Pass(page==2 && editingKeys && Tx("KeyHelp").Text.Contains("unavailable") && prior.SequenceEqual(bindings),
                    "Windows rejects a shortcut reserved by another window and keeps the prior assignments");
                Press("Cancel");win.Opacity=0;
            }finally{if(reserved)UnregisterHotKey(otherWindow,keyId+20);}
            bool compact=prefs.Compact;
            SimulateKey(6);Pass(prefs.Compact!=compact,"compact shortcut switches row density");SimulateKey(6);
            SimulateKey(5);Pass(page==6 && El("SessionPanel").IsVisible,"session shortcut opens the breakdown");
            SimulateKey(5);Pass(page==0,"session shortcut returns to the tracker");
            bool targetOn=prefs.TargetEnabled;
            SimulateKey(4);Pass(prefs.TargetEnabled!=targetOn,"toggle target tracking with a shortcut");SimulateKey(4);
            combatWin.Opacity=0;TickCombat();
            SimulateKey(3);Pass(!prefs.ShowCombatClock && !combatWin.IsVisible,"toggle combat window off");
            SimulateKey(3);Pass(prefs.ShowCombatClock && combatWin.IsVisible,"toggle combat window back on");
            SimulateKey(2);
            Pass(win.WindowState==WindowState.Minimized && !allHidden && trackerOnlyHidden && combatWin.IsVisible,
                "main shortcut leaves the floating timer visible");
            SimulateKey(2);
            Pass(win.WindowState==WindowState.Normal && !trackerOnlyHidden,"restore main window from minimized state");
            SimulateKey(1);TickCombat();
            Pass(allHidden && win.WindowState==WindowState.Minimized && !combatWin.IsVisible && !floatWin.IsVisible &&
                prefs.ShowCombatClock && ticker.IsEnabled,"all-windows shortcut preserves tracking and display preferences");
            SimulateKey(1);TickCombat();
            Pass(!allHidden && win.WindowState==WindowState.Normal && combatWin.IsVisible,
                "show the previously enabled windows");
            SimulateKey(1);
            win.WindowState=WindowState.Normal;win.UpdateLayout();
            Pass(!allHidden && !trackerOnlyHidden,"taskbar restore clears the hidden state");
            combatWin.Hide();combatWin.Opacity=CombatOpacity;
            Press("Exit");SimulateKey(1);SimulateKey(5);
            Pass(confirmingExit && page==0 && !allHidden,"shortcut cannot bypass exit confirmation");Press("CancelExit");
            win.Opacity=0;
        }
        void VerifyOpacity(){
            Press("Gear");win.Opacity=0;
            var target=F<Slider>("TargetAlpha");
            var combat=F<Slider>("CombatAlpha");
            var main=F<Slider>("Alpha");
            Pass(target.Value==64 && combat.Value==78 && main.Value==97 &&
                Tx("TargetAlphaVal").Text=="64%" && Tx("CombatAlphaVal").Text=="78%","settings show independent window percentages");
            target.Value=25;
            Pass(floatWin.Opacity==.25 && combatWin.Opacity==.78 && win.Opacity==0 &&
                prefs.TargetAlpha==64 && !prefs.TargetEnabled && !floatWin.IsVisible,"target preview is independent and leaves a disabled display off");
            combat.Value=52;
            Pass(floatWin.Opacity==.25 && combatWin.Opacity==.52 && win.Opacity==0 && prefs.CombatAlpha==78,
                "combat timer preview leaves the other windows alone");
            Press("Exit");
            Pass(confirmingExit && !closed && win.IsVisible && El("ExitPrompt").IsVisible &&
                !El("TrackerBody").IsEnabled && Btn("CancelExit").IsEnabled && Btn("ConfirmExit").IsEnabled,
                "main X prompts before closing and blocks the controls underneath");
            var escape=new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice,
                PresentationSource.FromVisual(win),0,System.Windows.Input.Key.Escape){
                RoutedEvent=System.Windows.Input.Keyboard.PreviewKeyDownEvent};
            Btn("CancelExit").RaiseEvent(escape);
            Pass(escape.Handled && !confirmingExit && !El("ExitPrompt").IsVisible && El("TrackerBody").IsEnabled &&
                page==2 && win.Opacity==0 && target.Value==25 && combat.Value==52 && prefs.TargetAlpha==64,
                "Escape returns to the same settings with edits and opacity intact");
            Press("Cancel");win.Opacity=0;
            Pass(floatWin.Opacity==.64 && combatWin.Opacity==.78,"Cancel restores both floating windows");
            Press("Gear");win.Opacity=0;
            target.Value=10;combat.Value=100;
            Press("Save");win.Opacity=0;
            Pass(prefs.TargetAlpha==10 && prefs.CombatAlpha==100 && prefs.Alpha==97 && floatWin.Opacity==.1 && combatWin.Opacity==1,
                "Save applies both endpoints without changing the main tracker");
            TickCombat();floatWin.Show();
            Pass(combatWin.IsVisible && floatWin.IsVisible && combatWin.Opacity==1 && floatWin.Opacity==.1,
                "reopened windows keep independent opacity values");
            floatWin.Hide();combatWin.Hide();
            Press("Gear");win.Opacity=0;
            Pass(target.Value==10 && combat.Value==100 && Tx("TargetAlphaVal").Text=="10%" &&
                Tx("CombatAlphaVal").Text=="100%","saved values appear when settings reopen");
            target.Value=80;combat.Value=35;
            SelectSettings("Tracking");
            Pass(floatWin.Opacity==.8 && combatWin.Opacity==.35 && !target.IsVisible && El("Rows").IsVisible,
                "tab switches retain pending opacity edits");
            Press("SettingsTarget");win.Opacity=0;
            Pass(floatWin.Opacity==.1 && combatWin.Opacity==1 && page==4,"target setup temporarily uses saved opacity");
            Press("TargetDone");win.Opacity=0;
            Pass(page==2 && El("SettingsTarget").IsVisible && floatWin.Opacity==.8 && combatWin.Opacity==.35,
                "return from target setup preserves pending edits");
            SelectSettings("Logs");
            Pass(El("PathBox").IsVisible && !El("AutoShow").IsVisible,"Logs isolates the folder and sheet");
            Box("PathBox").Text=Path.Combine(prefs.Folder,"missing-folder");
            SelectSettings("Display");Press("Save");
            Pass(El("FolderError").IsVisible && El("PathBox").IsVisible && prefs.TargetAlpha==10,
                "invalid folder returns to Logs without committing any edits");
            Press("Cancel");win.Opacity=0;
            Pass(floatWin.Opacity==.1 && combatWin.Opacity==1,"cancel across tabs restores opacity");
        }
        void VerifySessionHistory(){
            PressShortcut("session");win.Opacity=0;
            var data=feed.Data;
            long id=9000;
            Action<string,int> parse=(body,second)=>data.Parse(body,++id,"26-12-25 15:02:"+second.ToString("00"));
            parse("*** Logged In As Scout. Server Sample.",0);
            Refresh();win.UpdateLayout();
            Pass(El("SessionEmpty").IsVisible && Tx("SessionTotal").Text=="0" && historyIndex==0 && sessionLines.Count==0 &&
                !Btn("OlderSession").IsEnabled,"switching characters clears the graph and history");
            for(int i=1;i<=6;i++)parse("[Status] You earned "+(16-i)+" Prodigy XP in Skill "+i+".",1);
            Refresh();win.UpdateLayout();
            var scroll=F<ScrollViewer>("SessionScroll");
            Pass(scroll.MaxHeight<378 || scroll.ScrollableHeight==0,"six skill rows fit without a rounding scrollbar");
            for(int i=7;i<=15;i++)parse("[Status] You earned "+(16-i)+" Prodigy XP in Skill "+i+".",1);
            Refresh();win.UpdateLayout();
            var last=sessionLines.Last();
            Pass(sessionLines.Count==15 && scroll.ScrollableHeight>0 && Tx("SessionTotal").Text=="120",
                "large session keeps the chart and scrolls the skill list");
            last.Slice.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0,
                System.Windows.Input.MouseButton.Left){RoutedEvent=UIElement.MouseLeftButtonDownEvent});
            win.UpdateLayout();
            Pass(scroll.VerticalOffset>0,"clicking a slice brings its offscreen row into view");
            parse("[Status] You earned 400 Prodigy XP in Skill 15.",10);
            Refresh();win.UpdateLayout();
            Pass(sessionLines.First()==last && last.Gain.XP==401 && F<Canvas>("SessionChart").Children.Count==15 &&
                Tx("SessionTotal").Text=="520","new awards reorder the existing visuals and update the total");
            parse("*** Logged Out",30);Refresh();win.UpdateLayout();
            UpdateSessionTime(DateTime.Now.AddHours(2));
            Pass(Tx("SessionElapsed").Text=="00:00:30" && Tx("SessionRate").Text=="62.4K XP/h" &&
                Tx("SessionState").Text=="Ended","completed session rates and duration freeze at logout");
            parse("*** Logged In As Scout. Server Sample.",31);Refresh();win.UpdateLayout();
            Pass(El("SessionEmpty").IsVisible && Btn("OlderSession").IsEnabled,"new login starts fresh with history available");
            Press("OlderSession");
            parse("[Status] You earned 200 Prodigy XP in Archery.",40);Refresh();win.UpdateLayout();
            Pass(Tx("SessionTotal").Text=="520" && historyIndex==1,"reviewing an earlier session stays stable during live gains");
            Press("LatestSession");
            Pass(Tx("SessionTotal").Text=="200" && sessionLines.Count==1 && Tx("SessionState").Text=="Live",
                "Latest includes rewards earned while reviewing history");
            Pass(El("NewSession").IsVisible,"live session offers a new session button");
            int login=data.Session;
            Press("NewSession");
            Pass(Tx("SessionTotal").Text=="0" && Tx("SessionTokens").Text=="0 tokens" && sessionLines.Count==0 &&
                El("SessionEmpty").IsVisible && displayedLogin.Manual && data.Online && data.Session==login,
                "New session clears chart and counters without logging out");
            Press("NewSession");
            Pass(active.Sessions.Count==3,"a repeated click resets the empty timer without filling history");
            Press("OlderSession");
            Pass(!El("NewSession").IsVisible && Tx("SessionTotal").Text=="200" && Tx("SessionState").Text=="Ended",
                "previous session is retained and cannot be reset");
            Press("LatestSession");
            parse("[Status] You earned 23 Prodigy XP in Archery and gained a Prodigy Token.",45);
            Refresh();win.UpdateLayout();
            Pass(Tx("SessionTotal").Text=="23" && Tx("SessionTokens").Text=="1 token" &&
                sessionLines.Single().Gain.XP==23 && active.Skills["Archery"].LoginXP==223,
                "only new gains appear in the new chart and the login balance stays intact");
            Press("Exit");Press("CancelExit");
            Pass(!closed && !confirmingExit && win.IsVisible && page==6 && Tx("SessionTotal").Text=="23" && ticker.IsEnabled,
                "canceling exit keeps the session panel open and tracking active");
        }
        void VerifyRunPanels(){
            var data=feed.Data;
            var now=DateTime.Now;
            long id=10000;
            Action<string,int> log=(body,seconds)=>data.Parse(body,++id,now.AddSeconds(seconds).ToString("yy-MM-dd HH:mm:ss",US));
            const string login="*** Logged In As Explorer. Server Sample.";
            log(login,-1000);log("[Status] You earned 50 Prodigy XP in First Aid.",-950);
            log("*** Logged Out",-900);Refresh();
            Press("RunCompare");
            Pass(El("CompareEmpty").IsVisible && !El("Comparison").IsVisible,"first run explains how to compare");
            log(login,-500);log("[Status] You earned 400 Prodigy XP in Sword.",-460);
            log("*** Logged Out",-300);
            log(login,-100);Refresh();Press("RunSkills");Press("RenameRun");
            Box("NameBox").Text="Forest loop";
            log("*** Entering Area: Forest",-90);
            const string hit="[Combat] Explorer: Strike on Elk #12! Dmg: 50 health";
            log(hit,-60);
            log("[Status] You earned 300 Prodigy XP in Sword.",-50);
            log(hit+". (FATALITY!)",-50);
            Refresh();
            Pass(El("RunEditor").IsVisible && Box("NameBox").Text=="Forest loop","live XP leaves a draft name intact");
            Press("SaveName");Press("RenameRun");Box("NameBox").Text="Unsaved";Press("CancelName");
            Pass(Tx("RunName").Text=="Forest loop" && !renaming && displayedLogin.Name=="Forest loop",
                "save and cancel a session name");
            Press("RunCompare");UpdateSessionTime(now);
            Pass(El("Comparison").IsVisible && baseline==active.Sessions[1] && Tx("OverallChange").Text=="+50%" &&
                compareRows.Count==1 && Field(compareRows[0],"Change").Text=="+50%" && Tx("FirstName").Text=="Forest loop",
                "compare hourly rates rather than unequal session totals");
            Press("OlderBase");UpdateSessionTime(now);
            Pass(compareRows.Count==2 && Field(compareRows[0],"Change").Text=="New" &&
                Field(compareRows[1],"Change").Text=="-100%" && !Btn("OlderBase").IsEnabled,
                "select another comparison and include skills from both runs");
            Press("NewerBase");Press("RunEnemies");
            Pass(enemyRows.Count==1 && Tx("MatchShare").Text=="100% of run" && Field(enemyRows[0],"Minute").Text=="1,800 XP/min" &&
                Field(enemyRows[0],"Average").Text=="300 XP/kill","display a timed enemy in the active run");
            log("[Status] You earned 700 Prodigy XP in Sword.",-30);
            log(hit.Replace("Elk","Wolf")+". (FATALITY!)",-30);Refresh();
            Pass(enemyRows.Count==2 && Field(enemyRows[0],"Enemy").Text=="Wolf" &&
                Field(enemyRows[0],"Minute").Text=="— XP/min","new one-hit kill leads XP per kill with no invented time");
            Press("ByPerMinute");
            Pass(Field(enemyRows[0],"Enemy").Text=="Elk" && Field(enemyRows[1],"Rank").Text=="—",
                "rank timed enemies first by XP per minute");
            Press("OlderSession");
            Pass(!El("EnemyOrder").IsVisible && enemyRows.Count==0,"changing runs clears stale enemy ranks");
            Press("LatestSession");Press("RunHistory");
            var chart=F<System.Windows.Controls.Primitives.UniformGrid>("DailyBars");
            Pass(chart.Children.Count==7 && !El("SessionHeader").IsVisible && !El("GoalTrack").IsVisible,
                "daily graph opens on seven days with no goal by default");
            Press("Days28");Press("GraphTokens");
            ((Button)chart.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Pass(graphTokens && chart.Children.Count==28 && chosenDay==DateTime.Today.AddDays(-27) &&
                Tx("DayXP").Text=="0 XP","select a day on the four-week token chart");
            Press("Days7");Press("GraphXP");Press("EditGoal");
            Pass(page==2 && El("GoalBox").IsVisible,"edit a goal in session settings");
            Box("GoalBox").Text="-1";Press("Save");
            Pass(page==2 && prefs.DailyGoal==0 && El("GoalHelp").IsVisible,"invalid goal stays in settings");
            Box("GoalBox").Text="1";F<CheckBox>("IdleCheck").IsChecked=true;
            F<CheckBox>("BannerCheck").IsChecked=true;
            Press("Save");win.Opacity=0;
            Pass(page==6 && El("HistoryView").IsVisible && Tx("GoalCount").Text=="0 / 1" && prefs.PauseIdle,
                "saving a goal returns to daily progress");
            log("[Status] You earned 1 Prodigy XP in Bard and gained a Prodigy Token.",-50);
            Refresh();TickNotices(now);
            Pass(!El("TokenToast").IsVisible,"late awards do not show stale alerts");
            int previous=active.Days.Ending(now,1)[0].Tokens;
            log("[Status] You earned 9 Prodigy XP in Priest and gained a Prodigy Token.",0);
            Refresh();TickNotices(now);win.UpdateLayout();
            Pass(Tx("GoalCount").Text==(previous+1)+" / 1" && Tx("GoalHint").Text.StartsWith("Goal reached") &&
                Tx("DayTokens").Text==TokenCount(previous+1),"daily goal and selected day refresh on live awards");
            Pass(El("TokenToast").IsVisible && Tx("TokenText").Text.Contains("Priest") && !Tx("TokenText").Text.Contains("Bard"),
                "opt-in token banner shows the new skill only");
            TickNotices(now.AddSeconds(7));Refresh();
            Pass(!El("TokenToast").IsVisible && tokenSkills.Count==0,"token banner expires without replay");
            Press("RunSkills");UpdateSessionTime(now.AddSeconds(350));
            Pass(Tx("SessionState").Text=="Paused" && Tx("SessionElapsed").Text=="00:06:40",
                "five minutes without an award or hit pauses the session display");
            Press("RunCompare");UpdateSessionTime(now.AddSeconds(360));
            Pass(Tx("FirstTotals").Text.EndsWith("00:06:40") && Tx("FirstTotals").Text.Contains("2 tokens"),
                "use the same active clock and token totals in comparison");
            Press("RunHistory");Press("EditGoal");Box("GoalBox").Text="2";Press("Cancel");win.Opacity=0;
            Pass(prefs.DailyGoal==1 && El("HistoryView").IsVisible,"cancel goal edits and return to history");
            Press("RunSkills");
        }
        void VerifyBasic(){
            Press("Back");win.Opacity=0;
            string stamp=DateTime.Now.ToString("yy-MM-dd HH:mm:ss",US);
            feed.Data.Parse("*** Logged In As Ranger. Server Sample.",20000,stamp);Refresh();win.UpdateLayout();
            Pass(active.Report==null && El("AddSkill").IsVisible && active.Skills.Count==0,"offer Add skill before the first gain without a report");
            Press("AddSkill");win.Opacity=0;
            var choices=F<UniformGrid>("SkillChoices");
            Pass(page==3 && !El("SheetHeading").IsVisible && choices.Children.Count==36,"offer the full searchable catalog without a sheet");
            Box("FindSkill").Text="unlisted";
            Pass(El("NoSkill").IsVisible && choices.Children.Count==0,"explain an empty skill search");
            Box("FindSkill").Text="arCHe";
            Pass(choices.Children.Count==1,"filter skills by part of a name");
            ((Button)choices.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));win.Opacity=0;win.UpdateLayout();
            Pass(page==1 && editing.Name=="Archery" && El("ManualRegular").IsVisible && El("ManualRank").IsVisible &&
                !El("SaveRank").IsVisible && Box("Balance").Text=="","enter optional levels and a starting balance together");
            Box("ManualRegular").Text="107";Box("ManualRank").Text="-1";Box("Balance").Text="42,123";
            Press("Sync");
            Pass(page==1 && active.Skills.Count==0 && !prefs.Skills.Any(s=>s.Player==active.Key),"invalid level cannot partially save the new skill");
            Box("ManualRank").Text="0";Press("Sync");win.Opacity=0;
            Pass(mode==1 && active.Levels("Archery").Text=="107 [0]" && bars.Single().Skill.Current==42123 &&
                active.Sessions[0].XP==0,"basic sync saves levels and pin with zero earned XP");
            Press("All");Press("AddSkill");win.Opacity=0;Box("FindSkill").Text="archery";
            Pass(choices.Children.Count==0,"exclude manually added skills from the picker");
            Press("Back");Press("Gear");win.Opacity=0;SelectSettings("Logs");
            Pass(Tx("LogStatus").Text.Contains("No Prodigy") && Tx("SheetStatus").Text.Contains("optional"),
                "basic setup explains missing reports and XP messages");
            feed.Data.Parse("[Status] You earned 4,200 Prodigy XP in Archery.",20001,stamp);
            Refresh();TickCombat();combatWin.UpdateLayout();
            Pass(Tx("LogStatus").Text.Contains("1 Prodigy XP message") && active.Skills["Archery"].Current==46323 &&
                combatCount.Text=="1 recent" && combatRows[0].Body.ToolTip.ToString().Contains("No logged ability"),
                "basic live gain updates diagnostics, the balance and the XP-only combat row");
            Press("Cancel");win.Opacity=0;
            OpenSkill(active.Skills["Archery"]);win.Opacity=0;
            Box("ManualRegular").Clear();Box("ManualRank").Text="3";Press("SaveRank");win.Opacity=0;
            Pass(active.Levels("Archery").Text=="— [3]" && active.Skills["Archery"].Current==46323,
                "clearing one manual level leaves the XP sync and the other level intact");
        }
        void PressCategory(SkillCategory category){
            var button=categoryButtons[category];
            if(!button.IsVisible)throw new Exception("Category unavailable: "+category);
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));win.UpdateLayout();
        }
        void VerifyListTools(){
            // The popup owns a separate native window. Keep the test invisible and leave the user's mouse alone.
            skillMenu.StaysOpen=true;El("MenuCard").Opacity=0;
            var sort=F<StackPanel>("ListOrder").Children;
            var order=(Button)sort[(int)SkillOrder.Gained];
            var items=F<StackPanel>("SkillGains");
            double height=El("Frame").ActualHeight;
            var initial=items.TranslatePoint(new Point(),El("Frame"));
            Press("SortList");
            Pass(skillMenu.IsOpen && skillMenu.PlacementTarget==Btn("SortList"),"the regular sort menu opens on its own button");
            Pass(order.IsVisible && !sort[(int)SkillOrder.Eta].IsVisible && !El("FilterSearch").IsVisible,
                "regular sorting shows skill choices without token or filter options");
            Pass(El("Frame").ActualHeight==height,"regular sorting reserves no extra skill space");
            order.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));win.UpdateLayout();
            Pass(!skillMenu.IsOpen && items.Children[0]==levelRows["Mycology"].Tile && (string)order.Tag=="↓",
                "selecting a sort reorders regular skills and closes the dropdown");
            Press("SortList");order.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));win.UpdateLayout();
            Pass(items.Children[0]==levelRows["Gardening"].Tile && (string)order.Tag=="↑","repeat the sort to reverse it");
            Press("FilterList");Press("LoginOnly");
            Pass(skillMenu.IsOpen && El("FilterSearch").IsVisible && El("SpecialOnly").IsVisible && !order.IsVisible &&
                !El("RunPinned").IsVisible && (string)Btn("LoginOnly").Tag=="✓" && El("Frame").ActualHeight==height &&
                items.TranslatePoint(new Point(),El("Frame"))==initial,"filter switches stay open without moving the first skill or resizing the window");
            Press("ChooseCategories");
            Pass(El("CategoryPanel").IsVisible && !El("FilterOptions").IsVisible && !categoryButtons[SkillCategory.Weapons].IsVisible &&
                El("Frame").ActualHeight==height,"category choices replace filters inside the same popup without expanding the dashboard");
            PressCategory(SkillCategory.Gathering);
            Pass(ListView.Categories==SkillCategory.Gathering && Tx("CategoryResult").Text=="2 of 2 skills" && ListView.LoginOnly,
                "the category filter keeps existing switches and updates the result count");
            Press("BackToFilters");
            Pass(El("FilterSearch").IsVisible && Tx("CategorySummary").Text=="Gathering","the filter menu shows the current category");
            Box("FilterSearch").Text="myCO";
            var escape=new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(El("MenuCard")),0,Key.Escape){
                RoutedEvent=Keyboard.PreviewKeyDownEvent};
            Btn("LoginOnly").RaiseEvent(escape);win.UpdateLayout();
            Pass(escape.Handled,"Escape reaches the dropdown from an option");
            Pass(!skillMenu.IsOpen,"Escape closes the dropdown without changing tabs");
            Pass(items.Children.Count==1 && items.Children[0]==levelRows["Mycology"].Tile &&
                Btn("FilterList").ToolTip.ToString().Contains("1 of 2"),"closing the filter preserves the search, selection and visible count");
            Press("ProdigyTab");
            Pass(!ListChanged && bars.Count==1,"Skill XP filters stay off the Prodigy tab");
            double width=prefs.Width;bool auto=prefs.AutoShow;
            prefs.Width=326;prefs.AutoShow=true;Refresh();win.UpdateLayout();
            Pass(El("SortIcon").IsVisible && El("FilterIcon").IsVisible && !El("SortLabel").IsVisible &&
                El("FilterList").TranslatePoint(new Point(El("FilterList").ActualWidth,0),El("Frame")).X<=El("Frame").ActualWidth &&
                El("T2").TranslatePoint(new Point(El("T2").ActualWidth,0),El("Frame")).X<El("SortList").TranslatePoint(new Point(),El("Frame")).X,
                "both dropdowns and the threshold tabs fit the minimum tracker width");
            Press("SortList");
            Pass(sort[(int)SkillOrder.Eta].IsVisible && sort[(int)SkillOrder.Rank].IsVisible,"Prodigy XP includes token orders");
            Press("FilterList");
            Pass(skillMenu.IsOpen && El("FilterSearch").IsVisible && Box("FilterSearch").Text=="" && !order.IsVisible,
                "the filter replaces the sort dropdown and shows the selected tab's query");
            Press("SpecialOnly");
            Pass(El("Empty").IsVisible && El("EmptyAction").IsVisible && (string)Btn("EmptyAction").Content=="Clear filters" && bars.Count==0,"an empty filter offers a direct reset");
            CloseSkillMenu();Press("EmptyAction");Pass(!ListView.Filtered,"one click clears the empty filter");prefs.Width=width;prefs.AutoShow=auto;
            Press("RegularTab");Press("FilterList");
            Pass(Box("FilterSearch").Text=="myCO" && items.Children.Count==1 && ListView.Ascending && ListView.Categories==SkillCategory.Gathering,
                "categories, search and sort survive switching tabs");
            Press("ClearFilters");
            Pass(!ListView.Filtered && ListView.Order==SkillOrder.Gained && ListView.Ascending && items.Children.Count==2,
                "clearing filters preserves the chosen order");
            Press("LoginOnly");Press("SortList");
            ((Button)sort[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));win.UpdateLayout();
            Pass(ListView.Order==SkillOrder.Default && ListView.LoginOnly && !skillMenu.IsOpen,"default order leaves filters alone");
            Press("FilterList");Press("ClearFilters");CloseSkillMenu();Press("All");
            Pass(!ListChanged && items.Children.Count==2 && El("Frame").ActualHeight==height,"restoring both defaults leaves the full skill area available");
        }
        void VerifyRunFilter(){
            var height=El("Frame").ActualHeight;
            Press("SortRun");
            Pass(skillMenu.IsOpen && El("OrderXP").IsVisible && !El("ListOrder").IsVisible && El("Frame").ActualHeight==height,
                "the session sort menu uses the existing toolbar without resizing");
            Press("OrderXP");
            if(!reverseSession){Press("SortRun");Press("OrderXP");}
            Pass(!skillMenu.IsOpen && sessionLines.First().Gain.Name=="Gardening" && shownXP==4770,"reverse XP order in the session panel");
            Press("SortRun");Press("OrderXP");Press("FilterRun");
            Pass(skillMenu.IsOpen && El("RunPinned").IsVisible && !El("LoginOnly").IsVisible &&
                El("Frame").ActualHeight==height,"opening the session filter leaves the chart and rows in place");
            Press("ChooseCategories");PressCategory(SkillCategory.Combat);PressCategory(SkillCategory.Weapons);
            Pass(shownXP==4200 && sessionLines.Count==1 && Tx("CategoryResult").Text=="1 of 3 skills" &&
                categoryButtons[SkillCategory.Gathering].IsVisible && Tx("CategorySummary").Text=="2 selected",
                "overlapping combat and weapon tags count Archery once and leave other choices visible");
            PressCategory(SkillCategory.Gathering);
            Pass(shownXP==4770 && sessionLines.Count==3 && displayedLogin.XP==4770,"combining categories restores the other gains exactly once");
            PressCategory(SkillCategory.Combat);PressCategory(SkillCategory.Weapons);Press("CategoriesDone");
            Pass(!skillMenu.IsOpen && shownXP==570 && sessionLines.Count==2 &&
                F<Canvas>("SessionChart").Children.OfType<System.Windows.Shapes.Path>().Count(s=>s.IsVisible)==2 &&
                RenderCard(displayedLogin,DateTime.Now).PixelHeight==572,"session category totals, slices and exported rows agree");
            Press("FilterRun");Press("RunPinned");
            Pass(shownXP==0 && !Btn("OpenShare").IsEnabled,"a category with no matching pins disables sharing");
            Press("ChooseCategories");PressCategory(SkillCategory.All);Press("BackToFilters");
            Pass(runPinned && runCategories==SkillCategory.All && shownXP==4200,"all categories removes just the category selection");
            Pass(shownXP==4200 && displayedLogin.XP==4770 && sessionLines.Count==1 && sessionLines[0].Gain.Name=="Archery" &&
                F<Canvas>("SessionChart").Children.OfType<System.Windows.Shapes.Path>().Count(s=>s.IsVisible)==1 &&
                Tx("RunMatches").Text.Contains("1 of 3"),"session filters change the chart, row count and subtotal without changing history");
            Press("OpenShare");
            var image=(System.Windows.Media.Imaging.BitmapSource)F<Image>("SharePreview").Source;
            Pass(!skillMenu.IsOpen && page==8 && image.PixelHeight==514 && Tx("ShareStatus").Text.Contains("matching skills only"),
                "share closes the dropdown and renders the filtered row");
            Press("Back");Press("FilterRun");Press("RunTokens");
            Pass(sessionLines.Count==0 && !Btn("OpenShare").IsEnabled && shownXP==0 && !El("SessionScroll").IsVisible,
                "an empty match hides the list and prevents sharing stale rows");
            Press("ClearFilters");Box("FilterSearch").Text="ENin";win.UpdateLayout();
            Pass(shownXP==120 && Tx("SessionTotal").Text=="120" && sessionLines.Single().Gain.Name=="Gardening",
                "session search recalculates the visible total");
            Press("ClearFilters");Press("FilterRun");
            Pass(!skillMenu.IsOpen && shownXP==4770 && sessionLines.Count==3 && !RunFiltered && Btn("OpenShare").IsEnabled,
                "clear recovers every session slice and skill");
        }
        void VerifyScrollControls(ScrollViewer viewer){
            var bar=(ScrollBar)viewer.Template.FindName("PART_VerticalScrollBar",viewer);
            var track=(Track)bar.Template.FindName("PART_Track",bar);
            var knob=(Border)track.Thumb.Template.FindName("Knob",track.Thumb);
            var old=gorgon;var first=knob.Background;
            ApplyAppearance(!old);win.UpdateLayout();
            Pass(bar.IsVisible && track.IsDirectionReversed && knob.Background==Surface("ScrollInk") && knob.Background!=first &&
                bar.Margin.Right>=4 && track.Thumb.ActualWidth>10,"scroll thumb follows the theme and clears the resize edge");
            ApplyAppearance(old);win.UpdateLayout();
            viewer.ScrollToTop();win.UpdateLayout();
            viewer.RaiseEvent(new System.Windows.Input.MouseWheelEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0,-120){
                RoutedEvent=System.Windows.Input.Mouse.MouseWheelEvent});
            win.UpdateLayout();
            double afterWheel=viewer.VerticalOffset;
            Pass(afterWheel>0,"mouse wheel scrolls the themed list");
            ((System.Windows.Input.RoutedCommand)track.IncreaseRepeatButton.Command).Execute(null,track.IncreaseRepeatButton);
            win.UpdateLayout();
            double afterPage=viewer.VerticalOffset;
            Pass(afterPage>afterWheel,"clicking the lower track pages down");
            track.Thumb.RaiseEvent(new DragStartedEventArgs(0,0){RoutedEvent=Thumb.DragStartedEvent});
            track.Thumb.RaiseEvent(new DragDeltaEventArgs(0,30){RoutedEvent=Thumb.DragDeltaEvent});
            track.Thumb.RaiseEvent(new DragCompletedEventArgs(0,30,false){RoutedEvent=Thumb.DragCompletedEvent});
            win.UpdateLayout();
            double afterDrag=viewer.VerticalOffset;
            Pass(afterDrag>afterPage,"dragging the thumb advances a long skill list");
            ((System.Windows.Input.RoutedCommand)track.DecreaseRepeatButton.Command).Execute(null,track.DecreaseRepeatButton);win.UpdateLayout();
            Pass(viewer.VerticalOffset<afterDrag,"the upper track can page back");
        }
        void VerifyFarm(){
            var old=defaults.Take(7).ToArray();old[3]=defaults[7];
            var migrated=BindingsFor(new Settings{Hotkeys=old});
            Pass(migrated.Take(7).SequenceEqual(old) && migrated[7]==0 && migrated[8]==defaults[8],
                "adding farm shortcuts retains old assignments including a conflict");
            if(page!=0)Press("Back");
            string stamp=DateTime.Now.ToString("yy-MM-dd HH:mm:ss",US);
            feed.Data.Parse("*** Entering Area: Serbule",20002,stamp);
            feed.Data.Parse("[Status] You earned 120 XP and reached level 2 in Gardening.",20003,stamp);
            feed.Data.Parse("[Status] You earned 450 XP in Mycology.",20004,stamp);
            Refresh();Press("RegularTab");Press("All");
            Pass(El("SkillLog").IsVisible && !El("Scroll").IsVisible && !El("T3").IsVisible && !El("AddSkill").IsVisible &&
                earningLabels.Count==2 && earningLabels.Values.All(x=>x.Text.Length>0) && !active.Skills.ContainsKey("Gardening"),
                "regular dashboard shows each non-Prodigy skill and its pace without token controls");
            VerifyListTools();
            PressShortcut("session");
            Pass(scope==1 && displayedLogin.XP==570 && El("OrderTokens").Visibility==Visibility.Collapsed && !El("SessionTokenLine").IsVisible,
                "session from Skill XP starts on regular gains");
            Press("Scope0");
            Pass(displayedLogin.XP==4200 && El("OrderTokens").Visibility==Visibility.Visible,"Prodigy view keeps separate totals");
            Press("Scope2");VerifyRunFilter();Press("OpenShare");
            var image=(System.Windows.Media.Imaging.BitmapSource)F<Image>("SharePreview").Source;
            var bytes=EncodeCard(image);
            var clip=ForClipboard(image,bytes);
            Pass(page==8 && displayedLogin.XP==4770 && displayedLogin.Count==3 && image.PixelWidth==960 &&
                bytes.Length>4000 && bytes[0]==137 && clip.ContainsImage() && clip.GetDataPresent("PNG"),
                "combined share preview creates both bitmap and PNG data without changing the clipboard");
            Press("Back");Press("Scope1");Press("Back");win.Opacity=0;
            SimulateKey(7);Press("FarmPace");Press("Span30");Press("FarmScope2");
            Pass(page==7 && span==30 && series.Count==3 && series.Sum(x=>x.Item2.Last())==4770*60,
                "farm shortcut and live graph include every skill once");
            Press("FarmAreas");Press("AreaTokens");Press("FarmScope1");Press("AreaFilter");
            Pass(!El("AreaTokens").IsVisible && F<WrapPanel>("AreaSkills").Children.Count==3,
                "regular area filters hide token sorting");
            Press("FarmProfiles");Press("CreateProfile");Box("ProfileName").Text="Garden";
            selections.Clear();selections.Add("Gardening");Press("SaveProfile");win.Opacity=0;
            Pass(page==0 && mode==1 && prefs.XpMode==1 && earningLabels.Count==1 && active.Pinned("Gardening",prefs),
                "save a loadout and apply regular pins");
            SimulateKey(7);Press("FarmProfiles");Press("CreateProfile");Box("ProfileName").Text="Bow";
            selections.Clear();selections.Add("Archery");Press("SaveProfile");win.Opacity=0;
            Pass(prefs.XpMode==0 && mode==1 && active.Pinned("Archery",prefs),"a Prodigy-only loadout opens Prodigy XP");
            SimulateKey(8);Pass(prefs.XpMode==1 && !active.Pinned("Archery",prefs),"next loadout wraps around without changing XP");
            SimulateKey(9);Pass(prefs.XpMode==0 && active.Skills["Archery"].Current==46323,"previous loadout restores the Prodigy balance");
            Press("RegularTab");Pass(mode==1 && El("Empty").IsVisible,"regular pins remain separate from Prodigy after switching");
            Press("Recent");Press("ProdigyTab");Pass(mode==1 && bars.Count==1,"regular Recent preserves the Prodigy pinned view");
            for(int i=0;i<110;i++)active.Regular.Earned["Test skill "+i]=new Earnings();
            Press("RegularTab");Press("All");
            var viewer=F<ScrollViewer>("SkillLog");viewer.ScrollToVerticalOffset(620);win.UpdateLayout();
            var first=F<StackPanel>("SkillGains").Children[0];
            Refresh();win.UpdateLayout();
            Pass(first==F<StackPanel>("SkillGains").Children[0] && earningLabels.Count==112 && viewer.VerticalOffset>0 &&
                viewer.ActualHeight<=viewer.MaxHeight+1,"long regular lists retain controls and scroll position across updates");
            VerifyScrollControls(viewer);
            Press("Recent");Press("ProdigyTab");
            SimulateKey(7);Press("FarmGoals");Press("NewFarmGoal");Box("FarmTarget").Text="0";Press("SetFarmGoal");
            Pass(El("GoalEditor").IsVisible && active.Skills["Archery"].Pref.GoalTokens==0,"reject empty skill goals");
            Box("FarmTarget").Text="1";Press("SetFarmGoal");Press("Back");win.Opacity=0;
            Pass(active.Skills["Archery"].Pref.GoalTokens==1,"goal editor saves the target");
            Press("Gear");win.Opacity=0;SelectSettings("Session");Press("OpenAlerts");Press("Corner2");Press("TestNotice");
            Pass(noticeWin.IsVisible && !noticeWin.IsActive && (GetStyle(new WindowInteropHelper(noticeWin).Handle,-20)&0x20)!=0,
                "floating alert preview passes input through and never takes focus");
            Press("Cancel");win.Opacity=0;
            Pass(!noticeWin.IsVisible && prefs.NoticeCorner!=2,"cancel closes preview and reverts its corner");
            Press("Gear");win.Opacity=0;SelectSettings("Session");Press("OpenAlerts");Press("Corner2");
            F<CheckBox>("WarnTen").IsChecked=true;F<CheckBox>("WarnFive").IsChecked=true;F<CheckBox>("ShowExpired").IsChecked=true;
            F<CheckBox>("FloatGoals").IsChecked=true;
            watches.Add("First Aid");Press("Save");win.Opacity=0;
            Pass(prefs.NoticeCorner==2 && prefs.WarnTen && prefs.WarnFive && prefs.ShowExpired && !ReminderClock.Watches(prefs,"Priest"),
                "save alert position and per-skill combat options");
            var timer=new CombatClock();long t=SecondsAt(DateTime.Now);
            timer.Use(CombatAbility.FromId("FirstAid7"),t,true);timer.Use(CombatAbility.FromId("CorruptHate11"),t,true);
            timer.Award("Endurance",45,t+45);
            Func<long,int> cue=at=>reminders.Check(prefs,timer.Active(t+at,true),t+at);
            Pass(cue(49)==0 && cue(50)==10 && cue(51)==0 && cue(54)==0 && cue(55)==5 && cue(55)==0 &&
                timer.Active(t+60,false,s=>ReminderClock.Watches(prefs,s)).Single().Skill=="First Aid" && timer.Active(t+68,false,s=>true).Count==0,
                "warn once at 10 and 5 seconds and highlight selected expired timers for eight seconds");
            ClearFloating();ClearNotices();
            feed.Data.Parse("[Status] You earned 249953700 Prodigy XP in Archery and gained a Prodigy Token.",20005,DateTime.Now.ToString("yy-MM-dd HH:mm:ss",US));
            Refresh();TickFloating(DateTime.Now);
            Pass(noticeWin.IsVisible && noticeHead.Text=="Goal reached" && active.Skills["Archery"].GoalDone==1,
                "live goal completion appears when the token arrives");
            TickFloating(DateTime.Now.AddSeconds(30));Pass(!noticeWin.IsVisible,"floating notification clears automatically");
        }
        void VerifyLoot(){
            if(page!=0)Press("Back");
            var data=feed.Data;
            string stamp=DateTime.Now.ToString("yy-MM-dd HH:mm:ss",US);
            const string item="[JSON:AddItem] {\"Name\":\"Great Phlogiston\",\"TypeId\":28107,\"Stack\":3,\"Flags\":[],\"FromName\":\"Jungle Rat\",\"FromEntityId\":87}";
            data.Parse("*** Entering Area: Serbule",20010,stamp);
            data.Parse("[Combat] "+active.Name+": Bite on Jungle Rat #87! Dmg: 11 health. (FATALITY!)",20011,stamp);
            data.Parse(item,20012,stamp);
            Refresh();PressShortcut("loot");
            Action<Button> click=b=>{b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));win.UpdateLayout();};
            Func<Button> first=()=>LootRows.Children.OfType<Button>().First();
            Press("ShowLootFilters");Press("LootArea");click(LootRows.Children.OfType<Button>().Last());
            Press("LootDate");click(LootRows.Children.OfType<Button>().Last());
            Box("LootQuery").Text="Jungle";win.UpdateLayout();
            Pass(page==9 && lootDate.HasValue && lootArea=="Serbule" && LootRows.Children.Count==1,"journal filters by date, zone and mob");
            click(first());Box("LootQuery").Text="phlogiston";
            Press("LootDate");Press("Back");Pass(Box("LootQuery").Text=="phlogiston","canceling a filter restores the item search");
            Press("Back");Pass(Box("LootQuery").Text=="Jungle","leaving a mob restores the original monster search");
            click(first());
            var button=first();
            var open=(ToolTipEventArgs)Activator.CreateInstance(typeof(ToolTipEventArgs),
                System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic,null,new object[]{true},null);
            button.RaiseEvent(open);
            var tip=(ToolTip)button.ToolTip;
            Pass(tip.Content is Border && ItemIcon(5508).PixelWidth>0 && lootMob=="Jungle Rat",
                "item hover builds a tooltip with an offline icon");
            click(button);
            Pass(lootType==28107 && LootSummary.Children[0] is Border && LootRows.Children.Count==1,"item opens with its source and stats");
            click(LootActions.Children.OfType<Button>().Last());
            LootSummary.Children.OfType<TextBox>().Single().Text="3";
            LootSummary.Children.OfType<CheckBox>().Single().IsChecked=true;
            click(LootSummary.Children.OfType<WrapPanel>().Single().Children.OfType<Button>().First());
            var goal=MyGoals().Single();
            Pass(lootTab==3 && goal.Notify && active.Loot.Count(goal)==0,"wishlist starts after earlier pickups and saves alerts");
            data.PickedUp-=LootArrived;data.PickedUp+=LootArrived;
            data.Parse(item,20013,stamp);
            Pass(active.Loot.Count(goal)==3 && headline=="Loot goal reached","matching live stack completes the item goal");
            ClearFloating();
            prefs.ShowLootGoals=true;CreateGoalWindow();goalWindow.Left=goalWindow.Top=-12000;
            UpdateGoalWindow();goalWindow.UpdateLayout();
            var hwnd=new WindowInteropHelper(goalWindow).Handle;
            Pass(goalWindow.IsVisible && !goalWindow.IsActive && goalFrame.ActualHeight>40 && (GetStyle(hwnd,-20)&0x08000000)!=0,
                "independent goal window renders without taking focus");
            Press("Back");win.Opacity=0;
            bool assigned=hotkey;hotkey=true;
            ToggleLock();Pass((GetStyle(hwnd,-20)&0x20)!=0 && !goalFrame.IsHitTestVisible,"goal overlay respects click-through");ToggleLock();
            hotkey=assigned;
            HideLootGoals();
            PressShortcut("session");Press("SessionLoot");
            Pass(lootSession==displayedLogin.AfterId && lootTab==1 && LootRows.Children.Count==1,"session opens its filtered item breakdown");
            Press("Back");Pass(page==6,"loot returns to selected session");Press("Back");win.Opacity=0;
            PressShortcut("loot");
            Pass(!El("LootFilters").IsVisible && El("ShowLootFilters").IsVisible,"loot filters start folded");
            Press("ShowLootFilters");Press("LootArea");
            click(LootRows.Children.OfType<Button>().ElementAt(1));Box("LootQuery").Text="test";Press("LootClear");
            Pass(lootArea!=null && Box("LootQuery").Text=="" && El("ResetLootFilters").IsVisible,"clearing loot search preserves the selected area");
            Box("LootQuery").Text="rat";string selectedArea=lootArea;
            Press("ToTracker");PressShortcut("loot");
            Pass(lootArea==selectedArea && Box("LootQuery").Text=="rat" && filtersOpen,"loot journal restores its search and selected area after returning from the tracker");
            Press("ResetLootFilters");
            Pass(lootArea==null && Box("LootQuery").Text=="rat","resetting loot filters preserves the typed search");
            Press("LootRates");click(LootActions.Children.OfType<Button>().Last());
            click(LootRows.Children.OfType<Button>().Last());click(LootActions.Children.OfType<Button>().ElementAt(1));
            Pass(lootOrder==3 && compareAreas && LootRows.Children.Count!=0,"compare can rank areas by total loot value");
            Press("LootGoals");click(LootActions.Children.OfType<Button>().First());
            Box("LootQuery").Text="Marvelous Forest Masquerade Mask";win.UpdateLayout();
            Pass(LootRows.Children.Count>=1 && first().ToolTip is ToolTip,"wishlist can find gear before the first drop");
            Press("Back");Press("Back");win.Opacity=0;
            EnsureCard();DrawCard(active.Hunt.Estimate("Jungle Rat"),"SELECTED TARGET",null);
            SetTargetInput(true);
            Pass(floatWin.IsHitTestVisible && floatBody.Children.OfType<StackPanel>().Any(),"target history can be inspected while Alt is held");
            SetTargetInput(false);Pass(!floatWin.IsHitTestVisible,"target returns to click-through");
            VerifyGearCards();
            VerifyTools();
        }
        void VerifyMenu(){
            Action<Button> click=b=>{b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));win.UpdateLayout();};
            Func<string,Button> link=id=>LootRows.Children.OfType<Button>().Single(b=>(string)b.Tag==id);
            Func<string,Button> tile=name=>((UniformGrid)LootRows.Children[0]).Children.OfType<Button>().Concat(LootRows.Children.OfType<Button>()).Single(b=>(string)b.Tag==name);
            var initial=prefs.MenuShortcuts;
            var bar=F<UniformGrid>("QuickBar");
            Pass(bar.Children.OfType<Button>().All(b=>((StackPanel)b.Content).Children.OfType<TextBlock>().Any(t=>t.Text.Length>0)),
                "tracker shortcuts have visible names");
            Press("OpenTools");
            Pass(AtMenuStart && groups.Length==9 && ((UniformGrid)LootRows.Children[0]).Children.Count==9 &&
                foundLinks.Count==0 && El("ToTracker").IsVisible,"menu starts with nine tiles and a tracker button");
            foreach(var group in groups){
                click(tile(group.Title));
                Pass(foundLinks.SequenceEqual(group.Links) && Tx("MenuTitle").Text==group.Title && foundLinks.Count<=7,
                    group.Title+" shows only its own tasks");
                foreach(var entry in group.Links){
                    click(link(entry.Id));
                    if(InMenu || page==0 || !El("ToolsHome").IsVisible || !El("ToTracker").IsVisible)
                        throw new Exception("Missing navigation for "+entry.Label);
                    Press("Back");
                    if(!InMenu || section!=group || !foundLinks.Contains(entry))throw new Exception("Menu return failed for "+entry.Label);
                }
                Press("Back");
                Pass(AtMenuStart && !foundLinks.Any(),"Back from "+group.Title+" restores all nine sections");
            }
            Pass(pages.Count==0 && parentTool==null,"every destination returns to its original category");
            click(tile("Adventure"));
            click(((DockPanel)link("zone").Content).Children.OfType<Button>().Single());
            Pass(InMenu && prefs.Field.StarPages.Contains("zone"),"star an Adventure page without opening it");
            Press("Back");
            click(((WrapPanel)((ScrollViewer)LootSummary.Children[0]).Content).Children.OfType<Button>().First());
            Pass(tool.Title=="Zone assistant","favorite goes straight to zone activities");
            Press("Back");prefs.Field.StarPages.Clear();DrawTool();
            double tracker=prefs.Width,wide=prefs.Field.ToolWidth,other=prefs.Field.OtherWidth;
            var anchor=trackerAnchor;
            prefs.Field.ToolWidth=690;prefs.Field.OtherWidth=326;Layout();DrawTool();
            click(tile("Adventure"));
            Pass(El("SectionRail").IsVisible && CurrentGroup().Title=="Adventure","wide section navigation highlights Adventure");
            click(F<StackPanel>("SectionLinks").Children.OfType<Button>().Single(b=>((MenuGroup)b.Tag).Title=="Crafting"));
            Pass(InMenu && section.Title=="Crafting","one click switches sections");
            click(link("recipes"));Box("ToolSearch").Text="soup";Press("WorkspaceSize");
            Pass(El("Frame").Width==326 && prefs.Width==tracker && !El("SectionRail").IsVisible && Box("ToolSearch").Text=="soup",
                "compact workspace keeps the current recipe search and tracker width");
            Press("WorkspaceSize");
            Pass(El("Frame").Width==690 && El("SectionRail").IsVisible && Box("ToolSearch").Text=="soup" && trackerAnchor==anchor,
                "expand restores the previous workspace width without moving the tracker anchor");
            Press("ToolsHome");click(tile("Crafting"));click(link("recipes"));
            Pass(Box("ToolSearch").Text=="soup","returning to Crafting restores the recipe search");
            Press("ClearTool");Press("ToolsHome");click(tile("Windows"));click(link("layouts"));
            var originalLayout=CaptureLayout("Original");
            var dashboard=prefs.Field.Window("Dashboard");
            var oldKeys=defaults.Take(17).ToArray();oldKeys[1]=defaults[17];
            Pass(BindingsFor(new Settings{Hotkeys=oldKeys})[17]==0,"an existing custom key wins a layout shortcut conflict");
            RunHotkey(17);
            Pass(prefs.Field.CurrentLayout=="Combat" && prefs.TargetEnabled && prefs.ShowCombatClock &&
                FieldEnabled("Loot ticker") && !FieldEnabled(CraftWindow),"layout hotkey selects Combat");
            RunHotkey(17);
            Pass(FieldEnabled(CraftWindow) && FieldEnabled(StockWindow) && FieldEnabled(PlanWindow) &&
                !prefs.TargetEnabled,"Crafting layout shows all three companions");
            RunHotkey(17);
            Pass(FieldEnabled(ZoneWindow) && FieldEnabled(VendorWindow) && FieldEnabled(TodoWindow) &&
                prefs.ShowLootGoals,"Exploring layout selects field and wishlist windows");
            dashboard.X=589;dashboard.Pass=!dashboard.Pass;
            ApplyLayout(originalLayout);
            var expected=originalLayout.Windows.First(x=>x.Name=="Dashboard");
            Pass(dashboard==prefs.Field.Window("Dashboard") && dashboard.Pass==expected.Pass && dashboard.X.Equals(expected.X) &&
                NearEdge(305,100,90,300,double.NaN,false)==306 && double.IsNaN(NearEdge(35,100,0,800,double.NaN,true)),
                "layout restores live option references and snaps only within ten pixels");
            Press("ToolsHome");Box("ToolSearch").Text="Great Phlogiston";win.UpdateLayout();
            Pass(firstGuideMatch!=null && firstGuideMatch.Title=="Great Phlogiston","menu search prioritizes an exact game item");
            click(LootRows.Children.OfType<Button>().First(b=>b.Tag as string=="›"));
            Pass(tool.Title=="Item details" && CurrentGroup().Title=="Items" && El("NavTitle").IsVisible,"catalog results open in their own section");
            Press("Back");Pass(Box("ToolSearch").Text=="Great Phlogiston","back restores the menu catalog query");
            Press("ClearTool");click(tile("Windows"));click(link("windows"));Box("ToolSearch").Text="To Do";win.UpdateLayout();
            Func<Button> todo=()=>LootRows.Children.OfType<DockPanel>().SelectMany(r=>r.Children.OfType<Button>()).Single(b=>b.Tag as string==TodoWindow);
            bool previous=FieldEnabled(TodoWindow);click(todo());
            Pass(FieldEnabled(TodoWindow)!=previous && Box("ToolSearch").Text=="To Do","toggle a filtered window without leaving the list");
            click(todo());Press("ToolsHome");prefs.Field.ToolWidth=wide;prefs.Field.OtherWidth=other;Layout();DrawTool();win.UpdateLayout();
            click(tile("Combat"));
            Box("ToolSearch").Text="bestiary";
            Pass(foundLinks.Single().Id=="beasts","older names still find the same tool");
            Box("ToolSearch").Text="recipes";win.UpdateLayout();
            Pass(foundLinks.Count==1 && foundLinks[0].Id=="recipes","menu searches all tasks from another section");
            click(link("recipes"));Press("Back");
            Pass(InMenu && Box("ToolSearch").Text=="recipes" && foundLinks.Count==1,"Back restores the menu query");
            Box("ToolSearch").Text="wishlist";click(link("wishlist"));
            Pass(page==9 && lootTab==3,"menu jumps directly into the wishlist");
            Press("Back");Pass(InMenu && Box("ToolSearch").Text=="wishlist","journal returns to filtered menu");
            Box("ToolSearch").Text="not-a-feature";
            Pass(!foundLinks.Any() && LootSummary.Children.Count>0,"empty feature search gives clear recovery");
            Press("ClearTool");
            Pass(foundLinks.SequenceEqual(section.Links) && section.Title=="Combat","clear search returns to the same section");
            click(link("timer"));Press("ToolsHome");
            Pass(AtMenuStart && pages.Count==0,"Menu on a tool goes straight to all nine sections");
            Press("EditShortcuts");Box("ToolSearch").Text="item search";
            click(link("items"));
            Pass(changingShortcuts.Count==3 && !changingShortcuts.Contains("items"),"full shortcut bar never overwrites another choice");
            ChooseLink(destinations["planner"]);click(link("items"));Press("Back");Press("Back");
            Pass(InMenu && changingShortcuts==null && prefs.MenuShortcuts==initial,"cancel shortcut changes without changing the tracker");
            Press("EditShortcuts");ChooseLink(destinations["planner"]);click(tile("Items"));click(link("items"));
            Press("EditShortcuts");Press("ToTracker");
            Pass(page==0 && prefs.MenuShortcuts=="loot,session,items","saved shortcuts keep their selected order");
            PressShortcut("items");
            Pass(page==10 && tool.Title=="Item search" && pages.Count==0,"item shortcut skips menu");
            Press("Back");Pass(page==0,"shortcut returns directly to tracker");
            PressShortcut("loot");Press("Back");
            Press("OpenTools");Press("EditShortcuts");
            click(LootActions.Children.OfType<Button>().First());Press("EditShortcuts");
            Box("ToolSearch").Text="session totals";click(link("session"));
            Press("ToTracker");
            Pass(page==0 && prefs.MenuShortcuts==initial && trackerAnchor==null,"reset shortcuts and jump directly back to tracker");
            Press("OpenTools");click(tile("Settings"));click(link("display"));
            ApplyAppearance(!prefs.GorgonTheme);Press("ToolsHome");
            Pass(AtMenuStart && gorgon==prefs.GorgonTheme,"Menu cancels a settings preview without changing the saved theme");
            Press("ToTracker");
            Press("OpenTools");click(tile("Items"));click(link("items"));ItemDetails(28107);Press("ToTracker");
            Pass(page==0 && pages.Count==0 && section==null && trackerAnchor==null,"Tracker clears nested pages and restores the XP view");
            Press("OpenTools");
            Pass(InMenu && section!=null && section.Title=="Items","reopening the menu remembers the last selected section");
            Press("Back");Press("ToTracker");
            var existing=defaults.Take(15).ToArray();existing[13]=defaults[15];
            var upgraded=BindingsFor(new Settings{Hotkeys=existing});
            Pass(upgraded.Take(15).SequenceEqual(existing) && upgraded[15]==0 && upgraded[16]==defaults[16],
                "v1.21 hotkey migration retains conflicts and assigns only unused defaults");
        }
        void VerifyCrafting(Action<Button> click){
            Action<string> action=label=>click(LootActions.Children.OfType<Button>().Single(b=>b.Content as string==label));
            Action<string> row=label=>click(LootRows.Children.OfType<Button>().Single(b=>b.Content as string==label));
            Func<DockPanel> first=()=>LootRows.Children.OfType<DockPanel>().First();
            Func<DockPanel> soup=()=>LootRows.Children.OfType<DockPanel>().Single(d=>d.Children.OfType<Button>().Any(b=>b.Tag as string=="Squash Soup"));
            action("Track");
            Pass(Crafts.Project==1 && FieldEnabled(CraftWindow) && ProjectLists().Single().Quantity==4,
                "Track keeps the saved quantity and enables the crafting overlay");
            DisplayField(CraftWindow,true,"Single",DrawCraft);
            var panel=panels[CraftWindow];panel.Host.UpdateLayout();
            Pass(panel.Host.IsVisible && !panel.Host.IsActive && panel.Body.Children.OfType<ScrollViewer>().Any(),
                "craft tracker shows a scrollable material breakdown without taking focus");
            panel.Option.Pass=true;PanelInput(panel);
            Pass(!panel.Frame.IsHitTestVisible && (GetStyle(new WindowInteropHelper(panel.Host).Handle,-20)&0x20)!=0,
                "craft tracker supports independent click-through");
            panel.Host.Hide();panel.Option.Pass=false;
            RecipeSearch();Box("ToolSearch").Text="squash soup";win.UpdateLayout();
            var buttons=soup().Children.OfType<Button>().ToArray();
            Pass(buttons.Length==2 && buttons[1].ToolTip is ToolTip,"recipe results have a separate star and a product tooltip");
            click(buttons[0]);
            Pass(Crafts.Stars.Contains(113) && Box("ToolSearch").Text=="squash soup","star a recipe without losing the search");
            action("Sort  ▾");row("Fewest missing");
            action("Filter  ▾");
            click(LootRows.Children.OfType<Button>().First());
            Box("ToolSearch").Text="Cooking";click(first().Children.OfType<Button>().First());
            click(first().Children.OfType<Button>().Last());
            click(((WrapPanel)LootSummary.Children[0]).Children.OfType<Button>().First());
            Pass(Crafts.Filter.Skill=="Cooking" && Crafts.Skills.Contains("Cooking") && Crafts.Filter.Sort==2 &&
                Box("ToolSearch").Text=="squash soup","apply a starred skill and sort with the compact recipe controls");
            action("Sort  ▾");Press("Back");
            Pass(tool.Title=="Recipes" && tool.Dismiss==null,"Back closes a recipe picker and returns to results");
            click(soup().Children.OfType<Button>().Last());
            Pass(tool.Title=="Materials" && Crafts.Recent.First()==-113,"opening a result records a recent recipe");
            action("Save list");
            var more=LootActions.Children.OfType<Button>().Single(b=>b.ContextMenu!=null);
            Pass(more.ContextMenu.Items.OfType<MenuItem>().Any(m=>m.Header as string=="Remove saved list"),
                "secondary recipe actions include removing a saved list");
            Func<Button> costs=()=>LootRows.Children.OfType<Button>().Single(b=>(b.Content as string??"").Contains("XP and cost"));
            int collapsed=LootRows.Children.OfType<Border>().Count();click(costs());
            Pass(LootRows.Children.OfType<Border>().Count()==collapsed+1 && tool.Folds.Contains("XP and cost per craft"),"expand recipe XP and costs without leaving materials");click(costs());
            var tree=LootRows.Children.OfType<WrapPanel>().First().Children.OfType<Button>().First();
            click(tree);
            var butter=LootRows.Children.OfType<DockPanel>().ElementAt(2);
            int count=LootRows.Children.Count;
            click(butter.Children.OfType<Button>().First());
            Pass(tool.Title=="Ingredient tree" && LootRows.Children.Count>count,"expand butter inside squash soup to see its ingredients");
            Press("Back");Shopping();action("Combine all");action("Track all");
            Pass(Crafts.Project==-1 && ProjectLists().Count==2 && tool.Title=="Combined list","track a combined shopping list");
            action("Hide tracker");
            Pass(!FieldEnabled(CraftWindow),"hide the tracker without losing shopping lists");
            IngredientSearch();Box("ToolSearch").Text="Butter";click(LootRows.Children.OfType<Button>().First());
            Box("ToolSearch").Text="squash soup";
            Pass(tool.Title=="Recipes" && soup().Children.OfType<Button>().Last().Tag as string=="Squash Soup" &&
                Crafts.Filter.Skill=="Cooking","reverse ingredient search keeps regular filters separate");
            RecentCrafts();
            Pass(LootRows.Children.Count>=2 && Crafts.Recent.Contains(-113) && Crafts.Recent.Contains(5011),
                "recent items and recipes share one list");
            VerifyDiscovery(click);
        }
        void VerifyDiscovery(Action<Button> click){
            Action<string> action=label=>click(LootActions.Children.OfType<Button>().Single(b=>b.Content as string==label));
            Action<string> row=label=>click(LootRows.Children.OfType<Button>().Single(b=>b.Content as string==label));
            Func<Button> first=()=>LootRows.Children.OfType<Button>().First();
            Universal("Butter");click(first());
            Pass(tool.Title=="Materials","exact universal search result opens the recipe");
            Learn(FieldGuide.Data.Recipes[113]);click(first());
            Pass(tool.Title=="NPC details" && LootRows.Children.OfType<Button>().Any(b=>(b.Content as string??"").Contains("Recipe sources")),
                "trainer links open the NPC and collapsible lessons");
            var lesson=LootRows.Children.OfType<Button>().First(b=>(b.Content as string??"").Contains("Recipe sources"));
            int before=LootRows.Children.Count;click(lesson);
            Pass(LootRows.Children.Count>before,"expanding lessons reveals the trainer catalog");
            QuestPage(World.Quests.First(q=>q.Id==19501));
            Pass(LootRows.Children.OfType<Button>().Any(b=>b.ContextMenu!=null),"quest reward opens recipe actions");
            GiftFans(5011);click(first());
            Pass(tool.Title=="NPC details","reverse gift lookup links back to NPC details");
            var vault=new GearReport{At=DateTime.Now};
            vault.Owned[5011]=3;vault.Stacks[5011]=2;
            vault.Places[5011]=new System.Collections.Generic.Dictionary<string,long>{{"Inventory",1},{"Bank",2}};
            storage=vault;
            Inventory();action("Sort  ▾");row("Group by location");
            Pass(LootRows.Children.OfType<Button>().Count()==2,"group inventory by storage location");
            click(first());
            var item=LootRows.Children.OfType<Button>().First(b=>b.ContextMenu!=null);
            var record=item.ContextMenu.Items.OfType<MenuItem>().Single(x=>(string)x.Header=="Record price");
            record.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));win.UpdateLayout();
            var input=LootRows.Children.OfType<DockPanel>().First();
            input.Children.OfType<TextBox>().Single().Text="18.75";
            click(input.Children.OfType<Button>().Single());
            Pass(Crafts.Personal && new Market(Crafts).Unit(5011)==18.75,"right-click action records an item price with decimals");
            action("My prices");Pass(!Crafts.Personal && new Market(Crafts).Unit(5011)==30,"base prices leave price history intact");
            PlanXP("Cooking");action("Levels");
            var fields=LootRows.Children.OfType<DockPanel>().SelectMany(p=>p.Children.OfType<TextBox>()).ToArray();
            fields[0].Text="31";fields[1].Text="30";row("Apply");
            Pass(tool.Dismiss!=null && Crafts.PlanGoal!=30,"reject a crafting target below the starting level");
            fields[1].Text="35";row("Apply");action("Sort");row("XP per council");
            Pass(Crafts.PlanGoal==35 && tool.Dismiss==null && first().ContextMenu!=null,"manual levels and XP efficiency sort open recipe actions");
            PlanSettings();action("Breakdown off");
            Pass(Crafts.BreakDown,"make or buy toggles raw materials for shopping lists");
            Crafts.BreakDown=false;
            double original=prefs.Width;
            prefs.Field.ToolWidth=515;Layout();
            Pass(El("Frame").Width==515 && prefs.Width==original && toolResize.IsVisible,"tool resize stays independent of tracker width");
            prefs.Field.ToolWidth=0;Layout();
            RunHotkey(15);Pass(tool.Title=="Recipes","crafting shortcut opens the recipe browser");
            RunHotkey(16);Pass(tool.Title=="Inventory","inventory shortcut opens storage");
            RunHotkey(16);Pass(page==0,"repeat inventory shortcut returns to XP");
            OpenTools();
        }
        void VerifyActivityTools(Action<Button> click){
            var opt=ActivityOptions;
            Action<string> act=label=>click(LootActions.Children.OfType<Button>().Single(b=>b.Content as string==label));
            Pass(!FieldEnabled(WisdomWindow) && !FieldEnabled(TripWindow) && !opt.Monitor,"new floating windows and chat monitoring start off");
            var now=SecondsAt(DateTime.Now);
            var timer=new BossClock{Name="Sample",Last=now-61,Minutes=1};
            opt.Timers.Add(timer);lastTimerTick=0;ClearFloating();TickActivity(now);
            Pass(floating.Count==0,"a timer that expired before launch sends no replay notice");
            timer.Last=now-59;TickActivity(now+1);TickActivity(now+2);
            Pass(floating.Count==1 && timer.Alerted==timer.Last,"boss timer crossing produces a single ready notice");
            opt.Timers.Clear();ClearFloating();lastTimerTick=0;
            ChatPage();act("Start watching");opt.Words.Add("jelly");
            ChatArrived(active,"Trade","Scout: Royal Jelly",now);
            ChatArrived(active,"Trade","Scout: Bread",now);
            act("History");Box("ToolSearch").Text="jelly";
            Pass(chatLines.Count==2 && chatLines.Count(c=>c.Match!=null)==1 && alertQueue.Count==1,"chat watches only subscribed terms and has a separate searchable history");
            act("Stop watching");Pass(chatLines.Count==0 && !opt.Monitor,"stopping chat clears memory");
            opt.Words.Clear();alertQueue.Clear();
            OpenTools();WalletPage();act("Record");
            LootRows.Children.OfType<TextBox>().Single().Text="Royal Jelly";
            var controls=LootRows.Children.OfType<DockPanel>().Last();
            controls.Children.OfType<TextBox>().Single().Text="500";
            click(controls.Children.OfType<Button>().Single());
            Pass(tool.Title=="Wallet" && opt.Sales.Single().Amount==500,"wallet records a manual sale and goes back to the ledger");
            PaymentDetails(opt.Sales[0]);act("Remove entry");Pass(opt.Sales.Count==0,"manual sale entry can be corrected");
            var g=new GearReport{Character="Scout",ServerName=active.Server,At=DateTime.Now};
            g.Owned[5011]=7;g.Places[5011]=new Dictionary<string,long>{{"Inventory",7}};g.Stacks[5011]=1;
            account=new List<GearReport>{g};AccountPage();Box("ToolSearch").Text="Butter";
            click(LootRows.Children.OfType<Button>().Single());
            var qty=LootRows.Children.OfType<DockPanel>().Last();
            qty.Children.OfType<TextBox>().Single().Text="3";click(qty.Children.OfType<Button>().Single());
            Pass(opt.Transfers.Single().Count==3 && tool.Title=="Account inventory","a transfer checklist keeps the selected quantity");
            opt.Transfers.Clear();account=null;
            CraftReview(new List<ActivityEntry>{new ActivityEntry{Code=1,Name="Sample craft",At=now,XP=4}});
            Pass(tool.Title=="Craft details" && LootRows.Children.Count>2,"craft details render estimated inputs and prices");
            TripPage();var tick=LootRows.Children.OfType<DockPanel>().SelectMany(b=>b.Children.OfType<CheckBox>()).First();
            tick.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
            Pass(opt.Stops.Count==1,"trip checks persist independently of quest status");act("Reset checks");
            OpenTools();
        }
        void VerifyAdventure(Action<Button> click){
            var original=active.Report;var originalStock=storage;
            active.Report=new Sheet{At=DateTime.Now,Player=active.Name};
            var j=active.Report.Journal=new Journey{HasQuests=true,HasOrders=true,HasPeople=true,HasTitles=true,Host="Fainor",Activity="Cooking",Seconds=600};
            j.Active.Add("Tomb1_CollectSpiderLegs");j.Orders.Add("Fishing_GrapefishFillets");
            var npc=new Contact{Key="NPC_Braigon",Level="Friends",Favor=450,Gifts=2,Reset=DateTime.UtcNow.AddHours(1)};
            j.People.Add(npc.Key,npc);
            var d=Journey.Quest(j.Orders.Single());
            storage=new GearReport{At=DateTime.Now};
            storage.Owned[d.Goods.Single()]=6;storage.Owned[5011]=3;
            Action<string> act=label=>click(LootActions.Children.OfType<Button>().Single(b=>b.Content as string==label));
            JournalPage("");Box("ToolSearch").Text="Their Hairy Legs";
            click(LootRows.Children.OfType<Button>().Single());act("Pin to To Do");
            Pass(Plans.Pinned("Quest",j.Active.Single()),"quest search opens its details and pins the result");
            Press("Back");Pass(tool.Query=="Their Hairy Legs","journal remembers search on return");
            OrdersPage("Serbule",false);
            click(LootRows.Children.OfType<Button>().Single(b=>b.Tag as string=="›"));
            act("Add supplies to list");
            int projects=ProjectLists().Count;
            click(LootRows.Children.OfType<Button>().Single(b=>(b.Content as string??"").StartsWith("Add 4 batches")));
            Pass(Plans.Shopping.Single()==d.Key && ProjectLists().Count==projects+1 && ProjectLists().Last().Quantity==4,
                "order supplies and four missing fillets carry over to shopping lists");
            Pass(!ShoppingShortages().Any(s=>s.Id==d.Goods.Single()),"gathering list counts saved recipe ingredients instead of ordering finished fillets twice");
            prefs.Field.Shopping.Remove(ProjectLists().Last());
            FavorPage("",true);
            var favor=LootRows.Children.OfType<DockPanel>().Single();
            click(favor.Children.OfType<Button>().First());
            click(LootRows.Children.OfType<DockPanel>().Single().Children.OfType<Button>().Last());
            Pass(Plans.Favorites.Single()==npc.Key && tool.Title=="Friendship" && adventureClocks.Count==1,"favorite an NPC with a gift on hand and inspect its live reset");
            TimerPage("",false);
            Pass(adventureClocks.Count==2,"vendor and hangout clocks update together");
            long now=SecondsAt(DateTime.Now);
            ClearFloating();Plans.VendorAlerts=true;lastAdventureTick=now-2;npc.Reset=DateTime.UtcNow.AddSeconds(-1);
            AdventureNotices(now);AdventureNotices(now);
            Pass(floating.Count==1 && adventureNotice,"vendor due notice only fires once per reset");
            ClearFloating();Plans.HangoutAlerts=true;j.Seconds=0;
            AdventureNotices(now);AdventureNotices(now);
            Pass(floating.Count==1,"hangout notice fires once when remaining time reaches zero");ClearFloating();
            Plans.LoginReminder=true;long login=feed.Data.LoginSecond;
            feed.Data.LoginSecond=now;AdventureNotices(now);AdventureNotices(now);
            Pass(floating.Count==1,"optional login reminder fires once");ClearFloating();feed.Data.LoginSecond=login;
            ZonePage("Serbule");
            Pass(LootRows.Children.OfType<Button>().Count(b=>b.Tag as string=="›")==5,"zone assistant links all five activities");
            click(LootRows.Children.OfType<Button>().First());Pass(tool.Title=="My quests","zone quest row opens the filtered journal");
            CompletionPage();var cards=(UniformGrid)LootRows.Children[0];
            Pass(cards.Children.Count==6,"progress dashboard links six personal milestones");
            click((Button)cards.Children[3]);Pass(tool.Title=="Unlocked titles","open unlocked titles from the dashboard");
            TodoPage();
            var add=LootRows.Children.OfType<DockPanel>().First();
            add.Children.OfType<TextBox>().Single().Text="Visit town";
            click(add.Children.OfType<Button>().Single());
            Pass(Plans.Tasks.Count==2 && Plans.Tasks[1].Label=="Visit town","custom notes and quest pins share the checklist");
            var removed=Plans.Tasks[0];RemoveTask(removed);Press("UndoButton");
            Pass(Plans.Tasks[0]==removed && Plans.Tasks.Count==2,"Undo restores a task in its original position");
            foreach(string name in new[]{ZoneWindow,TodoWindow,VendorWindow,StockWindow,PlanWindow,WisdomWindow,TripWindow}){
                DisplayField(name,true,"adventure",p=>{
                    if(name==ZoneWindow)DrawZone(p);else if(name==TodoWindow)DrawTodo(p);else if(name==StockWindow)DrawStockCard(p);
                    else if(name==PlanWindow)DrawPlanCard(p);else if(name==WisdomWindow)DrawWisdom(p);else if(name==TripWindow)DrawTrip(p);else DrawTimers(p);
                });
                var p2=panels[name];p2.Host.UpdateLayout();
                Pass(p2.Host.IsVisible && !p2.Host.IsActive && p2.Body.Children.Count>0,name+" displays activities without stealing focus");
                if(name==TodoWindow){
                    var check=p2.Body.Children.OfType<DockPanel>().First().Children.OfType<CheckBox>().Single();
                    check.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
                    Pass(Plans.Tasks[0].Done,"check off a pinned quest in the floating window");
                }
                p2.Option.Pass=true;PanelInput(p2);
                Pass(!p2.Frame.IsHitTestVisible,name+" honors independent click-through");
                p2.Host.Hide();
            }
            VerifyActivityTools(click);
            prefs.Field.Adventures.Remove(Plans);active.Report=original;storage=originalStock;ResetAdventure();OpenTools();
        }
        void VerifyTools(){
            var anchor=new Point(win.Left,win.Top);
            Press("Gear");
            var edge=new Rect(anchor.X-1200,anchor.Y-1200,win.ActualWidth+1100,win.ActualHeight+1000);
            FitTracker(edge);RememberPosition();
            Pass(win.Left<anchor.X && win.Top<anchor.Y && prefs.X==anchor.X && prefs.Y==anchor.Y,
                "fitting a panel to the bottom right edge never persists its temporary position");
            Press("Cancel");
            Pass(page==0 && win.Left==anchor.X && win.Top==anchor.Y && trackerAnchor==null,"cancel restores tracker after temporary settings displacement");
            Press("Gear");win.Top-=240;ShowHotkeys(true);ShowHotkeys(false);Press("Save");
            Pass(page==0 && win.Left==anchor.X && win.Top==anchor.Y,"save restores original tracker coordinates after nested settings");
            var old=defaults.Take(10).ToArray();old[1]=defaults[13];
            var migrated=BindingsFor(new Settings{Hotkeys=old});
            Pass(migrated.Take(10).SequenceEqual(old) && migrated.Length==18 && migrated[13]==0,"v1.18 hotkeys survive field shortcut conflicts");
            VerifyMenu();Press("OpenTools");Pass(InMenu,"feature menu opens from the tracker");
            ItemSearch();Box("ToolSearch").Text="Great Phlogiston";win.UpdateLayout();
            Action<Button> click=b=>{b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));win.UpdateLayout();};
            click(LootRows.Children.OfType<Button>().First());
            Pass(tool.Title=="Item details" && LootActions.Children.Count>=2,"catalog selection opens sources, plan and alert");
            Press("Back");Pass(Box("ToolSearch").Text=="Great Phlogiston","back retains catalog search");
            var goal=MyGoals().Single();Wish(goal.Type,9);Wish(goal.Type,9);
            Pass(goal.Amount==active.Loot.Count(goal)+9 && MyGoals().Count()==1,"wishlist top-up keeps progress and is idempotent");
            Planner();PlanItem(goal.Type);win.UpdateLayout();
            Pass(LootRows.Children.OfType<Button>().Count()>=2,"planner links verified sources");
            AreaDetail(active.Hunt.Area);Beast("Jungle Rat");win.UpdateLayout();
            Pass(LootRows.Children.OfType<Button>().Any(),"area and enemy history connect to collected items");
            Trends();click(LootActions.Children.OfType<Button>().Last());
            Pass(LootRows.Children.Count>0,"route comparison opens for the current session");
            Materials(FieldGuide.Data.Recipes[1],5011);
            var materialCount=LootRows.Children.OfType<DockPanel>().First().Children.OfType<TextBox>().Single();
            materialCount.Text="10";
            click(LootActions.Children.OfType<Button>().Single(b=>(string)b.Content=="Save list"));
            Pass(prefs.Field.Shopping.Single().Player==active.Key && prefs.Field.Shopping.Single().Quantity==4,
                "shopping list belongs to the active character and rounds output up to whole crafts");
            var snap=new GearReport();snap.Owned[5010]=3;snap.Owned[5001]=10;storage=snap;DrawTool();
            click(LootRows.Children.OfType<Button>().Single(b=>b.Content as string=="Add missing to wishlist"));
            Pass(MyGoals().Single(g=>g.Type==5010).Amount==5 && !MyGoals().Any(g=>g.Type==5001),
                "shopping action adds only missing materials from the export");
            VerifyCrafting(click);
            VerifyAdventure(click);
            NewRule(7,goal.Type);click(LootActions.Children.OfType<Button>().First());
            long now=SecondsAt(DateTime.Now);pickups.Clear();alertQueue.Clear();
            var drop=new LootEvent{Id=30000,At=now,Source=87,Type=goal.Type,Name=goal.Name,Quantity=2};
            FieldPickup(active,drop);FieldPickup(active,drop);
            Pass(alertQueue.Count==2 && pickups.Single().Quantity==4,"live specific-item alerts and combined ticker update together");
            var rule=new AlertRule{Kind=ruleLabels[0]};
            alertQueue.Clear();Crossing(rule,"Priest",true,"old");Crossing(rule,"Priest",false,"reset");
            Crossing(rule,"Priest",true,"new");Crossing(rule,"Priest",true,"repeat");
            Pass(alertQueue.Count==1 && alertQueue.Peek().Item2=="new","custom thresholds fire on crossings without replay spam");
            ResetRules();prefs.Field.Rules.Clear();Press("ToolsHome");Press("ToTracker");win.Opacity=0;
            foreach(string name in new[]{"Dashboard","Loot ticker","Area summary"}){
                DisplayField(name,true,"test",p=>{
                    if(name=="Dashboard")DrawDashboard(p);else if(name=="Loot ticker")DrawTicker(p);else DrawArea(p);
                });
                var field=panels[name];field.Host.UpdateLayout();
                if(name=="Dashboard"){
                    bool on=field.Option.Visible;field.Option.Visible=true;
                    TickDashboard();var first=field.Body.Children[0];TickDashboard();
                    Pass(field.Body.Children[0]==first && refreshDashboard!=null,"dashboard refresh reuses its controls between changes");
                    field.Option.Visible=on;
                }
                Pass(field.Host.IsVisible && !field.Host.IsActive && field.Frame.ActualHeight>40,name+" renders without taking focus");
                field.Option.Pass=true;PanelInput(field);
                Pass(!field.Frame.IsHitTestVisible && (GetStyle(new WindowInteropHelper(field.Host).Handle,-20)&0x20)!=0,name+" supports independent click-through");
                field.Host.Hide();
            }
            OpenSession();RunTab("History");RunTab("Skills");
            if(displayedLogin!=null && sessionLines.Count>0){
                var png=RenderCard(displayedLogin,DateTime.Now);
                Pass(png.PixelHeight==548+sessionLines.Count*58,"session PNG includes session-wide loot");
            }
            Press("Back");win.Opacity=0;
        }
        void VerifyGearCards(){
            PressShortcut("loot");Press("LootItems");
            int before=active.Loot.Entries.Count;
            var gear=new SavedGear{TypeID=41208,Name="Marvelous Spring Fairy Leggings of Loud Playing",
                Level=110,Slot="Legs",Rarity="Legendary",Exported=DateTime.Now,Value=2574,Durability=.20,CraftPoints=20,
                IsAugmented=true,TSysPowers=new System.Collections.Generic.List<GearPower>{
                    new GearPower{Power="BlastAbilityRange",Tier=13},new GearPower{Power="BardBoostNature",Tier=22},
                    new GearPower{Power="SongOfDiscordBoost",Tier=22}}};
            savedView=true;savedReport=new GearReport{At=gear.Exported,Items=new System.Collections.Generic.List<SavedGear>{gear}};
            Box("LootQuery").Text="legendary";win.UpdateLayout();
            var row=LootRows.Children.OfType<Button>().Single();
            row.RaiseEvent((ToolTipEventArgs)Activator.CreateInstance(typeof(ToolTipEventArgs),
                System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic,null,new object[]{true},null));
            var card=(Border)((ToolTip)row.ToolTip).Content;
            var normal=card.DesiredSize.Height/card.LayoutTransform.Value.M22;
            var expand=(Action<bool>)card.Tag;
            expand(true);FitTip(card,row);
            Pass(card.DesiredSize.Height/card.LayoutTransform.Value.M22>normal && card.Width==488 &&
                ItemIcon(101)!=null && ItemIcon(3671)!=null && ItemIcon(3665)!=null,
                "saved gear hover and Shift details show attribute, enchantment and augment icons");
            expand(false);FitTip(card,row);
            row.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));win.UpdateLayout();
            Pass(savedCopy==gear && LootSummary.Children[0] is Border && !El("LootSearch").IsVisible,"click keeps the selected saved copy open");
            Press("Back");Pass(savedCopy==null && savedView && Box("LootQuery").Text=="legendary","return to filtered saved copies");
            Press("Back");Pass(!savedView && lootTab==1 && before==active.Loot.Entries.Count,"saved gear stays separate from receipt history");
            Press("Back");win.Opacity=0;
        }
        public void SmokeTest(Application app,string file) {
            Func<string,string> line=message=>DateTime.Now.ToString("yy-MM-dd HH:mm:ss")+"\t"+message+"\r\n";
            File.WriteAllText(file,line("***** Logged In As Test. Server Local.")+
                line("[JSON:ParagonXP] {\"Skill\":\"Priest\", \"XP\":200001, \"OldLevel\":46, \"NewLevel\":46}")+
                line("[Status] You earned 200001 Prodigy XP in Priest.")+line("[Status] You earned 301 Prodigy XP in Endurance."));
            string reports=Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(file)),"Reports");
            Directory.CreateDirectory(reports);
            File.WriteAllText(Path.Combine(reports,"Character_Test_Local.json"),"{'Report':'CharacterSheet','Character':'Test','ServerName':'Local','Timestamp':'2026-12-24 19:00:00Z','Skills':{'Priest':{'Level':110,'BonusLevels':10},'Endurance':{'Level':113,'BonusLevels':13},'FireMagic':{'Level':107,'BonusLevels':7,'XpTowardNextLevel':0,'XpNeededForNextLevel':-1}}}".Replace('\'','"'));
            win.Left=-12000;win.Top=-12000;win.ShowActivated=false;win.ShowInTaskbar=false;win.Opacity=0;win.Topmost=false;
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(110)};
            var time=Stopwatch.StartNew();
            int phase=0;
            int checks=0,fetched=0,attempted=0;
            Overlay updateCopy=null;
            string opened=null;
            var testRelease=ReleaseInfo.Parse(@"{'tag_name':'v2.5','draft':false,'prerelease':false,'assets':[{'name':'GorgonProdigy-v2.5.exe',
                'size':1024,'state':'uploaded','digest':'sha256:HASH','browser_download_url':'https://github.com/FirstImpulse/GorgonProdigy/releases/download/v2.5/GorgonProdigy-v2.5.exe'}]}".Replace("HASH",new string('a',64)).Replace('\'','"'),ReleaseInfo.Installed);
            checkPublisher=()=>true;
            fetchUpdate=(release,token)=>{fetched++;return Task.FromResult(new byte[]{1});};
            installUpdate=(release,data)=>{attempted++;throw new IOException("simulated lock");};
            launchBrowser=url=>opened=url;
            queryRelease=()=>{checks++;return Task.FromResult(testRelease);};
            timer.Tick+=delegate{
                try {
                    if(time.Elapsed.TotalSeconds>14)throw new Exception("Dispatcher timeout phase "+phase);
                    if(loading || feed==null)return;
                    win.UpdateLayout();
                    if(phase==0) {
                        Pass(feed.Data.Awards==2 && bars.Count==2 && win.ActualWidth>320 && win.ActualHeight>185,"native window and initial multi-skill load");
                        Pass(Tx("TitleText").Text=="Test - Prodigy XP","title displays the active character");
                        Pass(((TextBlock)bars[1].Row.FindName("Levels")).Text=="110 [46]","standard row shows current level and bracketed Prodigy level");
                        OpenSkill(active.Skills["Endurance"]);win.Opacity=0;win.UpdateLayout();
                        Console.WriteLine("Endurance "+active.Levels("Endurance").Text+" / "+El("MissingRank").Visibility+" in "+El("Edit").Visibility);
                        Pass(El("MissingRank").IsVisible,"missing level opens independent manual entry");
                        Box("ManualRank").Text="13";Press("SaveRank");win.Opacity=0;
                        Pass(page==0 && ((TextBlock)bars[0].Row.FindName("Levels")).Text=="113 [13]" &&
                            active.Skills["Endurance"].Current==301 && !active.Skills["Endurance"].Synced,"manual level appears without recalibrating XP");
                        var first=bars[0].Row;
                        var rate=(TextBlock)first.FindName("Hourly");
                        var eta=(TextBlock)first.FindName("Eta");
                        Pass(rate.Text.EndsWith("XP/h") && rate.Text!="— XP/h" && eta.Text!="—","per-skill rates and token ETA visible");
                        RefreshRates(DateTime.Now.AddMinutes(16));
                        Pass(rate.Text=="0 XP/h" && eta.Text=="—","idle clock clears rates and ETA without another log line");
                        RefreshRates(DateTime.Now);
                        Pass(rate.Text!="0 XP/h" && eta.Text!="—","restore recent awards");
                        Pass(EtaText(0.1,false)=="1s" && EtaText(3660,false)=="1h 1m" && EtaText(90000,true)=="≤ 1d 1h","ETA rounding and upper bound labels");
                        bool real=hotkey;
                        if(!real){Console.WriteLine("Hotkey occupied. Simulating isolated lock command.");hotkey=true;}
                        Press("Lock");Pass(locked && (GetStyle(handle,-20)&0x20)!=0,"enable click-through");
                        bool handled=false;
                        Hook(handle,0x312,new IntPtr(keyId),IntPtr.Zero,ref handled);
                        Pass(!locked && (GetStyle(handle,-20)&0x20)==0 && handled,"unlock by hotkey message");hotkey=real;
                        double h=win.ActualHeight;Press("Compact");Pass(prefs.Compact && El("Footer").Visibility==Visibility.Collapsed &&
                            ((TextBlock)bars[1].Row.FindName("Levels")).Text=="110 [46]","compact mode preserves level pair");Press("Compact");
                        Press("All");
                        var button=(Button)bars.Single(b=>b.Skill.Name=="Priest").Row.FindName("Pin");
                        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Press("Pinned");Pass(bars.Count==1 && bars[0].Skill.Name=="Priest" && bars[0].Skill.Pref.Pinned,"star and filter a skill");
                        var s=bars[0].Skill;
                        OpenSkill(s);win.Opacity=0;Box("Balance").Text="250,000,000";Press("Sync");
                        Pass(page==1 && El("Validation").Visibility==Visibility.Visible,"reject out-of-range sync");
                        Box("Balance").Text="249,999,986";Press("Sync");win.Opacity=0;
                        Pass(s.Synced && s.Current==249999986 && page==0,"accept current XP");
                        PressShortcut("session");win.Opacity=0;
                        Pass(page==6 && El("SessionPanel").IsVisible && Tx("SessionTotal").Text=="200,302" &&
                            sessionLines.Count==2 && !Btn("OlderSession").IsEnabled && !Btn("NewerSession").IsEnabled,
                            "session includes unpinned skills and excludes manual XP");
                        Pass(F<Canvas>("SessionChart").Children.Count==2 && sessionLines[0].Gain.Name=="Priest" &&
                            sessionLines.All(r=>r.Slice.Data.GetArea()>0),"doughnut has a visible slice per earning skill");
                        var firstGain=sessionLines[0];
                        firstGain.Slice.RaiseEvent(new System.Windows.Input.MouseEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0){
                            RoutedEvent=System.Windows.Input.Mouse.MouseEnterEvent});
                        Pass(Tx("SessionCenterNote").Text=="OF XP" && firstGain.Slice.Opacity==1 && sessionLines[1].Slice.Opacity<1,
                            "chart hover links a skill with its share of XP");
                        Press("OrderName");
                        Pass(sessionLines[0].Gain.Name=="Endurance" && Tx("SessionTotal").Text=="200,302","sort by name preserves session XP");
                        File.AppendAllText(file,line("[JSON:ParagonXP] {\"Skill\":\"Priest\", \"XP\":24, \"OldLevel\":46, \"NewLevel\":47}")+
                            line("[Status] You earned 24 Prodigy XP in Priest and gained a Prodigy Token."));
                        phase++;return;
                    }
                    if(phase==1){
                        if(feed.Data.Awards<3)return;
                        Press("OrderTokens");
                        Pass(sessionLines[0].Gain.Name=="Priest" && Tx("SessionTotal").Text=="200,326" &&
                            Tx("SessionTokens").Text=="1 token","live panel updates XP and tokens through a rollover");
                        Press("OrderXP");Press("Back");win.Opacity=0;
                        Pass(bars.Count==1 && bars[0].Skill.Current==10 && bars[0].Skill.Synced,"live tail and token rollover");
                        Pass(((TextBlock)bars[0].Row.FindName("Levels")).Text=="110 [47]","live token changes the bracketed number once");
                        Press("Gear");win.Opacity=0;
                        Pass(Tx("TitleText").Text=="Test - Prodigy XP" && El("TargetAlpha").IsVisible &&
                            !El("CheckNow").IsVisible && !El("PathBox").IsVisible,"Settings opens on Display under the character name");
                        SelectSettings("Tracking");
                        Press("Rate60");Press("Cancel");win.Opacity=0;
                        Pass(prefs.RateMinutes==15,"cancel leaves rate window unchanged");
                        Press("Gear");win.Opacity=0;SelectSettings("Tracking");Press("Rate5");
                        F<Slider>("Scale").Value=110;F<Slider>("Rows").Value=5;F<Slider>("Limit").Value=6;
                        Press("Save");win.Opacity=0;
                        Pass(prefs.Scale==110 && prefs.Rows==5 && prefs.Recent==6 && prefs.RateMinutes==5 && page==0,"settings and rate window apply");
                        Press("Gear");win.Opacity=0;SelectSettings("Logs");
                        File.AppendAllText(file,line("******** Logged In As Alt. Server Local.")+line("[Status] You earned 100 Prodigy XP in Bard."));
                        phase++;return;
                    }
                    if(phase==2){
                        if(feed.Data.Awards<4)return;
                        Pass(bars.Count==1 && bars[0].Skill.Name=="Bard" && active.Name=="Alt" && mode==0,"automatic character switch");
                        Pass(Tx("TitleText").Text=="Alt - Prodigy XP" && El("PathBox").IsVisible &&
                            !Tx("SheetStatus").Text.Contains("Test  ·"),"title and sheet follow a character switch with Logs open");
                        Press("Cancel");win.Opacity=0;
                        File.AppendAllText(file,line("******** Logged In As Test. Server Local.")+line("[Status] You earned 119 Prodigy XP in Priest."));
                        phase++;return;
                    }
                    if(phase==3) {
                        if(feed.Data.Awards<5)return;
                        Pass(bars.Count==1 && mode==1 && bars[0].Skill.Current==129,"restore previous pinned character");
                        Pass(Tx("TitleText").Text=="Test - Prodigy XP","title returns to the first character");
                        PressShortcut("session");win.Opacity=0;
                        Pass(Tx("SessionTotal").Text=="119" && sessionLines.Count==1 && sessionLines[0].Slice.Data.GetArea()>6000,
                            "one skill draws a full ring for this login");
                        Press("OlderSession");
                        Pass(Tx("SessionTotal").Text=="200,326" && Tx("SessionElapsed").Text=="—" &&
                            El("LatestSession").IsVisible && El("SessionNotice").IsVisible,"previous login keeps XP without inventing an end time");
                        Press("NewerSession");Press("OlderSession");Press("LatestSession");
                        Pass(historyIndex==0 && Tx("SessionTotal").Text=="119","next login and Latest return to this session");
                        Press("Back");win.Opacity=0;
                        Pass(mode==1 && bars.Count==1,"session panel returns to the existing skill filter");
                        feed.Data.Parse("[Status] You earned 50 XP in Fire Magic.",20001,DateTime.Now.ToString("yy-MM-dd HH:mm:ss",US));
                        Refresh();Press("RegularTab");Press("All");
                        Pass(active.Regular.Earned["Fire Magic"].Total>0 && !earningLabels.ContainsKey(active.Regular.Earned["Fire Magic"]) &&
                            !categorySource.Contains("Fire Magic"),"a capped skill with earlier regular gains stays out of Skill XP and its filters");
                        Press("ProdigyTab");Press("All");
                        var fire=bars.Single(b=>b.Skill.Name=="Fire Magic");
                        Pass(((TextBlock)fire.Row.FindName("Percent")).Text=="Sync XP" && !fire.Skill.Synced,
                            "Prodigy All offers sync instead of showing an invented zero balance");
                        Press("AddSkill");
                        Pass(page==3 && F<UniformGrid>("Candidates").Children.Count==1,"zone sheet offers capped skills");
                        ((Button)F<UniformGrid>("Candidates").Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Box("Balance").Text="1,321";Press("Sync");win.Opacity=0;
                        Pass(mode==1 && bars.Count==2 && active.Skills["Fire Magic"].Current==1321,"sync and pin before gaining XP");
                        Press("Gear");win.Opacity=0;Box("ShowPercent").Text="100";Press("Save");
                        Pass(page==2 && El("ShowPercent").IsVisible && prefs.ShowAtTenths==900,"invalid threshold returns to Tracking");
                        Box("ShowPercent").Text="90.5";Press("Cancel");win.Opacity=0;
                        Pass(prefs.ShowAtTenths==900,"cancel keeps auto-show unchanged");
                        Press("Gear");win.Opacity=0;Box("ShowPercent").Text="90.5";F<Slider>("Rows").Value=1;Press("Save");win.Opacity=0;
                        Pass(prefs.ActiveThreshold==905 && Btn("Matches").Content.ToString()=="90.5%+","settings change the threshold tab");
                        Press("Matches");
                        Pass(bars.Count==0 && mode==3 && Tx("Empty").Text.Contains("90.5%"),"threshold-only waiting view");
                        Press("Pinned");
                        F<ScrollViewer>("Scroll").ScrollToBottom();win.UpdateLayout();
                        File.AppendAllText(file,line("[Status] You earned 225948 Prodigy XP in Endurance."));
                        phase++;return;
                    }
                    if(phase==4) {
                        if(feed.Data.Awards<6)return;
                        Pass(bars.Count==2 && F<ScrollViewer>("Scroll").VerticalOffset>0,"no scroll change one XP below cutoff");
                        File.AppendAllText(file,line("[Status] You earned 1 Prodigy XP in Endurance."));
                        phase++;return;
                    }
                    if(phase==5) {
                        if(feed.Data.Awards<7)return;
                        Pass(bars.Count==2 && sideBars.Count==1 && sideBars[0].Skill.Name=="Endurance" && !sideBars[0].Skill.Pref.Pinned &&
                            ((FrameworkElement)sideBars[0].Row.FindName("Acknowledge")).IsVisible && El("AlertDot").IsVisible &&
                            El("ThresholdColumn").IsVisible && F<ScrollViewer>("Scroll").VerticalOffset>0,
                            "crossing opens a red alert in a separate column without disturbing Pinned");
                        ((Button)sideBars[0].Row.FindName("Pin")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));win.UpdateLayout();
                        Pass(bars.Count==2 && sideBars.Count==1 && sideBars[0].Skill.Pref.Pinned,"starred skill remains in its own column");
                        Press("Matches");Pass(bars.Count==1 && bars[0].Skill.Current==226250,"only matching skills in percentage tab");
                        Pass(El("AlertDot").IsVisible && El("ReadAll").IsVisible,"viewing the threshold tab does not silently acknowledge");
                        ((Button)bars[0].Row.FindName("Acknowledge")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));win.UpdateLayout();
                        Pass(!bars[0].Skill.Unread && El("AlertDot").IsVisible && Tx("PastAlerts").Text.Contains("Priest"),
                            "a single dot clears only its own alert, leaving the earlier Priest crossing unread");
                        Press("ReadAll");
                        Pass(!El("AlertDot").IsVisible && !El("AlertTools").IsVisible,"acknowledge all clears remaining notices");
                        Press("Pinned");
                        Pass(!El("ReadColumn").IsVisible && sideBars.Count==1 && bars.Count==2,"acknowledgment preserves the separate column");
                        Press("Matches");
                        Press("Compact");win.Opacity=0;
                        File.AppendAllText(file,line("[Status] You earned 23751 Prodigy XP in Endurance and gained a Prodigy Token."));
                        phase++;return;
                    }
                    if(phase==6) {
                        if(feed.Data.Awards<8)return;
                        Pass(bars.Count==0 && active.Skills["Endurance"].Current==1 && mode==3,"automatic removal after rollover in compact mode");
                        Press("Pinned");Pass(bars.Count==3 && sideBars.Count==0 && !El("ThresholdColumn").IsVisible,"star returns to Pinned after token");
                        Press("Matches");
                        Press("Gear");win.Opacity=0;F<CheckBox>("AutoShow").IsChecked=false;Press("Save");win.Opacity=0;
                        Pass(mode==1 && bars.Count==3 && El("T3").Visibility==Visibility.Collapsed,"turning off auto-show returns to existing pins");
                        VerifyCombat();
                        VerifyFloatingTarget();
                        VerifyInterface();
                        VerifyOpacity();
                        Press("Gear");win.Opacity=0;SelectSettings("Updates");F<CheckBox>("AutoUpdateCheck").IsChecked=false;Press("Save");win.Opacity=0;
                        CheckOnStartup();
                        Pass(!checking && checks==0 && !prefs.CheckUpdatesAtStartup,"opt-out prevents startup checks");
                        Press("Gear");win.Opacity=0;SelectSettings("Updates");F<CheckBox>("AutoUpdateCheck").IsChecked=true;Press("Save");win.Opacity=0;
                        CheckOnStartup();CheckOnStartup();
                        Pass(checking && !Btn("CheckNow").IsEnabled && opened==null,"startup returns while the request runs without opening a browser");
                        phase++;return;
                    }
                    if(phase==7){
                        if(checking)return;
                        Pass(checks==1 && El("UpdateBanner").IsVisible && Tx("UpdateTitle").Text=="v2.5 available" && opened==null,
                            "one startup request displays a nonmodal update banner");
                        Press("UpdateLater");Refresh();CheckOnStartup();
                        Pass(!El("UpdateBanner").IsVisible && !checking && opened==null,"Later dismisses the notice for this launch");
                        Press("Gear");win.Opacity=0;
                        Pass(El("UpdateDot").IsVisible,"Updates tab flags a pending release");
                        SelectSettings("Updates");
                        Pass(El("GetRelease").IsVisible && Tx("InstalledVersion").Text=="Gorgon Prodigy "+ReleaseInfo.Label(ReleaseInfo.Installed),
                            "settings retain the installed version and dismissed download");
                        Pass(Tx("InstalledFile").Text==Path.GetFileName(UpdateInstaller.Executable) &&
                            Tx("UpdateStatus").Text.Contains("GorgonProdigy-v2.5.exe") && !El("RenameWarning").IsVisible,
                            "update settings identify the current file and the new versioned name");
                        Press("ReleasePage");Pass(opened==testRelease.Page,"release notes target the matching GitHub tag");
                        opened=null;Press("GetRelease");Press("GetRelease");
                        Pass(downloading!=null && !Btn("GetRelease").IsEnabled && opened==null,"settings start a single in-app download");
                        phase++;return;
                    }
                    if(phase==8){
                        if(downloading!=null)return;
                        win.Opacity=0;
                        Pass(fetched==1 && attempted==1 && opened==null && win.IsEnabled && Btn("GetRelease").IsEnabled &&
                            Tx("UpdateStatus").Text.Contains("Couldn’t replace"),"failed replacement restores controls and offers a retry");
                        Press("CheckNow");phase++;return;
                    }
                    if(phase==9){
                        if(checking)return;
                        Press("Cancel");win.Opacity=0;
                        Pass(checks==2 && El("UpdateBanner").IsVisible,"manual check can bring back a dismissed notice");
                        fetchUpdate=(release,token)=>{fetched++;throw new InvalidDataException();};
                        Press("UpdateNow");
                        phase++;return;
                    }
                    if(phase==10){
                        if(downloading!=null)return;
                        win.Opacity=0;
                        Pass(fetched==2 && attempted==1 && opened==null && page==2 && Tx("UpdateStatus").Text.Contains("verification"),
                            "banner reports an invalid download and skips installation");
                        Press("Cancel");win.Opacity=0;
                        DisplayRelease(ReleaseInfo.Parse("{\"tag_name\":\"v2.1\",\"draft\":false,\"prerelease\":false}",ReleaseInfo.Installed));
                        Press("UpdateNow");
                        Pass(opened==latest.Page && fetched==2 && attempted==1,"unverifiable releases open only the GitHub page");
                        opened=null;
                        DisplayRelease(ReleaseInfo.Parse("{\"tag_name\":\"v1.0\",\"draft\":false,\"prerelease\":false}",ReleaseInfo.Installed));
                        Pass(!El("UpdateBanner").IsVisible && El("GetRelease").Visibility==Visibility.Collapsed,"older releases never show a download");
                        queryRelease=()=>{throw new IOException("offline");};
                        Press("Gear");win.Opacity=0;SelectSettings("Updates");Press("CheckNow");phase++;return;
                    }
                    if(phase==11){
                        if(checking)return;
                        Pass(Tx("UpdateStatus").Text.Contains("Couldn’t") && Btn("CheckNow").IsEnabled && opened==null,"offline checks offer retry and never open a browser");
                        Press("Cancel");win.Opacity=0;
                        Pass(El("Dashboard").IsVisible && bars.Count==3 && !El("UpdateBanner").IsVisible,"offline tracking remains available");
                        VerifySessionHistory();
                        VerifyRunPanels();
                        VerifyBasic();
                        VerifyFarm();
                        VerifyLoot();
                        updateCopy=new Overlay(new Settings{Folder=prefs.Folder,OnTop=false},true);
                        updateCopy.win.Left=-12000;updateCopy.win.Top=-12000;updateCopy.win.Opacity=0;
                        updateCopy.win.ShowActivated=false;updateCopy.win.ShowInTaskbar=false;
                        updateCopy.win.Show();
                        updateCopy.VerifyInactive();
                        updateCopy.fetchUpdate=(release,token)=>Task.FromResult(new byte[]{1});
                        updateCopy.installUpdate=(release,data)=>{attempted++;};
                        updateCopy.launchBrowser=url=>opened=url;
                        updateCopy.DisplayRelease(testRelease);
                        updateCopy.Press("UpdateNow");
                        Pass(opened==testRelease.Page && !updateCopy.closed && updateCopy.downloading==null &&
                            updateCopy.El("GetRelease").Visibility==Visibility.Collapsed,"unsigned installs can only view release notes");
                        opened=null;
                        updateCopy.DisplayRelease(ReleaseInfo.Parse("{\"tag_name\":\"v1.25\",\"draft\":false,\"prerelease\":false}",new Version(1,24)));
                        updateCopy.Press("UpdateNow");updateCopy.Press("ReleasePage");
                        Pass(opened==null && updateCopy.downloading==null && updateCopy.El("UpdateBanner").Visibility==Visibility.Collapsed,
                            "withheld update has no download or browser action");
                        updateCopy.publisherReady=true;
                        updateCopy.DisplayRelease(testRelease);
                        updateCopy.Press("UpdateNow");
                        phase++;return;
                    }
                    if(phase==12){
                        if(updateCopy.downloading!=null)return;
                        Pass(attempted==2 && updateCopy.closed && !updateCopy.confirmingExit,
                            "successful update closes the old tracker without a confirmation");
                        Press("Exit");
                        Pass(!closed && confirmingExit && win.IsVisible,"second X asks again");
                        Btn("ConfirmExit").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Pass(closed && !win.IsVisible && !ticker.IsEnabled && !floatWin.IsVisible && !combatWin.IsVisible,
                            "Close tracker shuts down tracking and its floating windows");
                        Console.WriteLine("All window checks passed.");
                        timer.Stop();app.Shutdown(0);
                    }
                }catch(Exception ex){Console.Error.WriteLine(ex);timer.Stop();if(!closed)win.Close();app.Shutdown(1);}
            };
            timer.Start();Environment.ExitCode=app.Run(Start());
        }
    }
    static class Smoke {
        [STAThread] public static void Main(string[] args) {
            string path=Path.Combine(args[0],Guid.NewGuid().ToString(),"ChatLogs");
            Directory.CreateDirectory(path);
            var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            var v=new Overlay(new Settings{Folder=path,OnTop=false,TargetAlpha=64,CombatAlpha=78},true);
            v.SmokeTest(app,Path.Combine(path,"Chat-26-12-25.log"));
        }
    }
}
