using System;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        static readonly CultureInfo US=CultureInfo.GetCultureInfo("en-US");
        static string Num(long value){return value.ToString("N0",US);}
        static string Short(long value){
            if(value>=1000000000)return (value/1000000000.0).ToString("0.##",US)+"B";
            if(value>=1000000)return (value/1000000.0).ToString("0.#",US)+"M";
            if(value>=10000)return (value/1000.0).ToString("0.#",US)+"K";
            return Num(value);
        }
        static string RateText(double hourly,bool full) {
            if(hourly>0 && hourly<1)return "<1 XP/h";
            long rounded=(long)Math.Round(hourly,MidpointRounding.AwayFromZero);
            return (full?Num(rounded):Short(rounded))+" XP/h";
        }
        static string EtaText(double seconds,bool upperBound) {
            if(double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds<=0)return "—";
            long sec=(long)Math.Ceiling(seconds);
            string prefix=upperBound?"≤ ":"";
            if(sec<60)return prefix+sec+"s";
            long min=sec/60;
            if(min<60)return prefix+min+"m"+(sec%60==0?"":" "+(sec%60)+"s");
            min=(sec+59)/60;
            long hr=min/60;
            if(hr<24)return prefix+hr+"h"+(min%60==0?"":" "+(min%60)+"m");
            hr=(min+59)/60;
            if(hr>=24000)return prefix+Num((hr+23)/24)+"d";
            return prefix+(hr/24)+"d"+(hr%24==0?"":" "+(hr%24)+"h");
        }
        string Period {get{return (prefs.RateMinutes==0?"Since login":prefs.RateMinutes+" min average")+(prefs.ActiveRates?" · active":"");}}
        double BarHeight {get{return prefs.Compact?63:99;}}
        DateTime rateTime;
        void RefreshRates(DateTime now) {
            rateTime=now;
            if(page==0 && ListView.TimeSensitive && feed!=null && feed.Data.Online){Refresh();return;}
            if(page==0 && prefs.XpMode==1)RefreshSkillRates(now);
            else if(page==0)foreach(var bar in bars.Concat(sideBars))bar.ShowPace();
            if(page==6)UpdateSessionTime(now);
            if(page==7)UpdateFarm(now);
            if(page==1 && editing!=null && active!=null && active.Skills.ContainsKey(editing.Name))DetailStats(editing);
        }
        static SolidColorBrush Ink(string hex) {
            var b=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+hex));b.Freeze();return b;
        }
        static readonly Brush gold=Ink("F2CB85"),dim=Ink("A5B2C6"),faint=Ink("8392A9"),green=Ink("62D9AD");
        static string Symbol(string name,out string color) {
            switch(name) {
              case "Endurance": color="FC9386";return "M12,21 C10,19 2,14 2,8.2 C2,2.6 9,1.2 12,6 C15,1.2 22,2.6 22,8.2 C22,14 14,19 12,21 Z M3,11 L8,11 10,8 13,15 15,11 21,11";
              case "First Aid":color="62DEC1";return "M9,2.8 H15 V9 H21.2 V15 H15 V21.2 H9 V15 H2.8 V9 H9 Z";
              case "Priest":color="F6C575";return "M12,1 V4 M12,20 V23 M1,12 H4 M20,12 H23 M4,4 L6,6 M18,18 L20,20 M4,20 L6,18 M18,6 L20,4 M12,5 L14,10 19,12 14,14 12,19 10,14 5,12 10,10 Z";
              case "Survival Instincts":color="B49BFF";return "M1.5,12 Q12,-2 22.5,12 Q12,26 1.5,12 Z M15.5,12 A3.5,3.5 0 1 1 8.5,12 A3.5,3.5 0 1 1 15.5,12 M12,1 V3 M12,21 V23";
              case "Animal Handling":color="E7B27C";return "M6,16 Q12,6 18,16 Q21,22 13,20 L11,20 Q3,22 6,16Z M4,8 A1.6,2.3 0 1 0 4.1,8 M9,3 A1.6,2.4 0 1 0 9.1,3 M15,3 A1.6,2.4 0 1 0 15.1,3 M20,8 A1.6,2.3 0 1 0 20.1,8";
              case "Bard":color="DB9AF0";return "M8,17 V6 L20,3 V15 M8,10 L20,7 M8,17 A3,2.6 0 1 0 8,17.1 M20,15 A3,2.6 0 1 0 20,15.1";
              case "Weather Witching":color="89C9FE";return "M13,1 L4,14 H11 L10,23 L20,9 H13 Z";
              case "Battle Chemistry":color="98D98C";return "M8,3 H16 M10,3 V10 L4,19 Q3,21 6,21 H18 Q21,21 20,19 L14,10 V3 M7,15 H17 M10,18 L11,18";
              case "Mentalism":case "Psychology":color="AD9CF3";return "M7,21 V17 Q-1,9 7,4 Q15,-1 19,9 L22,14 H19 V18 H14 V21 M13,12 C7,15 5,8 10,7 C14,6 15,10 11,10";
              case "Armor Patching":color="85C2F2";return "M8,3 Q12,9 16,3 L21,6 18,12 V20 Q12,23 6,20 V12 L3,6 Z M8,13 H16 M12,9 V17";
              case "Shield":color="8CB7FD";return "M12,2 Q17,5 21,5 Q21,17 12,22 Q3,17 3,5 Q7,5 12,2 Z M12,6 V18";
              case "Staff":color="F5B285";return "M4,21 L15,10 M13,8 L17,12 M14,3 L21,3 21,10 17,11 13,7 Z M17,7 L18,6";
              case "Lycanthropy":color="8BB4F8";return "M18,3 A9.5,9.5 0 1 0 21,17 A10,10 0 0 1 18,3 Z M16,7 L20,11 M20,7 L16,11";
              case "Necromancy":color="B6A0E8";return "M8,21 V17 C0,15 1,3 12,3 C23,3 24,15 16,17 V21 Z M7,10 L10,12 7,13 Z M17,10 L14,12 17,13 Z M12,19 V21";
              case "Sigil Scripting":color="77CDE0";return "M12,2 L21,18 H3 Z M12,22 L3,6 H21 Z";
              case "Pig":color="F5A0B4";return "M5,9 L4,3 10,6 Q12,5 14,6 L20,3 19,9 C29,25 -5,25 5,9 Z M7,11 H8 M16,11 H17 M9,14 H15 Q19,17 15,18 H9 Q5,17 9,14Z";
              case "Vampirism":color="F5869D";return "M12,2 C12,5 5,10 5,15 A7,7 0 1 0 19,15 C19,10 12,5 12,2 Z M9,15 Q9,18 12,18";
              case "Warden":color="89D8A0";return "M4,19 C1,7 10,5 21,3 C21,14 16,22 4,19 Z M3,21 L16,8 M11,13 H16 M9,15 V10";
              default:color=new[]{"81C4FF","72D8BA","EFA685","C0A2FE"}[name.Length%4];return "M12,2 L21,12 12,22 3,12 Z M12,7 L16,12 12,17 8,12 Z";
            }
        }
        class Bar {
            public Border Row;
            public Skill Skill;
            Button pin;
            Border fill;
            Grid track;
            TextBlock name,percent,left,hourly,eta,label;
            Brush accent;
            Run count,goal;
            Overlay host;
            T Part<T>(string name) where T:class{return (T)Row.FindName(name);}
            readonly bool side;
            public Bar(Overlay app,Skill skill,bool column=false) {
                side=column;
                Skill=skill;host=app;
                Row=(Border)((DataTemplate)host.win.FindResource("SkillRow")).LoadContent();
                pin=Part<Button>("Pin");name=Part<TextBlock>("SkillName");
                percent=Part<TextBlock>("Percent");left=Part<TextBlock>("Left");track=Part<Grid>("Track");fill=Part<Border>("Fill");
                count=Part<Run>("Count");goal=Part<Run>("Goal");
                hourly=Part<TextBlock>("Hourly");eta=Part<TextBlock>("Eta");label=Part<TextBlock>("TokenLabel");
                SetAppearance();
                name.Text=skill.Name;
                var ack=Part<Button>("Acknowledge");
                ack.Click+=delegate{
                    if(host.locked)return;
                    Skill.Acknowledge();host.Remember();host.Refresh();
                };
                pin.Click+=delegate{
                    Skill.Pref.Pinned=!Skill.Pref.Pinned;
                    Skill.SaveSetting(host.prefs);
                    host.Remember();host.Refresh();
                };
                Row.MouseLeftButtonUp+=(o,e)=>{
                    if(!pin.IsMouseOver && !ack.IsMouseOver && !host.locked)host.OpenSkill(Skill);
                };
                track.SizeChanged+=delegate{SizeBar();};
                Update();
            }
            public void SetAppearance(){
                string rgb;var mark=Part<Path>("Mark");
                mark.Data=Geometry.Parse(Symbol(Skill.Name,out rgb));
                var ink=Ink(rgb);var c=ink.Color;
                var shade=Color.FromRgb((byte)(c.R*.73),(byte)(c.G*.73),(byte)(c.B*.82));
                bool warm=host.gorgon;
                fill.Background=warm?gilded:new LinearGradientBrush(shade,c,0);
                var badge=Part<Border>("Badge");
                badge.Background=warm?gemBed:Ink("13"+rgb);
                badge.BorderBrush=warm?bronze:Ink("32"+rgb);
                badge.CornerRadius=new CornerRadius(warm?2:10);
                var bed=Part<Border>("TrackBed");
                bed.CornerRadius=fill.CornerRadius=new CornerRadius(warm?1:4);
                bed.BorderThickness=new Thickness(warm?1:0);
                bed.BorderBrush=host.Surface("Separator");
                fill.Margin=new Thickness(0,warm?1:0,0,warm?1:0);
                name.FontFamily=warm?serif:sans;
                name.FontWeight=warm?FontWeights.Normal:FontWeights.SemiBold;
                name.Foreground=warm?Ink("F6DEAC"):host.Surface("TextInk");
                mark.Stroke=ink;percent.Foreground=warm?gold:ink;
                accent=warm?Ink("A8D8B2"):ink;
            }
            void SizeBar(){
                double w=track.ActualWidth;
                fill.Width=Math.Min(w,Skill.Current==0?0:Math.Max(1,w*Skill.Current/Skill.Target));
                left.Visibility=w<266?Visibility.Collapsed:Visibility.Visible;
                label.Text=w<268?"ETA":"Next token";
            }
            public void ShowPace(){
                var s=Skill;
                var data=host.feed.Data;
                Pace pace=s.Measure(data,host.rateTime,host.prefs.RateMinutes);
                bool measured=pace.Seconds>0 && host.feed.Issue==null;
                bool hasRate=measured && pace.XP>0;
                string rate=measured?RateText(pace.PerHour,false):"— XP/h";
                string time=hasRate?EtaText(pace.EtaSeconds,s.Minimum):"—";
                if(hourly.Text!=rate)hourly.Text=rate;
                if(eta.Text!=time)eta.Text=time;
                hourly.Foreground=hasRate?accent:host.HintInk;
                Part<Path>("Trend").Stroke=hasRate?accent:faint;
                eta.Foreground=hasRate?host.win.Foreground:host.HintInk;
                var rank=host.active.Levels(s.Name);
                if(s.NeedsBalance){
                    Row.ToolTip=s.Name+"  "+rank.Text+"\nCurrent Prodigy XP unknown. Click to enter it.";
                    return;
                }
                string tooltip=s.Name+"  "+rank.Text+"    "+s.Prefix+Num(s.Current)+" / "+Num(s.Target)+" XP\n";
                tooltip+="Skill level [Prodigy level]"+(rank.Manual?"   ·   Manually set":rank.Prodigy<0?"   ·   Select to set missing level":"")+"\n";
                if(s.AtThreshold(host.prefs.ActiveThreshold))tooltip+="At or above the "+host.prefs.ShowAtText+"% auto-show threshold.\n";
                if(!s.Exact)tooltip+="Log range    "+Num(s.Low)+" – "+Num(s.High)+"\n";
                tooltip+="This login    +"+Num(s.Session==data.Session?s.LoginXP:0)+" XP    ·    "+(s.Session==data.Session?s.LoginTokens:0)+" tokens\n";
                if(measured) {
                    tooltip+=host.Period+"    "+RateText(pace.PerHour,true)+"\n";
                    tooltip+=hasRate?"Next token at this pace    "+time+"\n"+pace.Quality+"  ·  "+pace.Samples+" earning seconds":"Waiting for Prodigy gains in this period.";
                } else tooltip+=data.Online?"Waiting for log data.":"Logged out. Rates resume at login.";
                tooltip+="\nSelect to view details or sync XP.";
                if(!Object.Equals(tooltip,Row.ToolTip))Row.ToolTip=tooltip;
            }
            public void Update(){
                var s=Skill;bool compact=host.prefs.Compact;
                Row.Height=host.BarHeight;
                Part<DockPanel>("Numbers").Visibility=compact?Visibility.Collapsed:Visibility.Visible;
                var badge=Part<Border>("Badge");
                badge.Visibility=side?Visibility.Collapsed:Visibility.Visible;
                badge.Width=badge.Height=compact?27:35;
                badge.Margin=new Thickness(0,0,compact?9:12,0);
                Part<Viewbox>("Symbol").Height=Part<Viewbox>("Symbol").Width=compact?17:22;
                Part<Grid>("Inside").Margin=new Thickness(compact||side?12:15,0,compact||side?12:15,0);
                track.Height=(compact?5:7)+(host.gorgon?2:0);track.Margin=new Thickness(0,compact?3:6,0,0);
                name.FontSize=(compact||side?13:14.5)+(host.gorgon?1:0);percent.FontSize=compact||side?13:15;
                var levels=Part<TextBlock>("Levels");
                levels.Text=host.active.Levels(s.Name).Text;
                levels.FontSize=compact||side?12:13;
                pin.Content=s.Pref.Pinned?"\uE735":"\uE734";pin.Foreground=s.Pref.Pinned?gold:host.gorgon?host.HintInk:faint;
                pin.ToolTip=s.Pref.Pinned?"Unpin "+s.Name:"Pin "+s.Name;
                percent.Text=s.NeedsBalance?"Sync XP":s.PercentText;
                bool matched=s.AtThreshold(host.prefs.ActiveThreshold);
                Part<Path>("AutoMark").Visibility=matched && !s.Unread?Visibility.Visible:Visibility.Collapsed;
                Part<Button>("Acknowledge").Visibility=matched && s.Unread?Visibility.Visible:Visibility.Collapsed;
                count.Text=s.NeedsBalance?"Current XP unknown":Num(s.Current);
                goal.Text=s.NeedsBalance?"":" / "+Num(s.Target)+" XP";
                left.Text=s.NeedsBalance?"":(s.Minimum?"≤ ":"")+Short(s.Target-s.Current)+" left";
                ShowPace();
                SizeBar();
            }
        }
        readonly List<Bar> bars=new List<Bar>();
        readonly List<Bar> sideBars=new List<Bar>();
        void Acknowledge(bool columnOnly){
            if(active==null || locked)return;
            foreach(var s in active.Skills.Values)
                if(!columnOnly || s.AtThreshold(prefs.ActiveThreshold))s.Acknowledge();
            Remember();Refresh();
        }
        void SetRows(List<Bar> rows,List<Skill> skills,bool column){
            var container=F<StackPanel>(column?"ThresholdRows":"List");
            for(int i=0;i<skills.Count;i++){
                var skill=skills[i];
                if(i<rows.Count && rows[i].Skill==skill){rows[i].Update();continue;}
                // Keep the same control when a new gain only changes the sort order.
                int prior=rows.FindIndex(i,x=>x.Skill==skill);
                Bar next;
                if(prior<0)next=new Bar(this,skill,column);
                else {
                    next=rows[prior];next.Update();
                    rows.RemoveAt(prior);container.Children.RemoveAt(prior);
                }
                rows.Insert(i,next);container.Children.Insert(i,next.Row);
            }
            if(rows.Count>skills.Count){
                container.Children.RemoveRange(skills.Count,rows.Count-skills.Count);
                rows.RemoveRange(skills.Count,rows.Count-skills.Count);
            }
        }
        void ShowAlerts(Character ch,string tag){
            bool enabled=ch!=null && prefs.AutoShow,changed=false;
            if(enabled && feed.Issue==null)
                foreach(var skill in ch.Skills.Values)changed|=skill.UpdateAlert(prefs);
            if(changed)Remember();
            var unread=enabled?ch.Skills.Values.Where(s=>s.Unread).ToList():new List<Skill>();
            var earlier=unread.Where(s=>!s.Pref.AlertLive).Select(s=>s.Name).ToList();
            Vis("AlertDot",unread.Count>0);
            Btn("Matches").Padding=new Thickness(5,0,unread.Count>0?17:5,0);
            Vis("AlertTools",mode==3 && unread.Count>0);
            Tx("AlertCount").Text=unread.Count+(unread.Count==1?" unread alert":" unread alerts");
            Vis("PastAlerts",mode==3 && earlier.Count>0);
            Tx("PastAlerts").Text="Earlier alerts   ·   "+String.Join(", ",earlier);
            var column=enabled && mode==1 && prefs.XpMode==0?priority.Rows(3,prefs.Recent):new List<Skill>();
            Vis("ThresholdColumn",column.Count>0);
            Tx("ColumnTitle").Text=tag+"   ·   "+column.Count+(column.Count==1?" skill":" skills");
            Vis("ReadColumn",column.Any(s=>s.Unread));
            SetRows(sideBars,column,true);
        }
        readonly ThresholdList priority=new ThresholdList();
        Character active;
        bool CanSyncNew(string name){
            Skill existing;
            return !active.Skills.TryGetValue(name,out existing) || existing.NeedsBalance;
        }
        bool CanAdd() {
            return active!=null && feed!=null && feed.Issue==null && !feed.NeedReload &&
                Hunt.ProdigySkills.Any(CanSyncNew);
        }
        int mode;
        int SavedView(Character ch) {
            if(ch==null)return 0;
            if(prefs.XpMode==1)return prefs.ShowSkillPins.Contains(ch.Key)?1:0;
            if(prefs.AutoShow && prefs.ThresholdViews.Contains(ch.Key))return 3;
            return prefs.ShowPins.Contains(ch.Key)?1:0;
        }
        void Choose(int index){
            if(index==3 && (!prefs.AutoShow || prefs.XpMode==1))return;
            mode=index;
            if(active!=null && prefs.XpMode==1){
                if(index==1 && !prefs.ShowSkillPins.Contains(active.Key))prefs.ShowSkillPins.Add(active.Key);
                if(index==0)prefs.ShowSkillPins.Remove(active.Key);
            }
            if(active!=null && prefs.XpMode==0){
                if(index==1 && !prefs.ShowPins.Contains(active.Key))prefs.ShowPins.Add(active.Key);
                if(index==0)prefs.ShowPins.Remove(active.Key);
                if(index==3 && !prefs.ThresholdViews.Contains(active.Key))prefs.ThresholdViews.Add(active.Key);
                if(index==0 || index==1)prefs.ThresholdViews.Remove(active.Key);
            }
            F<ScrollViewer>("Scroll").ScrollToTop();F<ScrollViewer>("SkillLog").ScrollToTop();Remember();Refresh();
        }
        void FitTitle(){
            var title=Tx("TitleText");
            string name=active==null?null:active.Name;
            string caption=String.IsNullOrWhiteSpace(name)?MainUnit:name+" - "+MainUnit;
            title.ToolTip=caption;
            title.Text=caption;
            title.FontSize=17;
            if(title.ActualWidth<=0)return;
            var probe=new TextBlock{Text=caption,FontFamily=title.FontFamily,FontWeight=title.FontWeight};
            TextOptions.SetTextFormattingMode(probe,TextFormattingMode.Display);
            for(int size=17;size>=14;size--){
                probe.FontSize=size;
                probe.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
                if(probe.DesiredSize.Width<=title.ActualWidth){title.FontSize=size;return;}
            }
            // Keep the controls reachable at minimum width. Long names retain a full tooltip.
            title.FontSize=13;
            if(!String.IsNullOrWhiteSpace(name))title.Text=name+"\n"+MainUnit;
        }
        void Refresh() {
            rateTime=DateTime.Now;
            var data=feed==null?null:feed.Data;
            var ch=data==null?null:data.Player;
            if(active!=ch) {
                active=ch;
                ResetLoot();
                ResetTools();
                prefs.ProdigyView.Query=prefs.RegularView.Query="";
                CloseSkillMenu();ResetRunFilter();
                ResetFarm();
                FitTitle();
                mode=SavedView(ch);
                F<ScrollViewer>("Scroll").ScrollToTop();
                F<ScrollViewer>("SkillLog").ScrollToTop();
            }
            if(page==2 || returnToSettings)RefreshSheetStatus();
            if(mode==3 && !prefs.AutoShow)mode=SavedView(ch);
            if(priority.Update(ch,prefs.ActiveThreshold)){
                if(mode==1)F<ScrollViewer>("ThresholdScroll").ScrollToTop();
                else F<ScrollViewer>("Scroll").ScrollToTop();
            }
            int n=ch==null?0:ch.Skills.Count;
            string issue=feed==null?null:feed.Issue;
            Tx("Player").Text=ch==null?(loading?"Reading logs":"Waiting"):data.Online?"Online":"Offline";
            El("Identity").ToolTip=ch==null?"Waiting for login":ch.Key+"  ·  "+(data.Online?"Login detected":"Logged out")+
                (ch.Report==null?"":"\n"+ch.Report.Area+"  ·  Sheet "+ch.Report.At.ToString("MMM d, HH:mm",US));
            F<Ellipse>("Light").Fill=issue!=null?gold:ch!=null && data.Online?green:faint;
            Btn("All").Content="All"+(n>0?"  "+n:"");
            ChooseButton("ProdigyTab",prefs.XpMode==0);ChooseButton("RegularTab",prefs.XpMode==1);
            Vis("T3",prefs.AutoShow && prefs.XpMode==0);
            string tag=prefs.ShowAtText+"%+";
            ShowAlerts(ch,tag);
            Btn("Matches").Content=tag;
            Btn("Matches").ToolTip="Show only skills at "+prefs.ShowAtText+"% or higher. Change the threshold in Settings.";
            Btn("All").ToolTip="All Prodigy skills, including those waiting for a balance";
            Btn("Pinned").ToolTip=prefs.AutoShow?"Starred skills with a separate "+tag+" column":"Skills you starred";
            Btn("Recent").ToolTip=prefs.AutoShow?"Recently active skills plus "+tag+" skills":"Most recently active skills";
            var names=new[]{"Recent","Pinned","All","Matches"};
            for(int i=0;i<names.Length;i++){
                Btn(names[i]).Foreground=mode==i?gold:HintInk;
                F<Border>("T"+i).Background=gorgon && mode==i?Ink("3B2C21"):Brushes.Transparent;
                F<Border>("T"+i).BorderBrush=mode==i?gold:Brushes.Transparent;
            }
            var list=prefs.XpMode==1?new List<Skill>():priority.Rows(mode,prefs.Recent);
            int before=list.Count;
            if(prefs.XpMode==0)categorySource=list.Select(s=>s.Name);
            if(before>0 && ListChanged)
                list=ListView.Apply(list.Select(s=>s.Name),data,false,rateTime,prefs.RateMinutes).Select(name=>ch.Skills[name]).ToList();
            bool empty=list.Count==0;
            Vis("Empty",empty);Vis("Scroll",!empty);
            Tx("Empty").Text=loading?"Reading XP history…":issue!=null?issue+".\nSee Settings → Logs for setup.":ch==null?
                "Enable Chat Log under GUI in the game.\nLog in again to start tracking.":n==0?
                "No Prodigy gains yet for "+ch.Name+".\nAdd a skill below or earn Prodigy XP in game.":"Star skills in Recent or All to keep them here.";
            if(mode==0 && n>0 && empty && issue==null)
                Tx("Empty").Text="Choose All to see your Prodigy skills and enter their current XP.";
            if(mode==3 && ch!=null && empty && issue==null)
                Tx("Empty").Text="No skills at "+prefs.ShowAtText+"% yet.\nSkills appear here automatically.";
            if(mode==1 && empty && sideBars.Count>0)Tx("Empty").Text="No other pinned skills.\nStars return here below "+prefs.ShowAtText+"%.";
            SetRows(bars,list,false);
            Btn("Compact").Content=prefs.Compact?"\uE70D":"\uE70E";
            Btn("Compact").ToolTip=prefs.Compact?"Show full XP values":"Compact bars";
            Btn("Lock").Content=locked?"\uE72E":"\uE785";
            Btn("Lock").Foreground=locked?gold:HintInk;
            Btn("Lock").ToolTip=hotkey?"Click through to game  ·  "+KeyLabel(bindings[0]):"Click-through unavailable. Check Settings → Display → Hotkeys.";
            Btn("Lock").IsEnabled=hotkey;
            bool approx=list.Any(x=>!x.Exact && !x.Minimum),min=list.Any(x=>x.Minimum);
            string msg=(approx?"≈ Estimated   ":"")+(min?"≥ Minimum   ":"")+((approx||min)?"·   ":"")+Period+
                (prefs.Width>=405 && !min?"   ·   Click a skill to sync":"");
            if(data!=null && !data.Online)msg="Logged out   ·   Rates resume at login";
            if(list.Any(x=>x.Conflict))msg="XP mismatch   ·   Click a skill to resync";
            if(empty)msg="Tracking Prodigy XP from local game files";
            if(mode==3 && empty)msg="Change the XP threshold in Settings";
            bool canAdd=(mode==2 || n==0) && CanAdd() && !locked;
            Vis("AddSkill",canAdd);
            if(canAdd)msg=((approx?"≈ Estimated    ":"")+(min?"≥ Minimum":"")).Trim();
            if(canAdd && msg.Length==0)msg="Choose a skill to sync XP";
            if(ch!=null && mode==1 && prefs.Profiles.Count>0){
                var current=Profiles().FirstOrDefault(p=>p.Matches(ch,prefs));
                if(current!=null)msg=current.Name+"   ·   "+Period;
            }
            if(locked)msg="Click-through on   ·   "+KeyLabel(bindings[0])+" to unlock";
            if(issue!=null)msg=issue;
            if(saveError)msg="Settings could not be saved";
            Tx("Hint").Text=msg;Tx("Hint").ToolTip=msg;
            Tx("Hint").Foreground=saveError||issue!=null||locked?gold:HintInk;
            Vis("Footer",!prefs.Compact||locked||issue!=null||saveError||canAdd);
            if(prefs.XpMode==1)DrawSkillGains(ch,issue);
            else {Vis("SkillLog",false);ShowListTools(list.Count,before);}
            if(page==6)ShowSession();
            if(page==7)UpdateFarm(rateTime);
            if(page==1 && editing!=null && active!=null && active.Skills.ContainsKey(editing.Name))DetailStats(editing);
            Layout();
        }
    }
}

