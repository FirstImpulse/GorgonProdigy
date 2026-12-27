using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        LoginSummary latestLogin,displayedLogin;
        int historyIndex;
        SessionSort sessionSort;
        long drawnSessionXP=-1;
        string sessionWarning;
        readonly List<SessionLine> sessionLines=new List<SessionLine>();

        void SetupSessions(){
            SetupRunTabs();
            On("OpenSession",OpenSession);
            On("OlderSession",()=>SelectLogin(historyIndex+1));
            On("NewerSession",()=>SelectLogin(historyIndex-1));
            On("LatestSession",()=>SelectLogin(0));
            On("NewSession",StartNewSession);
            On("OrderXP",()=>SortSession(SessionSort.XP));
            On("OrderTokens",()=>SortSession(SessionSort.Tokens));
            On("OrderName",()=>SortSession(SessionSort.Name));
        }
        void OpenSession(){
            editing=null;
            ResetRunFilter();runToolsOpen=false;
            scope=prefs.XpMode;
            Tx("Subtitle").Text="Session";
            runTab="Skills";
            renaming=false;
            Panel(6);
            SelectLogin(0);
        }
        void StartNewSession(){
            if(page!=6 || historyIndex!=0 || displayedLogin==null || !displayedLogin.Live ||
                loading || feed==null || feed.NeedReload)return;
            // Attribute every complete line already written to the session being closed.
            // A character switch or logout during the poll cancels the click.
            var expected=displayedLogin;
            feed.Poll(true);
            var player=feed.Data.Player;
            if(feed.Issue==null && !feed.NeedReload && player!=null && player.Views[scope].Sessions.FirstOrDefault()==expected && expected.Live){
                bool saved=feed.Data.NewSession(DateTime.Now,()=>{
                    Remember();
                    return !saveError;
                });
                sessionWarning=saved?null:"Couldn’t save the new session. Your current totals are unchanged.";
            }
            version=feed.Data.Version;
            Refresh();
        }
        void SelectLogin(int index){
            historyIndex=index;
            ShowSession();
            F<ScrollViewer>("SessionScroll").ScrollToTop();
        }
        void SortSession(SessionSort order){
            reverseSession=sessionSort==order && !reverseSession;
            sessionSort=order;
            drawnSessionXP=-1;
            SelectLogin(historyIndex);
        }
        static string TokenCount(int count){return Num(count)+(count==1?" token":" tokens");}
        static string SessionDuration(long seconds){
            return String.Format(US,"{0:00}:{1:00}:{2:00}",seconds/3600,seconds/60%60,seconds%60);
        }
        static string ShareText(long amount,long total){
            if(amount==0)return "0%";
            double value=amount*100d/total;
            if(amount==total)return "100%";
            if(value<.1)return "<0.1%";
            if(value>99.9)return ">99.9%";
            return value.ToString("0.#",US)+"%";
        }
        void SessionArrow(string id,bool enabled){
            var arrow=Btn(id);
            arrow.IsEnabled=enabled;arrow.Opacity=enabled?1:.35;
        }
        void ShowSession(){
            for(int i=0;i<3;i++)ChooseButton("Scope"+i,i==scope);
            Vis("OrderTokens",scope!=1);
            if(scope==1){
                runTokens=false;
                if(sessionSort==SessionSort.Tokens){sessionSort=SessionSort.XP;reverseSession=false;}
            }
            var history=active==null?null:Book.Sessions;
            var newest=history==null?null:history.FirstOrDefault();
            if(latestLogin!=newest){
                latestLogin=newest;historyIndex=0;
                sessionWarning=null;
                F<ScrollViewer>("SessionScroll").ScrollToTop();
            }
            int count=history==null?0:history.Count;
            historyIndex=Math.Max(0,Math.Min(historyIndex,count-1));
            var login=count==0?null:history[historyIndex];
            bool changed=login!=displayedLogin;
            if(changed){
                renaming=false;
                baseIndex=historyIndex+1;
                while(baseIndex<count-1 && history[baseIndex].Count==0)baseIndex++;
                ResetRunScroll();
            }
            displayedLogin=login;
            bool hasSkills=login!=null && login.Count>0;
            bool live=login!=null && login.Live;
            SessionArrow("OlderSession",historyIndex<count-1);
            SessionArrow("NewerSession",historyIndex>0);
            Vis("LatestSession",historyIndex>0);
            Vis("NewSession",live && historyIndex==0 && feed!=null && feed.Issue==null && !feed.NeedReload);
            Vis("SessionHeader",login!=null && runTab!="History");
            Vis("SessionOverview",login!=null);
            Vis("SessionOrder",hasSkills);
            Vis("SessionEmpty",!hasSkills);
            Tx("SessionEmpty").Text=login==null?(loading?"Reading login history…":"Waiting for a Project Gorgon login."):
                !live?"No "+ScopeName+" was earned during this session.":
                login.Manual?"New session started. Your next "+ScopeName+" gain will appear here.":"No "+ScopeName+" yet. Your first gain will appear here.";
            var date=Tx("SessionDate");
            date.Text="No session";date.ToolTip=null;
            string notice=feed==null?null:feed.Issue;
            if(live && notice==null)notice=sessionWarning;
            if(login!=null){
                var start=new DateTime(login.Start*TimeSpan.TicksPerSecond);
                var end=new DateTime(login.End.GetValueOrDefault()*TimeSpan.TicksPerSecond);
                string from=login.Start>0?start.ToString(login.Manual && live?"MMM d  ·  h:mm:ss tt":"MMM d  ·  h:mm tt",US):"Unknown start time";
                string to=live?"now":login.End==0?"unknown":end.ToString(end.Date==start.Date?"h:mm tt":"MMM d, h:mm tt",US);
                date.Text=from+" – "+to;
                date.ToolTip=active.Key+"\n"+(login.Manual?"Started manually":"Started at login")+
                    (login.Start>0?"  ·  "+start.ToString("MMM d, h:mm:ss tt",US):"")+
                    (login.End>0?"\nEnded  ·  "+end.ToString("MMM d, h:mm:ss tt",US):"")+
                    "\nSession "+(historyIndex+1)+" of "+count+"  ·  Newest first";
                Vis("SessionTokenLine",scope!=1);
                if(notice==null && login.End==0)notice="No logout was recorded. Duration and hourly rates are unavailable.";
                if(notice==null && !login.Seconds(DateTime.Now).HasValue)notice="The session timestamps don’t give a usable duration.";
            }
            Vis("SessionNotice",!String.IsNullOrEmpty(notice));
            Tx("SessionNotice").Text=notice??"";
            if(changed || login==null || drawnSessionXP!=login.XP)DrawSession(login,changed);
            ShowRunTools(login);
            ShowRunTab(login);
            UpdateSessionTime(DateTime.Now);
        }
        void UpdateSessionTime(DateTime now){
            if(displayedLogin==null)return;
            long? duration=displayedLogin.Seconds(now,prefs.PauseIdle);
            bool paused=prefs.PauseIdle && displayedLogin.Paused(now);
            Tx("SessionState").Text=paused?"Paused":displayedLogin.Live?"Live":"Ended";
            F<Ellipse>("SessionDot").Fill=Tx("SessionState").Foreground=paused?gold:displayedLogin.Live?green:dim;
            El("SessionState").ToolTip=paused?"Waiting for a hit or XP in this view. Tracking continues.":null;
            Tx("SessionElapsed").Text=duration.HasValue?SessionDuration(duration.Value):"—";
            Tx("SessionRate").Text=SessionPace(shownXP,duration);
            Tx("SessionElapsed").ToolTip=Tx("SessionRate").ToolTip=duration.HasValue?
                prefs.PauseIdle?"Excludes idle time after 5 minutes without a hit or XP in this view.":"Full session average, including breaks":"No reliable session duration";
            foreach(var line in sessionLines)line.Hourly.Text=SessionPace(line.Gain.XP,duration);
            if(runTab=="Compare")RefreshComparison(now);
            if(runTab=="History" && graphThrough!=now.Date)DrawHistory(now.Date);
        }
        static string SessionPace(long amount,long? duration){
            return duration.HasValue && duration.Value>0?RateText(LoginSummary.Hourly(amount,duration.Value),false):"— XP/h";
        }

        sealed class SessionLine {
            internal SessionGain Gain;
            internal Border Row;
            internal TextBlock Hourly;
            internal Path Slice;
            internal Brush Color;
        }
        readonly Dictionary<SessionGain,SessionLine> linesByGain=new Dictionary<SessionGain,SessionLine>();
        readonly HashSet<string> sessionColors=new HashSet<string>();
        Brush sessionHighlight{get{return Surface("HoverBrush");}}
        static Point RingPoint(double angle,double radius){
            return new Point(72+Math.Sin(angle)*radius,72-Math.Cos(angle)*radius);
        }
        static Geometry SessionSlice(double start,double sweep,bool full){
            var center=new Point(72,72);
            if(full)return new CombinedGeometry(GeometryCombineMode.Exclude,
                new EllipseGeometry(center,68,68),new EllipseGeometry(center,49,49));
            // Limit the gap to a fraction of the slice so small gains remain visible.
            double gap=Math.Min(.035,sweep*.18);
            double end=start+sweep-gap/2;
            start+=gap/2;
            bool large=end-start>Math.PI;
            var shape=new StreamGeometry();
            using(var path=shape.Open()){
                path.BeginFigure(RingPoint(start,68),true,true);
                path.ArcTo(RingPoint(end,68),new Size(68,68),0,large,SweepDirection.Clockwise,true,false);
                path.LineTo(RingPoint(end,49),true,false);
                path.ArcTo(RingPoint(start,49),new Size(49,49),0,large,SweepDirection.Counterclockwise,true,false);
            }
            shape.Freeze();return shape;
        }
        static string SliceColor(string preferred,HashSet<string> taken){
            if(taken.Add(preferred))return preferred;
            foreach(string alt in new[]{"7DD3FC","FFB091","C4B5FD","DFF18F","EFA0D2","86E2BD","93AEFD","EBC382","91DEE8"})
                if(taken.Add(alt))return alt;
            return preferred;
        }
        void FocusSessionLine(SessionLine selected){
            foreach(var line in sessionLines){
                line.Slice.Opacity=selected==null || line==selected?1:.34;
                line.Row.Background=line==selected?sessionHighlight:Brushes.Transparent;
            }
            var center=Tx("SessionCenter");
            center.Foreground=selected==null?Brushes.White:selected.Color;
            center.FontSize=selected==null?24:18;
            center.Text=selected==null?sessionLines.Count.ToString():ShareText(selected.Gain.XP,shownXP);
            Tx("SessionCenterNote").Text=selected==null?(sessionLines.Count==1?"SKILL":"SKILLS"):"OF XP";
        }
        SessionLine MakeSessionLine(SessionGain gain){
            string hex;
            var symbol=Symbol(gain.Name,out hex);
            hex=SliceColor(hex,sessionColors);
            Brush color=Ink(hex);
            var row=(Border)((DataTemplate)win.FindResource("SessionSkill")).LoadContent();
            var badge=(Border)row.FindName("Badge");
            badge.Background=Ink("14"+hex);badge.BorderBrush=Ink("38"+hex);
            var mark=(Path)row.FindName("Mark");
            mark.Data=Geometry.Parse(symbol);mark.Stroke=color;
            ((TextBlock)row.FindName("SkillName")).Text=gain.Name;
            ((TextBlock)row.FindName("Share")).Foreground=color;
            var slice=new Path{Fill=color,Cursor=System.Windows.Input.Cursors.Hand};
            var line=new SessionLine{Gain=gain,Row=row,Slice=slice,Color=color,Hourly=(TextBlock)row.FindName("Hourly")};
            slice.MouseEnter+=delegate{FocusSessionLine(line);};
            row.MouseEnter+=delegate{FocusSessionLine(line);};
            slice.MouseLeave+=delegate{FocusSessionLine(null);};
            row.MouseLeave+=delegate{FocusSessionLine(null);};
            slice.MouseLeftButtonDown+=delegate{row.BringIntoView();};
            ToolTipService.SetInitialShowDelay(slice,150);
            F<Canvas>("SessionChart").Children.Add(slice);
            return line;
        }
        void DrawSession(LoginSummary login,bool changed){
            var rows=F<StackPanel>("SessionRows");
            if(changed){
                F<Canvas>("SessionChart").Children.Clear();
                rows.Children.Clear();linesByGain.Clear();sessionColors.Clear();
            }
            sessionLines.Clear();
            shownXP=0;shownTokens=0;
            drawnSessionXP=login==null?-1:login.XP;
            foreach(SessionSort key in Enum.GetValues(typeof(SessionSort))){
                var button=Btn("Order"+key);
                bool reverse=sessionSort==key && reverseSession;
                button.Content=key==SessionSort.Name?(reverse?"Z–A":"A–Z"):key.ToString()+(reverse?" ↑":" ↓");
                button.Foreground=key==sessionSort?gold:dim;
                button.Background=key==sessionSort?Surface("ButtonBrush"):Brushes.Transparent;
            }
            if(login==null)return;
            double angle=0;
            var selected=login.Rows(sessionSort).Where(IncludeGain).ToList();
            if(reverseSession)selected.Reverse();
            shownXP=selected.Sum(g=>g.XP);shownTokens=selected.Sum(g=>g.Tokens);
            var included=new HashSet<SessionGain>(selected);
            foreach(var existing in linesByGain.Values)
                existing.Slice.Visibility=included.Contains(existing.Gain)?Visibility.Visible:Visibility.Collapsed;
            // Only the geometry and numbers change on a gain. Preserve hover, colors and scroll.
            foreach(var gain in login.Rows(SessionSort.XP).Where(included.Contains)){
                SessionLine line;
                if(!linesByGain.TryGetValue(gain,out line))linesByGain[gain]=line=MakeSessionLine(gain);
                double sweep=2*Math.PI*gain.XP/shownXP;
                line.Slice.Data=SessionSlice(angle,sweep,selected.Count==1);
                angle+=sweep;
                var row=line.Row;
                ((TextBlock)row.FindName("Earned")).Text=Num(gain.XP)+" XP";
                var tokens=(TextBlock)row.FindName("Tokens");
                ((TextBlock)row.FindName("TokenSeparator")).Visibility=scope==1?Visibility.Collapsed:Visibility.Visible;
                tokens.Text=scope==1?"":TokenCount(gain.Tokens);tokens.Foreground=gain.Tokens>0?gold:dim;
                var share=(TextBlock)row.FindName("Share");
                share.Text=ShareText(gain.XP,shownXP);
                string hint=gain.Name+"\n"+Num(gain.XP)+" "+ScopeName+"  ·  "+share.Text+" of total\n"+tokens.Text;
                if(hint!=row.ToolTip as string){
                    row.ToolTip=hint;
                    line.Slice.ToolTip=hint+"\nClick to find this skill.";
                }
            }
            foreach(var gain in selected){
                var line=linesByGain[gain];
                int index=sessionLines.Count;
                if(index>=rows.Children.Count || rows.Children[index]!=line.Row){
                    if(line.Row.Parent!=null)rows.Children.Remove(line.Row);
                    rows.Children.Insert(index,line.Row);
                }
                sessionLines.Add(line);
            }
            if(rows.Children.Count>selected.Count)rows.Children.RemoveRange(selected.Count,rows.Children.Count-selected.Count);
            FocusSessionLine(sessionLines.FirstOrDefault(line=>line.Slice.IsMouseOver || line.Row.IsMouseOver));
        }
    }
}
