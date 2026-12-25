using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Diagnostics;
using System.Threading.Tasks;
namespace GorgonProdigy {
    public sealed partial class Overlay {
        static void Pass(bool ok,string label){if(!ok)throw new Exception(label);Console.WriteLine("PASS "+label);}
        void Press(string name){Btn(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));win.UpdateLayout();}
        void VerifyCombat(){
            var clock=feed.Data.Clock;
            long now=DateTime.Now.Ticks/TimeSpan.TicksPerSecond;
            clock.Use(CombatAbility.FromId("FirstAid7"),now-14,true);
            clock.Use(CombatAbility.FromId("CorruptHate11"),now-6,true);
            EnsureCombat();combatWin.Opacity=0;combatWin.Left=-12000;combatWin.Top=-12000;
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
            Press("Gear");Press("SettingsBuffs");win.Opacity=0;
            Pass(page==5 && !prefs.BuffEnabled && El("BuffOptions").IsVisible,"buff controls start off and appear in Settings");
            Press("BuffDone");win.Opacity=0;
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
            string opened=null;
            var testRelease=ReleaseInfo.Parse(@"{'tag_name':'v2.5','draft':false,'prerelease':false,'assets':[{'name':'GorgonProdigy-v2.5.exe',
                'size':1024,'state':'uploaded','digest':'sha256:HASH','browser_download_url':'https://github.com/FirstImpulse/GorgonProdigy/releases/download/v2.5/GorgonProdigy-v2.5.exe'}]}".Replace("HASH",new string('a',64)).Replace('\'','"'),ReleaseInfo.Installed);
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
                        var button=(Button)bars[1].Row.FindName("Pin");
                        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Press("Pinned");Pass(bars.Count==1 && bars[0].Skill.Name=="Priest" && bars[0].Skill.Pref.Pinned,"star and filter a skill");
                        var s=bars[0].Skill;
                        OpenSkill(s);win.Opacity=0;Box("Balance").Text="250,000,000";Press("Sync");
                        Pass(page==1 && El("Validation").Visibility==Visibility.Visible,"reject out-of-range sync");
                        Box("Balance").Text="249,999,986";Press("Sync");win.Opacity=0;
                        Pass(s.Synced && s.Current==249999986 && page==0,"accept current XP");
                        File.AppendAllText(file,line("[JSON:ParagonXP] {\"Skill\":\"Priest\", \"XP\":24, \"OldLevel\":46, \"NewLevel\":47}")+
                            line("[Status] You earned 24 Prodigy XP in Priest and gained a Prodigy Token."));
                        phase++;return;
                    }
                    if(phase==1){
                        if(feed.Data.Awards<3)return;
                        Pass(bars.Count==1 && bars[0].Skill.Current==10 && bars[0].Skill.Synced,"live tail and token rollover");
                        Pass(((TextBlock)bars[0].Row.FindName("Levels")).Text=="110 [47]","live token changes the bracketed number once");
                        Press("Gear");win.Opacity=0;
                        Press("Rate60");Press("Cancel");win.Opacity=0;
                        Pass(prefs.RateMinutes==15,"cancel leaves rate window unchanged");
                        Press("Gear");win.Opacity=0;Press("Rate5");
                        F<Slider>("Scale").Value=110;F<Slider>("Rows").Value=5;F<Slider>("Limit").Value=6;
                        Press("Save");win.Opacity=0;
                        Pass(prefs.Scale==110 && prefs.Rows==5 && prefs.Recent==6 && prefs.RateMinutes==5 && page==0,"settings and rate window apply");
                        File.AppendAllText(file,line("******** Logged In As Alt. Server Local.")+line("[Status] You earned 100 Prodigy XP in Bard."));
                        phase++;return;
                    }
                    if(phase==2){
                        if(feed.Data.Awards<4)return;
                        Pass(bars.Count==1 && bars[0].Skill.Name=="Bard" && active.Name=="Alt" && mode==0,"automatic character switch");
                        File.AppendAllText(file,line("******** Logged In As Test. Server Local.")+line("[Status] You earned 119 Prodigy XP in Priest."));
                        phase++;return;
                    }
                    if(phase==3) {
                        if(feed.Data.Awards<5)return;
                        Pass(bars.Count==1 && mode==1 && bars[0].Skill.Current==129,"restore previous pinned character");
                        Press("All");Press("FromSheet");
                        Pass(page==3 && F<StackPanel>("Candidates").Children.Count==1,"zone sheet offers capped skills");
                        ((Button)F<StackPanel>("Candidates").Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Box("Balance").Text="1,321";Press("Sync");win.Opacity=0;
                        Pass(mode==1 && bars.Count==2 && active.Skills["Fire Magic"].Current==1321,"sync and pin before gaining XP");
                        Press("Gear");win.Opacity=0;Box("ShowPercent").Text="100";Press("Save");
                        Pass(page==2 && prefs.ShowAtTenths==900,"reject unreachable 100% threshold");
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
                        Press("Gear");win.Opacity=0;F<CheckBox>("AutoUpdateCheck").IsChecked=false;Press("Save");win.Opacity=0;
                        CheckOnStartup();
                        Pass(!checking && checks==0 && !prefs.CheckUpdatesAtStartup,"opt-out prevents startup checks");
                        Press("Gear");win.Opacity=0;F<CheckBox>("AutoUpdateCheck").IsChecked=true;Press("Save");win.Opacity=0;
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
                        Pass(El("GetRelease").IsVisible && Tx("InstalledVersion").Text=="Gorgon Prodigy "+ReleaseInfo.Label(ReleaseInfo.Installed),
                            "settings retain the installed version and dismissed download");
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
                        Press("Gear");win.Opacity=0;Press("CheckNow");phase++;return;
                    }
                    if(phase==11){
                        if(checking)return;
                        Pass(Tx("UpdateStatus").Text.Contains("Couldn’t") && Btn("CheckNow").IsEnabled && opened==null,"offline checks offer retry and never open a browser");
                        Press("Cancel");win.Opacity=0;
                        Pass(El("Dashboard").IsVisible && bars.Count==3 && !El("UpdateBanner").IsVisible,"offline tracking remains available");
                        Console.WriteLine("All window checks passed.");
                        timer.Stop();win.Close();app.Shutdown(0);
                    }
                }catch(Exception ex){Console.Error.WriteLine(ex);timer.Stop();win.Close();app.Shutdown(1);}
            };
            timer.Start();Environment.ExitCode=app.Run(Start());
        }
    }
    static class Smoke {
        [STAThread] public static void Main(string[] args) {
            string path=Path.Combine(args[0],Guid.NewGuid().ToString(),"ChatLogs");
            Directory.CreateDirectory(path);
            var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            var v=new Overlay(new Settings{Folder=path,OnTop=false},true);
            v.SmokeTest(app,Path.Combine(path,"Chat-26-12-25.log"));
        }
    }
}
