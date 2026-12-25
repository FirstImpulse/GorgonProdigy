using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Diagnostics;
namespace GorgonProdigy {
    public sealed partial class Overlay {
        static void Pass(bool ok,string label){if(!ok)throw new Exception(label);Console.WriteLine("PASS "+label);}
        void Press(string name){Btn(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));win.UpdateLayout();}
        public void SmokeTest(Application app,string file) {
            Func<string,string> line=message=>DateTime.Now.ToString("yy-MM-dd HH:mm:ss")+"\t"+message+"\r\n";
            File.WriteAllText(file,line("***** Logged In As Test. Server Local.")+line("[Status] You earned 200001 Prodigy XP in Priest.")+line("[Status] You earned 301 Prodigy XP in Endurance."));
            string reports=Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(file)),"Reports");
            Directory.CreateDirectory(reports);
            File.WriteAllText(Path.Combine(reports,"Character_Test_Local.json"),"{'Report':'CharacterSheet','Character':'Test','ServerName':'Local','Timestamp':'2026-12-24 19:00:00Z','Skills':{'FireMagic':{'Level':107,'BonusLevels':7,'XpTowardNextLevel':0,'XpNeededForNextLevel':-1}}}".Replace('\'','"'));
            win.Left=-12000;win.Top=-12000;win.ShowActivated=false;win.ShowInTaskbar=false;win.Opacity=0;win.Topmost=false;
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(110)};
            var time=Stopwatch.StartNew();
            int phase=0;
            timer.Tick+=delegate{
                try {
                    if(time.Elapsed.TotalSeconds>14)throw new Exception("Dispatcher timeout phase "+phase);
                    if(loading || feed==null)return;
                    win.UpdateLayout();
                    if(phase==0) {
                        Pass(feed.Data.Awards==2 && bars.Count==2 && win.ActualWidth>320 && win.ActualHeight>185,"native window and initial multi-skill load");
                        bool real=hotkey;
                        if(!real){Console.WriteLine("Hotkey occupied. Simulating isolated lock command.");hotkey=true;}
                        Press("Lock");Pass(locked && (GetStyle(handle,-20)&0x20)!=0,"enable click-through");
                        bool handled=false;
                        Hook(handle,0x312,new IntPtr(keyId),IntPtr.Zero,ref handled);
                        Pass(!locked && (GetStyle(handle,-20)&0x20)==0 && handled,"unlock by hotkey message");hotkey=real;
                        double h=win.ActualHeight;Press("Compact");Pass(prefs.Compact && El("Footer").Visibility==Visibility.Collapsed,"compact mode");Press("Compact");
                        Press("All");
                        var button=(Button)bars[1].Row.FindName("Pin");
                        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        Press("Pinned");Pass(bars.Count==1 && bars[0].Skill.Name=="Priest" && bars[0].Skill.Pref.Pinned,"star and filter a skill");
                        var s=bars[0].Skill;
                        OpenSkill(s);win.Opacity=0;Box("Balance").Text="250,000,000";Press("Sync");
                        Pass(page==1 && El("Validation").Visibility==Visibility.Visible,"reject out-of-range sync");
                        Box("Balance").Text="249,999,986";Press("Sync");win.Opacity=0;
                        Pass(s.Synced && s.Current==249999986 && page==0,"accept current XP");
                        File.AppendAllText(file,line("[Status] You earned 24 Prodigy XP in Priest and gained a Prodigy Token."));
                        phase++;return;
                    }
                    if(phase==1){
                        if(feed.Data.Awards<3)return;
                        Pass(bars.Count==1 && bars[0].Skill.Current==10 && bars[0].Skill.Synced,"live tail and token rollover");
                        Press("Gear");win.Opacity=0;
                        F<Slider>("Scale").Value=110;F<Slider>("Rows").Value=5;F<Slider>("Limit").Value=6;
                        Press("Save");win.Opacity=0;
                        Pass(prefs.Scale==110 && prefs.Rows==5 && prefs.Recent==6 && page==0,"settings apply");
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
