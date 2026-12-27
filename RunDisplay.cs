using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        string runTab="Skills";
        bool renaming,backToHistory;
        int baseIndex;
        EnemySort enemySort;
        readonly List<Border> compareRows=new List<Border>();
        readonly List<Border> enemyRows=new List<Border>();
        List<SkillPair> comparing;
        LoginSummary baseline;
        static readonly Brush blue=Ink("9FBDFD"),loss=Ink("FF998B");
        Brush chosen{get{return Surface("ButtonBrush");}}

        void SetupRunTabs(){
            foreach(string tab in new[]{"Skills","Compare","Enemies","History"}){
                string key=tab;
                On("Run"+key,()=>RunTab(key));
            }
            On("RenameRun",()=>EditRunName(true));
            On("SaveName",SaveRunName);
            On("CancelName",()=>EditRunName(false));
            On("OlderBase",()=>ChangeBase(1));
            On("NewerBase",()=>ChangeBase(-1));
            foreach(EnemySort sort in Enum.GetValues(typeof(EnemySort))){
                var order=sort;
                On("By"+order,()=>{enemySort=order;ResetRunScroll();DrawEnemies(displayedLogin);});
            }
            On("Days7",()=>Graph(7,graphTokens));
            On("Days28",()=>Graph(28,graphTokens));
            On("GraphXP",()=>Graph(graphDays,false));
            On("GraphTokens",()=>Graph(graphDays,true));
            On("EditGoal",()=>{
                OpenOptions();backToHistory=true;
                SettingsTab("Session");Btn("Back").ToolTip="Back to daily history";
                El("SettingsTabs").UpdateLayout();Box("GoalBox").Focus();Box("GoalBox").SelectAll();
            });
        }
        void LoadRunOptions(){
            F<CheckBox>("IdleCheck").IsChecked=prefs.PauseIdle;
            F<CheckBox>("BannerCheck").IsChecked=prefs.TokenBanner;
            F<CheckBox>("SoundCheck").IsChecked=prefs.TokenSound;
            Box("GoalBox").Text=prefs.DailyGoal.ToString(US);
            Tx("GoalHelp").Foreground=dim;
            Tx("GoalHelp").Text="Count each character separately from local midnight. Enter 0 to turn off the goal.";
        }
        bool ReadGoal(out int goal){
            string text=Box("GoalBox").Text.Trim();
            if(Int32.TryParse(text.Length==0?"0":text,NumberStyles.None,US,out goal) && goal<=9999)return true;
            SettingsTab("Session");
            Tx("GoalHelp").Text="Enter a whole number from 0 to 9999.";
            Tx("GoalHelp").Foreground=loss;
            El("SettingsTabs").UpdateLayout();Box("GoalBox").Focus();Box("GoalBox").SelectAll();
            return false;
        }
        void ChooseButton(string id,bool selected){
            var b=Btn(id);
            b.Foreground=selected?gold:dim;
            b.Background=selected?chosen:Brushes.Transparent;
        }
        void ResetRunScroll(){
            foreach(string id in new[]{"EnemyScroll","CompareScroll","SessionScroll","Secondary"})F<ScrollViewer>(id).ScrollToTop();
        }
        void RunTab(string tab){
            runTab=tab;
            renaming=false;
            ResetRunScroll();
            ShowSession();
        }
        void ShowRunTab(LoginSummary login){
            bool history=runTab=="History" && login!=null;
            foreach(string key in new[]{"Skills","Compare","Enemies","History"}){
                ChooseButton("Run"+key,key==runTab);
                Vis(key+"View",login==null?key=="Skills":key==runTab);
            }
            if(history)Vis("SessionNotice",feed!=null && feed.Issue!=null);
            Vis("RunPicker",!history && login!=null && !renaming);
            Vis("RunEditor",!history && login!=null && renaming);
            Vis("RunName",login!=null && login.Name.Length>0);
            Tx("RunName").Text=login==null?"":login.Name;
            Tx("RunName").ToolTip=Tx("RunName").Text;
            if(login==null){baseline=null;return;}
            if(runTab=="Compare")DrawComparison();
            if(runTab=="Enemies")DrawEnemies(login);
            if(history)DrawHistory(DateTime.Today);
        }
        void EditRunName(bool editingName){
            if(displayedLogin==null)return;
            renaming=editingName;
            Vis("RunPicker",!renaming);Vis("RunEditor",renaming);
            if(!renaming)return;
            var box=Box("NameBox");
            box.Text=displayedLogin.Name;
            Tx("NameHelp").Text="Name this run or leave blank to clear its name.";
            Tx("NameHelp").Foreground=dim;
            box.Focus();box.SelectAll();
        }
        void SaveRunName(){
            if(!renaming || displayedLogin==null || active==null)return;
            if(!displayedLogin.Rename(prefs,active,Box("NameBox").Text,()=>{Remember();return !saveError;})){
                Tx("NameHelp").Text="Couldn’t save this name. Try again.";
                Tx("NameHelp").Foreground=loss;return;
            }
            renaming=false;ShowSession();
        }
        void ChangeBase(int step){
            if(active==null || baseIndex+step<=historyIndex || baseIndex+step>=active.Sessions.Count)return;
            baseIndex+=step;ResetRunScroll();ShowSession();
        }

        // Reuse row controls so an incoming award does not move the scroll thumb.
        void PrepareRows(string template,string panel,List<Border> rows,int count){
            var host=F<StackPanel>(panel);
            while(rows.Count>count){rows.RemoveAt(rows.Count-1);host.Children.RemoveAt(rows.Count);}
            while(rows.Count<count){
                var item=(Border)((DataTemplate)win.FindResource(template)).LoadContent();
                host.Children.Add(item);rows.Add(item);
            }
        }
        static TextBlock Field(Border row,string key){return (TextBlock)row.FindName(key);}
        static string RunLabel(LoginSummary run){
            return run.Name.Length>0?run.Name:run.Start==0?"Unknown start":
                new DateTime(run.Start*TimeSpan.TicksPerSecond).ToString("MMM d, h:mm:ss tt",US);
        }
        void DrawComparison(){
            var history=Book.Sessions;
            baseline=baseIndex>historyIndex && baseIndex<history.Count?history[baseIndex]:null;
            Vis("CompareEmpty",baseline==null);
            Vis("Comparison",baseline!=null);
            if(baseline==null){
                Tx("CompareEmpty").Text=historyIndex==0?
                    "Earn some XP, then choose New session to compare your next run with this one.":
                    "This is the earliest session. Select a newer run to compare it with this one.";
                return;
            }
            SessionArrow("OlderBase",baseIndex<history.Count-1);
            SessionArrow("NewerBase",baseIndex>historyIndex+1);
            Tx("BaseName").Text="vs. "+RunLabel(baseline);
            Tx("BaseName").ToolTip=RunLabel(baseline)+"  ·  Session "+(baseIndex+1)+" of "+history.Count;
            Tx("FirstName").Text=displayedLogin.Name.Length==0?"Selected run":displayedLogin.Name;
            Tx("OtherName").Text=baseline.Name.Length==0?"Earlier run":baseline.Name;
            Tx("FirstName").ToolTip=RunLabel(displayedLogin);
            Tx("OtherName").ToolTip=RunLabel(baseline);
            comparing=displayedLogin.Compare(baseline);
            PrepareRows("CompareLine","CompareRows",compareRows,comparing.Count);
            for(int i=0;i<comparing.Count;i++){
                var pair=comparing[i];var row=compareRows[i];
                Field(row,"Label").Text=pair.Name;
                Field(row,"NowTokens").Text=scope==1?"":TokenCount(pair.Current.Tokens);
                Field(row,"ThenTokens").Text=scope==1?"":TokenCount(pair.Earlier.Tokens);
                row.ToolTip=pair.Name+"\n"+RunLabel(displayedLogin)+"   "+Num(pair.Current.XP)+" XP\n"+
                    RunLabel(baseline)+"   "+Num(pair.Earlier.XP)+" XP";
            }
        }
        static void Delta(TextBlock label,long a,long b,long? secondsA,long? secondsB){
            label.Foreground=dim;
            if(!(secondsA>0 && secondsB>0)){label.Text="—";return;}
            if(b==0){
                label.Text=a>0?"New":"—";if(a>0)label.Foreground=green;return;
            }
            double change=100*(LoginSummary.Hourly(a,secondsA.Value)/LoginSummary.Hourly(b,secondsB.Value)-1);
            label.Text=change.ToString("+0.#;-0.#;0",US)+"%";
            if(Math.Abs(change)>=.05)label.Foreground=change>0?green:loss;
        }
        void UpdateRunTotals(string prefix,LoginSummary run,long? elapsed){
            Tx(prefix+"Rate").Text=SessionPace(run.XP,elapsed);
            Tx(prefix+"Totals").Text=Short(run.XP)+" XP\n"+(scope==1?"":TokenCount(run.Tokens)+"\n")+(elapsed.HasValue?SessionDuration(elapsed.Value):"—");
            Tx(prefix+"Totals").ToolTip=Num(run.XP)+" "+ScopeName;
        }
        void RefreshComparison(DateTime now){
            if(baseline==null)return;
            var a=displayedLogin;var b=baseline;
            var first=a.Seconds(now,prefs.PauseIdle);var other=b.Seconds(now,prefs.PauseIdle);
            UpdateRunTotals("First",a,first);UpdateRunTotals("Other",b,other);
            double left=first>0 && other>0?LoginSummary.Hourly(a.XP,first.Value):0;
            double right=first>0 && other>0?LoginSummary.Hourly(b.XP,other.Value):0;
            double peak=Math.Max(left,right);
            SetMeter(F<Grid>("FirstMeter"),peak>0?left/peak:0);
            SetMeter(F<Grid>("OtherMeter"),peak>0?right/peak:0);
            Delta(Tx("OverallChange"),a.XP,b.XP,first,other);
            Tx("CompareHint").Text=first>0 && other>0?
                "Change in XP/h from the earlier run"+(prefs.PauseIdle?"  ·  Idle time excluded":""):
                "Both runs need a known duration to compare XP/h.";
            for(int i=0;i<comparing.Count;i++){
                var pair=comparing[i];var row=compareRows[i];
                Field(row,"NowRate").Text=SessionPace(pair.Current.XP,first);
                Field(row,"ThenRate").Text=SessionPace(pair.Earlier.XP,other);
                Delta(Field(row,"Change"),pair.Current.XP,pair.Earlier.XP,first,other);
            }
        }

        static void SetMeter(Grid meter,double fraction){
            fraction=Math.Max(0,Math.Min(1,fraction));
            meter.ColumnDefinitions[0].Width=new GridLength(fraction,GridUnitType.Star);
            meter.ColumnDefinitions[1].Width=new GridLength(1-fraction,GridUnitType.Star);
        }
        static string KillCount(int kills){return Num(kills)+(kills==1?" kill":" kills");}
        static string AverageText(double xp){
            return xp>0 && xp<1?"<1":Short((long)Math.Round(xp,MidpointRounding.AwayFromZero));
        }
        void DrawEnemies(LoginSummary login){
            if(login==null)return;
            var rows=login.Enemies(enemySort);
            foreach(EnemySort order in Enum.GetValues(typeof(EnemySort)))ChooseButton("By"+order,order==enemySort);
            Vis("EnemyOrder",rows.Count>0);
            int kills=rows.Sum(x=>x.Kills),timed=rows.Sum(x=>x.Timed);
            long matched=rows.Sum(x=>x.XP);
            Tx("MatchTotal").Text=kills==0?"No matched kills":KillCount(kills)+"  ·  "+Short(matched)+" XP";
            Tx("MatchShare").Text=kills==0?"":ShareText(matched,login.XP)+" of run";
            Tx("MatchTotal").ToolTip=Tx("MatchShare").ToolTip=Num(matched)+" of "+Num(login.XP)+" session XP matched to kills.";
            Tx("MatchHint").Text=kills==0?"Enemy totals need a combat log hit that matches an XP award. Skill totals only need XP messages.":
                Num(timed)+" of "+Num(kills)+" timed. XP/min uses the time from first hit to final blow. XP/kill includes one-hit kills.";
            PrepareRows("EnemyLine","EnemyRows",enemyRows,rows.Count);
            if(rows.Count==0)return;
            double highest=rows[0].Value(enemySort);
            for(int i=0;i<rows.Count;i++){
                var item=rows[i];var row=enemyRows[i];
                Field(row,"Rank").Text=enemySort==EnemySort.PerMinute && item.Timed==0?"—":(i+1).ToString("00",US);
                Field(row,"Enemy").Text=item.Name;
                Field(row,"Zone").Text=(item.Area.Length==0?"Unknown area":item.Area)+"  ·  "+Num(item.Timed)+" timed";
                Field(row,"Kills").Text=KillCount(item.Kills);
                Field(row,"Average").Text=AverageText(item.PerKill)+" XP/kill";
                Field(row,"Minute").Text=(item.PerMinute.HasValue?AverageText(item.PerMinute.Value):"—")+" XP/min";
                Field(row,"Minute").Foreground=enemySort==EnemySort.PerMinute && item.Timed>0?green:dim;
                Field(row,"Average").Foreground=enemySort==EnemySort.PerKill?green:dim;
                ((Border)row.FindName("Meter")).Background=enemySort==EnemySort.Kills?gold:green;
                SetMeter((Grid)row.FindName("Track"),highest==0?0:item.Value(enemySort)/highest);
                row.ToolTip=item.Name+"  ·  "+item.Area+"\n"+Num(item.XP)+" "+ScopeName+" from "+KillCount(item.Kills)+
                    (item.Timed==0?"\nNo timed kills.":"\n"+Num(item.TimedXP)+" XP over "+SessionDuration(item.Seconds)+" of observed fights.");
            }
        }

        int graphDays=7;
        bool graphTokens;
        DateTime graphThrough,chosenDay;
        Character graphOwner;
        void Graph(int days,bool tokens){
            graphDays=days;graphTokens=tokens;DrawHistory(DateTime.Today);
        }
        void DrawHistory(DateTime through){
            if(active==null)return;
            if(graphOwner!=active || graphThrough!=through || chosenDay<=through.AddDays(-graphDays))chosenDay=through;
            graphOwner=active;graphThrough=through;
            var days=Book.Days.Ending(through,graphDays);
            if(scope==1)graphTokens=false;
            Vis("GraphTokens",scope!=1);
            Vis("DayTokens",scope!=1);
            F<UniformGrid>("GraphMode").Columns=scope==1?1:2;
            Vis("DailyTokenCard",scope!=1);
            var today=days.Last();
            int goal=scope==1?0:prefs.DailyGoal;
            bool met=goal>0 && today.Tokens>=goal;
            Vis("GoalTrack",goal>0);
            Btn("EditGoal").Content=goal==0?"Set goal":"Edit goal";
            Tx("GoalCount").Text=goal==0?TokenCount(today.Tokens):Num(today.Tokens)+" / "+Num(goal);
            if(goal>0)SetMeter(F<Grid>("GoalMeter"),today.Tokens/(double)goal);
            Tx("GoalHint").Text=goal==0?"Set a daily target for Prodigy tokens.":
                met?"Goal reached  ·  Resets at midnight":TokenCount(goal-today.Tokens)+" left today";
            Tx("GoalHint").Foreground=met?green:dim;
            ChooseButton("Days7",graphDays==7);
            ChooseButton("Days28",graphDays==28);
            ChooseButton("GraphXP",!graphTokens);
            ChooseButton("GraphTokens",graphTokens);
            Btn("GraphXP").Content=Short(days.Sum(x=>x.XP))+" XP";
            Btn("GraphTokens").Content=TokenCount(days.Sum(x=>x.Tokens));
            Btn("GraphXP").ToolTip=Num(days.Sum(x=>x.XP))+" "+ScopeName+" over "+graphDays+" days";
            Btn("GraphTokens").ToolTip="Tokens over "+graphDays+" days";
            Tx("GraphStart").Text=days[0].Date.ToString("MMM d",US);
            var bars=F<UniformGrid>("DailyBars");
            long peak=Math.Max(1L,days.Max(x=>graphTokens?x.Tokens:x.XP));
            if(bars.Children.Count!=days.Length)bars.Children.Clear();
            for(int i=0;i<days.Length;i++){
                var info=days[i];
                Button point;
                if(i==bars.Children.Count){
                    var body=new Grid{Height=128,Background=Brushes.Transparent};
                    body.Children.Add(new Border{CornerRadius=new CornerRadius(3,3,0,0),VerticalAlignment=VerticalAlignment.Bottom});
                    point=new Button{Content=body,Padding=new Thickness(0),HorizontalContentAlignment=HorizontalAlignment.Stretch};
                    point.Click+=delegate{chosenDay=(DateTime)point.Tag;DrawHistory(graphThrough);};
                    bars.Children.Add(point);
                }else point=(Button)bars.Children[i];
                bool selected=chosenDay==info.Date;
                long value=graphTokens?info.Tokens:info.XP;
                var grid=(Grid)point.Content;
                grid.Width=graphDays==7?27:6;
                var bar=(Border)grid.Children[0];
                bar.Background=value==0?faint:graphTokens?gold:green;
                bar.Opacity=selected?1:value==0?.35:.66;
                bar.Height=value==0?2:Math.Max(4,128.0*value/peak);
                point.Background=selected?chosen:Brushes.Transparent;
                point.Tag=info.Date;
                point.ToolTip=info.Date.ToString("ddd, MMM d",US)+"\n"+Num(info.XP)+" "+ScopeName+(scope==1?"":"  ·  "+TokenCount(info.Tokens));
                System.Windows.Automation.AutomationProperties.SetName(point,(string)point.ToolTip);
                ToolTipService.SetInitialShowDelay(point,100);
                if(selected){
                    Tx("DayLabel").Text=info.Date.ToString("dddd, MMM d",US);
                    Tx("DayXP").Text=Num(info.XP)+" XP";
                    Tx("DayTokens").Text=TokenCount(info.Tokens);
                }
            }
        }

        // Only the live reader subscribes, after its initial history scan.
        readonly List<string> tokenSkills=new List<string>();
        Character tokenOwner;
        DateTime toastUntil;
        void ClearNotices(){
            tokenSkills.Clear();tokenOwner=null;Vis("TokenToast",false);
        }
        void TokenArrived(Character owner,string skill,long at){
            FloatToken(owner,skill,at);
            if(!prefs.TokenBanner && !prefs.TokenSound)return;
            long age=DateTime.Now.Ticks/TimeSpan.TicksPerSecond-at;
            if(age< -2 || age>30)return;
            if(tokenOwner!=owner){ClearNotices();tokenOwner=owner;}
            tokenSkills.Add(skill);
        }
        void TickNotices(DateTime now){
            if(tokenOwner==null)return;
            if(tokenOwner!=active || feed==null || !feed.Data.Online || feed.NeedReload){
                ClearNotices();Layout();return;
            }
            if(tokenSkills.Count>0){
                if(prefs.TokenBanner){
                    string message=tokenSkills.Count==1?"Prodigy token earned  ·  "+tokenSkills[0]:
                        TokenCount(tokenSkills.Count)+" earned  ·  "+String.Join(", ",tokenSkills.Distinct());
                    Tx("TokenText").Text=message;
                    Tx("TokenText").ToolTip=message;
                    toastUntil=now.AddSeconds(6);
                    Vis("TokenToast",true);Layout();
                }
                if(prefs.TokenSound && !testing){
                    try{System.Media.SystemSounds.Asterisk.Play();}catch(InvalidOperationException){}
                }
                tokenSkills.Clear();
            }
            if(now>=toastUntil){ClearNotices();Layout();}
        }
    }
}
