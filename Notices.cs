using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Forms=System.Windows.Forms;

namespace GorgonProdigy {
    internal sealed class ReminderClock {
        readonly Dictionary<string,long> seen=new Dictionary<string,long>();
        long previous;
        internal void Clear(){seen.Clear();previous=0;}
        internal static bool Watches(Settings opt,string skill){
            return opt.ReminderSkills.Count==0 || opt.ReminderSkills.Contains(skill);
        }
        internal int Check(Settings opt,List<CombatActivity> rows,long now){
            int cue=0;
            foreach(var row in rows){
                if(row.Used==0 || !Watches(opt,row.Skill))continue;
                long prior;
                if(seen.TryGetValue(row.Skill,out prior) && prior==row.Used && now>previous && now-previous<=3){
                    int left=row.Remaining(now);
                    if(opt.WarnTen && left>5 && left<=10 && row.Remaining(previous)>10 && cue==0)cue=10;
                    if(opt.WarnFive && left>0 && left<=5 && row.Remaining(previous)>5)cue=5;
                }
                seen[row.Skill]=row.Used;
            }
            previous=now;return cue;
        }
    }
    public sealed partial class Overlay {
        readonly ReminderClock reminders=new ReminderClock();
        readonly HashSet<string> watches=new HashSet<string>();
        readonly List<string> floating=new List<string>();
        bool editingReminders;
        int corner;
        Window noticeWin;
        Border noticeFrame;
        TextBlock noticeHead,noticeText;
        Character noticeOwner;
        DateTime noticeEnd,recordAfter;
        bool demoNotice;
        string headline;
        void SetupReminders(){
            SetupSlider("NoticeAlpha","%");SetupSlider("NoticeSeconds","s");
            On("OpenAlerts",()=>ShowReminders(true));On("AlertsBack",()=>ShowReminders(false));
            On("PickTimers",()=>{Vis("TimerChoices",!El("TimerChoices").IsVisible);TimerChoices();});
            On("TestNotice",()=>PresentNotice("Prodigy token earned","Priest  110 [48]   ·   +1 token",true));
            for(int i=0;i<4;i++){int n=i;On("Corner"+i,()=>PickCorner(n));}
        }
        void PickCorner(int chosenCorner){
            corner=chosenCorner;
            for(int i=0;i<4;i++)ChooseButton("Corner"+i,i==corner);
        }
        void TimerChoices(){
            Btn("PickTimers").Content=watches.Count==0?"All timer skills   ▾":watches.Count+" selected   ▾";
            var panel=F<WrapPanel>("TimerChoices");panel.Children.Clear();
            if(panel.Visibility!=Visibility.Visible)return;
            panel.Children.Add(Chip("All",watches.Count==0,()=>{watches.Clear();TimerChoices();}));
            foreach(var name in Hunt.ProdigySkills.Where(CombatAbility.HasSkill).OrderBy(x=>x)){
                panel.Children.Add(Chip(name,watches.Contains(name),()=>{
                    if(!watches.Add(name))watches.Remove(name);TimerChoices();
                }));
            }
        }
        void ShowReminders(bool show){
            editingReminders=show;Vis("AlertSettings",show);Vis("SettingsTabs",!show);
            if(!show && demoNotice)ClearFloating();
            if(page==2){Tx("Subtitle").Text=show?"Alerts & reminders":"Settings";F<ScrollViewer>("Secondary").ScrollToTop();}
            if(show)PickCorner(corner);
        }
        bool Checked(string id){return F<CheckBox>(id).IsChecked==true;}
        void LoadReminders(){
            ShowReminders(false);PickCorner(prefs.NoticeCorner);
            F<Slider>("NoticeSeconds").Value=prefs.NoticeSeconds;F<Slider>("NoticeAlpha").Value=prefs.NoticeAlpha;
            F<CheckBox>("FloatTokens").IsChecked=prefs.FloatTokens;F<CheckBox>("FloatGoals").IsChecked=prefs.FloatGoals;
            F<CheckBox>("FloatBest").IsChecked=prefs.FloatBest;F<CheckBox>("EventSound").IsChecked=prefs.EventSound;
            F<CheckBox>("WarnTen").IsChecked=prefs.WarnTen;F<CheckBox>("WarnFive").IsChecked=prefs.WarnFive;
            F<CheckBox>("PulseTimer").IsChecked=prefs.PulseTimer;F<CheckBox>("ShowExpired").IsChecked=prefs.ShowExpired;
            watches.Clear();watches.UnionWith(prefs.ReminderSkills);Vis("TimerChoices",false);TimerChoices();
        }
        void SaveReminders(){
            prefs.NoticeCorner=corner;
            prefs.NoticeSeconds=(int)F<Slider>("NoticeSeconds").Value;
            prefs.NoticeAlpha=(int)F<Slider>("NoticeAlpha").Value;
            prefs.FloatTokens=Checked("FloatTokens");prefs.FloatBest=Checked("FloatBest");
            prefs.FloatGoals=Checked("FloatGoals");prefs.EventSound=Checked("EventSound");
            prefs.WarnTen=Checked("WarnTen");prefs.WarnFive=Checked("WarnFive");
            prefs.PulseTimer=Checked("PulseTimer");prefs.ShowExpired=Checked("ShowExpired");
            prefs.ReminderSkills=watches.OrderBy(x=>x).ToList();
            combatSecond=-1;reminders.Clear();
        }
        void ClearFloating(){
            floating.Clear();adventureNotice=false;noticeOwner=null;headline=null;demoNotice=false;
            if(noticeWin!=null)noticeWin.Hide();
        }
        bool LiveNotice(Character ch,long at){
            long age=SecondsAt(DateTime.Now)-at;
            if(allHidden || age< -2 || age>15 || ch==null)return false;
            if(noticeOwner!=ch){ClearFloating();noticeOwner=ch;}
            return true;
        }
        void FloatToken(Character owner,string name,long at){
            Skill skill;
            if(!owner.Skills.TryGetValue(name,out skill))return;
            bool goal=skill.Pref.GoalTokens>0 && skill.GoalEarned==skill.Pref.GoalTokens && prefs.FloatGoals;
            if((!goal && !prefs.FloatTokens) || !LiveNotice(owner,at))return;
            string levels=owner.Levels(name).Text;
            string who=name+(levels=="— [—]"?"":"  "+levels);
            if(goal)QueueNotice("Goal reached",who+"   ·   "+TokenCount(skill.GoalDone));
            else QueueNotice("Prodigy token earned",who+"   ·   +1 token");
        }
        void BestArrived(Character owner,int kind,long when){
            if(kind==2 && owner==active && DateTime.Now>=customBestAfter && LiveNotice(owner,when)){
                FireRule(6,RateText(owner.Combined.BestFive*12,false));
                customBestAfter=DateTime.Now.AddMinutes(1);
            }
            if(!prefs.FloatBest || kind!=prefs.XpMode || DateTime.Now<recordAfter || !LiveNotice(owner,when))return;
            QueueNotice("New personal best",units[kind]+"   ·   "+RateText(owner.Views[kind].BestFive*12,false));
            recordAfter=DateTime.Now.AddMinutes(1);
        }
        void QueueNotice(string title,string body){
            headline=headline==null || headline==title?title:"Tracker updates";
            floating.Add(body);
        }
        void TickFloating(DateTime now){
            if(active!=null && feed!=null && feed.Data.Online && !feed.NeedReload){
                long time=SecondsAt(now);
                foreach(var view in active.Views){
                    var run=view.Sessions.FirstOrDefault();
                    if(run!=null && run.Live && run.FirstFive(view,time) && time-run.Start<=302)BestArrived(active,view.Mode,time);
                }
            }
            if(!demoNotice && noticeOwner!=null && (noticeOwner!=active || feed==null || (!feed.Data.Online && !adventureNotice) || feed.NeedReload || allHidden)){
                ClearFloating();return;
            }
            if(floating.Count>0 && now>=customUntil){
                PresentNotice(headline,String.Join("\n",floating.Take(5))+(floating.Count>5?"\n+"+(floating.Count-5)+" more":""),false);
                floating.Clear();headline=null;
                if(prefs.EventSound && !testing && !(prefs.TokenSound && tokenOwner!=null))Chime(false);
            }
            if(noticeWin!=null && noticeWin.IsVisible && now>=noticeEnd)ClearFloating();
        }
        void Chime(bool urgent){
            if(testing || allHidden)return;
            try{(urgent?System.Media.SystemSounds.Exclamation:System.Media.SystemSounds.Asterisk).Play();}
            catch(InvalidOperationException){}
        }
        void BuildNotice(){
            if(noticeWin!=null)return;
            noticeHead=Note("",gold,17,true);
            noticeText=Note("",green,13,true);
            noticeText.TextWrapping=TextWrapping.Wrap;noticeText.Margin=new Thickness(0,4,0,0);
            var stack=new StackPanel();stack.Children.Add(noticeHead);stack.Children.Add(noticeText);
            var emblem=Note("✦",gold,26);emblem.Margin=new Thickness(0,0,13,0);
            var dock=new DockPanel();dock.Children.Add(emblem);dock.Children.Add(stack);
            noticeFrame=new Border{Width=316,BorderThickness=new Thickness(2),Padding=new Thickness(15,11,15,12),Child=dock,IsHitTestVisible=false};
            noticeWin=new Window{Title="Gorgon alerts",WindowStyle=WindowStyle.None,AllowsTransparency=true,ShowActivated=false,
                ShowInTaskbar=false,Background=Brushes.Transparent,Topmost=true,ResizeMode=ResizeMode.NoResize,
                SizeToContent=SizeToContent.WidthAndHeight,WindowStartupLocation=WindowStartupLocation.Manual,Content=noticeFrame};
            noticeWin.SourceInitialized+=delegate{
                var h=new WindowInteropHelper(noticeWin).Handle;
                PutStyle(h,-20,GetStyle(h,-20)|0x080000A0);
            };
        }
        void StyleNotice(string title,string detail){
            BuildNotice();ApplyFloatingStyle(noticeFrame);
            noticeHead.Foreground=gold;noticeHead.FontFamily=gorgon?serif:sans;noticeHead.Text=title;noticeText.Text=detail;
        }
        void PresentNotice(string title,string detail,bool preview){
            StyleNotice(title,detail);demoNotice=preview;
            int position=preview?corner:prefs.NoticeCorner;
            noticeEnd=DateTime.Now.AddSeconds(preview?F<Slider>("NoticeSeconds").Value:prefs.NoticeSeconds);
            noticeWin.Opacity=testing?0:(preview?F<Slider>("NoticeAlpha").Value:prefs.NoticeAlpha)/100;
            var src=PresentationSource.FromVisual(win);
            if(src==null)return;
            var dpi=src.CompositionTarget.TransformToDevice;
            var screen=Forms.Screen.FromHandle(handle).WorkingArea;
            noticeFrame.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
            noticeWin.Left=testing?-12000:position%2==0?screen.Left/dpi.M11+24:screen.Right/dpi.M11-noticeFrame.DesiredSize.Width-24;
            noticeWin.Top=testing?-12000:position<2?screen.Top/dpi.M22+24:screen.Bottom/dpi.M22-noticeFrame.DesiredSize.Height-24;
            if(!noticeWin.IsVisible)noticeWin.Show();
        }
    }
}
