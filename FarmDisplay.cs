using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        int scope,farmTab,span=15,previous=1;
        string focusSkill,areaSkill;
        bool byTokens,showPrevious;
        static readonly string[] units={"Prodigy XP","Skill XP","All XP"};
        string MainUnit {get{return units[prefs.XpMode];}}
        string ScopeName {get{return units[scope];}}
        XPHistory Book {get{return active.Views[scope];}}
        static long SecondsAt(DateTime now){return now.Ticks/TimeSpan.TicksPerSecond;}
        readonly string[] farmNames={"Goals","Pace","Areas","Profiles"};
        readonly Dictionary<Earnings,TextBlock> earningLabels=new Dictionary<Earnings,TextBlock>();
        Skill goalSkill;
        PinProfile profile;
        readonly HashSet<string> selections=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool removePending;
        TextBlock Note(string text,Brush color,double size=12,bool bold=false){
            return new TextBlock{Text=text,Foreground=color,FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
                VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
        }
        DockPanel Pair(UIElement left,FrameworkElement right){
            var line=new DockPanel();
            right.Margin=new Thickness(6,0,0,0);DockPanel.SetDock(right,Dock.Right);
            line.Children.Add(right);line.Children.Add(left);return line;
        }
        Border Tile(UIElement content){
            return new Border{Child=content,Padding=new Thickness(10,8,10,8),CornerRadius=new CornerRadius(gorgon?3:8),
                Background=Surface("CardBrush"),BorderThickness=new Thickness(1),BorderBrush=Surface("Separator"),Margin=new Thickness(0,2,0,3)};
        }
        Grid Gauge(double ratio,Brush color){
            var track=new Grid{Height=5,Background=Surface("TrackBrush"),Margin=new Thickness(0,6,0,5)};
            track.Children.Add(new Border{Background=color,RenderTransform=new ScaleTransform(Math.Min(1,Math.Max(0,ratio)),1)});
            return track;
        }
        Button Chip(string text,bool selected,Action action){
            var b=new Button{Content=text,Foreground=selected?gold:Surface("SoftInk"),Background=selected?Surface("ButtonBrush"):Surface("FieldBrush"),
                Margin=new Thickness(0,2,4,2),Padding=new Thickness(8,5,8,5),FontSize=12};
            b.Click+=delegate{action();};return b;
        }
        void SetupFarm(){
            On("ProdigyTab",()=>SwitchXP(0));On("RegularTab",()=>SwitchXP(1));
            for(int n=0;n<3;n++){
                int index=n;
                On("FarmScope"+n,()=>{
                    scope=index;focusSkill=areaSkill=null;previous=1;
                    Vis("AreaSkills",false);UpdateFarm(DateTime.Now);
                });
                On("Scope"+n,()=>{
                    if(renaming)return;
                    scope=index;
                    latestLogin=active==null?null:Book.Sessions.FirstOrDefault();
                    ShowSession();
                });
            }
            for(int n=0;n<farmNames.Length;n++){int i=n;On("Farm"+farmNames[n],()=>FarmTab(i));}
            On("NewFarmGoal",()=>EditGoal(null));On("CloseGoal",()=>SetEditor(false,false));
            On("SetFarmGoal",()=>SaveFarmGoal(false,false));On("RestartGoal",()=>SaveFarmGoal(true,false));On("ClearGoal",()=>SaveFarmGoal(false,true));
            On("AreaFilter",()=>{Vis("AreaSkills",!El("AreaSkills").IsVisible);DrawAreaFilters();});
            On("AreaXP",()=>{byTokens=false;UpdateFarm(DateTime.Now);});
            On("AreaTokens",()=>{byTokens=true;UpdateFarm(DateTime.Now);});
            On("CreateProfile",()=>EditProfile(null));On("CloseProfile",()=>SetEditor(true,false));
            On("FromPins",UsePins);On("SaveProfile",SaveProfile);On("DeleteProfile",DeleteProfile);
            foreach(int mins in new[]{5,15,30,60}){int m=mins;On("Span"+mins,()=>{span=m;UpdateFarm(DateTime.Now);});}
            On("TogglePace",()=>{showPrevious=!showPrevious;UpdateFarm(DateTime.Now);});
            On("EarlierPace",()=>StepPace(1));On("LaterPace",()=>StepPace(-1));
            var chart=F<Canvas>("PaceChart");
            chart.SizeChanged+=delegate{if(page==7 && farmTab==1 && active!=null)DrawPace(DateTime.Now);};
            chart.MouseMove+=(o,e)=>{cursor=Math.Max(0,Math.Min(120,(int)Math.Round(e.GetPosition(chart).X*120/Math.Max(1,chart.ActualWidth))));InspectPace();};
            chart.MouseLeave+=delegate{cursor=-1;InspectPace();};
        }
        void SwitchXP(int kind){
            if(kind==prefs.XpMode)return;
            prefs.XpMode=kind;mode=SavedView(active);FitTitle();
            F<ScrollViewer>("SkillLog").ScrollToTop();F<ScrollViewer>("Scroll").ScrollToTop();
            Remember();Refresh();
        }
        void RefreshSkillRates(DateTime now){
            if(feed==null)return;
            foreach(var p in earningLabels){
                double rate=p.Key.Rate(feed.Data,SecondsAt(now),prefs.RateMinutes);
                p.Value.Text=feed.Data.Online?RateText(rate,false):"Offline";
                p.Value.Foreground=rate>0?green:HintInk;
            }
        }
        sealed class LevelRow {
            internal Button Star;
            internal TextBlock Title,Hourly,Details,Extra;
            internal Grid Track;
            internal Border Tile;
        }
        readonly Dictionary<string,LevelRow> levelRows=new Dictionary<string,LevelRow>(StringComparer.OrdinalIgnoreCase);
        bool levelTheme;
        LevelRow NewLevelRow(Character ch,string name){
            var item=new LevelRow();
            item.Star=new Button{Style=(Style)win.FindResource("Icon"),Width=24,Height=20,FontSize=13};
            item.Star.Click+=delegate{
                if(locked || active!=ch)return;
                ch.Pin(name,!ch.Pinned(name,prefs),prefs);Remember();Refresh();
            };
            var head=new DockPanel();
            head.Children.Add(item.Star);
            head.Children.Add(item.Title=Note("",Surface("TextInk"),14,true));
            var body=new StackPanel();
            body.Children.Add(Pair(head,item.Hourly=Note("",green,12,true)));
            body.Children.Add(item.Track=Gauge(0,gold));
            body.Children.Add(Pair(item.Details=Note("",HintInk),item.Extra=Note("",HintInk)));
            item.Tile=Tile(body);
            return item;
        }
        void DrawSkillGains(Character ch,string issue){
            Vis("AddSkill",false);Vis("Scroll",false);
            var panel=F<StackPanel>("SkillGains");
            earningLabels.Clear();
            if(ch==null){categorySource=Enumerable.Empty<string>();panel.Children.Clear();Vis("SkillLog",false);ShowListTools(0,0);return;}
            if(levelTheme!=gorgon){levelRows.Clear();levelTheme=gorgon;}
            var log=ch.Regular.Earned;
            var leveling=log.Keys.Where(ch.Leveling).ToList();
            var names=leveling.AsEnumerable();
            if(mode==0)names=names.Where(x=>log[x].Total>0).OrderByDescending(x=>log[x].LastId).Take(prefs.Recent);
            if(mode==1)names=names.Where(x=>ch.Pinned(x,prefs));
            Btn("All").Content="All  "+leveling.Count;Btn("All").ToolTip="Skills with regular XP or a next-level balance";
            Btn("Pinned").ToolTip="Starred skills with ordinary XP";
            Btn("Recent").ToolTip="Latest ordinary skill gains";
            long total=leveling.Select(name=>log[name]).Where(x=>x.Session==feed.Data.Session).Sum(x=>x.Login);
            var visible=names.OrderBy(x=>x).ToList();
            categorySource=visible;
            int before=visible.Count;
            if(ListChanged)visible=ListView.Apply(visible,feed.Data,true,rateTime,prefs.RateMinutes);
            // Preserve focus, hover and scroll position while earning XP in a long skill list.
            int index=0;
            foreach(string name in visible){
                LevelRow row;
                if(!levelRows.TryGetValue(name,out row))levelRows[name]=row=NewLevelRow(ch,name);
                if(panel.Children.Count<=index || panel.Children[index]!=row.Tile){
                    panel.Children.Remove(row.Tile);
                    panel.Children.Insert(index,row.Tile);
                }
                index++;
                var gain=log[name];bool pinned=ch.Pinned(name,prefs);
                row.Star.Content=pinned?"\uE735":"\uE734";row.Star.Foreground=pinned?gold:HintInk;
                row.Star.ToolTip=(pinned?"Unpin ":"Pin ")+name;
                int level=ch.Levels(name).Regular;
                row.Title.Text=name+(level<0?"":"   "+level);
                long amount=gain.Session==feed.Data.Session?gain.Login:0;
                earningLabels[gain]=row.Hourly;
                string details="+"+Num(amount)+" this login";
                string extra=Short(gain.Total)+" logged";
                string explanation="Green bar · share of regular XP this login";
                double fraction=total==0?0:(double)amount/total;
                long? progress=ch.NextLevel(name);
                bool measured=progress.HasValue;
                if(measured){
                    long xp=progress.Value,target=ch.Report.Skills[name].RegularTarget;
                    fraction=(double)xp/target;
                    extra=Short(xp)+" / "+Short(target);
                    explanation="Gold bar · "+Num(xp)+" / "+Num(target)+" XP toward the next level ("+ShareText(xp,target)+")";
                }
                var fill=(Border)row.Track.Children[0];
                fill.Background=measured?gold:green;
                ((ScaleTransform)fill.RenderTransform).ScaleX=fraction;
                row.Track.Visibility=prefs.Compact?Visibility.Collapsed:Visibility.Visible;
                row.Details.Text=details;row.Details.FontSize=prefs.Compact?11:12;
                row.Extra.Text=extra;row.Extra.Foreground=measured?gold:HintInk;
                row.Extra.Visibility=prefs.Compact && !measured?Visibility.Collapsed:Visibility.Visible;
                row.Tile.ToolTip=name+"   ·   "+Num(gain.Total)+" logged XP\n"+details+"   ·   "+Period+"\n"+explanation;
            }
            if(panel.Children.Count>index)panel.Children.RemoveRange(index,panel.Children.Count-index);
            bool empty=panel.Children.Count==0;
            RefreshSkillRates(rateTime);
            Vis("Empty",empty);Vis("SkillLog",!empty);
            if(empty)Tx("Empty").Text=issue??(mode==1?"Star a skill in Recent or All to pin it.":leveling.Count>0?
                "No recent regular gains. Choose All to see level progress.":"Waiting for ordinary skill XP.\nCombat, gathering and crafting gains appear here.");
            if(!locked && issue==null && !saveError)Tx("Hint").ToolTip=Tx("Hint").Text=Num(total)+" skill XP this login   ·   "+Period;
            Vis("Footer",!prefs.Compact || locked || issue!=null || saveError);
            ShowListTools(visible.Count,before);
        }
        void ResetFarm(){
            reminders.Clear();recordAfter=DateTime.MinValue;earningLabels.Clear();levelRows.Clear();
            F<StackPanel>("SkillGains").Children.Clear();
            goalSkill=null;profile=null;focusSkill=areaSkill=null;previous=1;cursor=-1;showPrevious=false;
            SetEditor(false,false);SetEditor(true,false);Vis("AreaSkills",false);
            if(page==8){F<Image>("SharePreview").Source=null;Panel(0);}
            if(page==7 && active!=null && farmTab==3)DrawProfiles();
        }
        void OpenFarm(){
            if(scope!=prefs.XpMode){areaSkill=focusSkill=null;previous=1;}
            editing=null;scope=prefs.XpMode;
            Panel(7);FarmTab(scope==1 && farmTab==0?1:farmTab);
        }
        void FarmTab(int tab){
            farmTab=tab;LayoutWorkspace();
            Tx("Subtitle").Text=destinations[new[]{"goals","pace","ranking","loadouts"}[tab]].Label;
            for(int n=0;n<farmNames.Length;n++)ChooseButton("Farm"+farmNames[n],n==tab);
            F<ScrollViewer>("Secondary").ScrollToTop();
            SetEditor(false,false);SetEditor(true,false);Vis("AreaSkills",false);
            if(tab==3 && active!=null)DrawProfiles();
            UpdateFarm(DateTime.Now);
        }
        void UpdateFarm(DateTime now){
            if(page!=7)return;
            bool ready=active!=null && feed!=null && Book.Sessions.Count>0;
            Vis("FarmScope",ready && (farmTab==1 || farmTab==2));
            for(int i=0;i<3;i++)ChooseButton("FarmScope"+i,i==scope);
            Vis("AreaTokens",scope!=1);
            F<UniformGrid>("AreaSort").Columns=scope==1?1:2;
            if(scope==1)byTokens=false;
            bool needsProdigy=ready && farmTab==0 && active.Skills.Count==0;
            for(int n=0;n<farmNames.Length;n++)Vis(farmNames[n]+"Page",n==farmTab && ready && !needsProdigy);
            Vis("FarmEmpty",!ready || needsProdigy);
            Tx("FarmEmpty").Text=needsProdigy?"Set up a Prodigy skill under Prodigy XP → All → Add skill to start a token goal.":"Waiting for a login in the chat log.";
            if(!ready || needsProdigy)return;
            if(farmTab==0 && El("GoalEditor").Visibility!=Visibility.Visible)DrawFarmGoals(now);
            if(farmTab==1)DrawPace(now);
            if(farmTab==2)DrawAreas(now);
        }
        void SetEditor(bool pins,bool show){
            Vis(pins?"CreateProfile":"NewFarmGoal",!show);
            Vis(pins?"ProfileEditor":"GoalEditor",show);
            Vis(pins?"ProfileRows":"GoalRows",!show);
        }
        void DrawFarmGoals(DateTime now){
            var list=F<StackPanel>("GoalRows");
            var goals=active.Skills.Values.Where(x=>x.Pref.GoalTokens>0).OrderBy(x=>x.Name).ToList();
            int target=goals.Sum(x=>x.Pref.GoalTokens),done=goals.Sum(x=>x.GoalDone);
            Vis("GoalSummary",target>0);
            Tx("GoalProgress").Text=Num(done)+" / "+Num(target)+" tokens";
            double ratio=done/(double)Math.Max(1,target);
            Tx("GoalPercent").Text=Math.Floor(100*ratio)+"%";
            El("GoalFill").RenderTransform=new ScaleTransform(ratio,1);
            double longest=0;
            list.Children.Clear();
            if(target==0){
                var info=Note("Pick a Prodigy skill and a number of tokens to earn. Goals start with your next token.",HintInk,13);
                info.TextWrapping=TextWrapping.Wrap;list.Children.Add(Tile(info));
            }
            foreach(var s in goals){
                int count=s.Pref.GoalTokens;
                double eta=s.GoalETA(feed.Data,now,prefs.RateMinutes);
                longest=Math.Max(longest,eta);
                var row=new StackPanel();
                bool complete=s.GoalDone==count;
                string levels=active.Levels(s.Name).Text;
                row.Children.Add(Pair(Note(s.Name+(levels=="— [—]"?"":"   "+levels),Surface("TextInk"),14,true),
                    Note(s.GoalDone+" / "+count,complete?green:gold,14,true)));
                row.Children.Add(Gauge((double)s.GoalDone/count,complete?green:gold));
                row.Children.Add(Pair(Note(complete?"Goal reached":double.IsNaN(eta)?"Waiting for XP":"Est. "+EtaText(eta,s.Minimum)+" left",complete?green:HintInk),
                    Note("Edit  ›",gold)));
                var tile=Tile(row);
                tile.Cursor=System.Windows.Input.Cursors.Hand;
                tile.MouseLeftButtonUp+=delegate{EditGoal(s);};
                tile.ToolTip=complete?"Select to start another goal.":s.PercentText+" toward the next token · "+Period;
                list.Children.Add(tile);
            }
            Tx("GoalForecast").Text=done==target?"All goals reached":double.IsNaN(longest)?"Waiting for a rate on each unfinished skill":
                "Estimated finish in "+EtaText(longest,false)+"   ·   "+Period;
        }
        void EditGoal(Skill selected){
            goalSkill=selected??active.Skills.Values.OrderBy(x=>x.Pref.GoalTokens>0).ThenBy(x=>x.Name).First();
            SetEditor(false,true);
            var panel=F<WrapPanel>("GoalSkills");panel.Children.Clear();
            foreach(var s in active.Skills.Values.OrderBy(x=>x.Name))
                panel.Children.Add(Chip(s.Name,goalSkill==s,()=>EditGoal(s)));
            bool existing=goalSkill.Pref.GoalTokens>0;
            Box("FarmTarget").Text=existing?goalSkill.Pref.GoalTokens.ToString(US):"1";
            Tx("FarmGoalHelp").Text=existing?"Save keeps earned tokens. Restart counts from now.":"Counts new tokens for "+goalSkill.Name+".";
            Btn("SetFarmGoal").Content=existing?"Save":"Set goal";
            Vis("RestartGoal",existing);Vis("ClearGoal",existing);
        }
        void SaveFarmGoal(bool restart,bool clear){
            var skill=goalSkill;Tick();
            if(skill==null || page!=7 || skill!=goalSkill || active==null || !active.Skills.ContainsValue(skill))return;
            int n=0;
            if(!clear && (!Int32.TryParse(Box("FarmTarget").Text,out n) || n<1 || n>9999)){
                Tx("FarmGoalHelp").Text="Choose 1 to 9,999 tokens.";return;
            }
            if(feed.NeedReload || feed.Issue!=null){Tx("FarmGoalHelp").Text="Wait for the chat log to reconnect.";return;}
            if(clear && skill.Pref.GoalTokens>0){
                int previous=skill.Pref.GoalTokens;long after=skill.Pref.GoalAfter;
                OfferUndo("Removed "+skill.Name+" goal",()=>skill.RestoreGoal(previous,after));
            }
            skill.SetGoal(prefs,n,restart);Remember();
            if(saveError){Tx("FarmGoalHelp").Text="Couldn’t save settings. Try again.";return;}
            SetEditor(false,false);DrawFarmGoals(DateTime.Now);
        }
        List<PinProfile> Profiles(){
            return prefs.Profiles.Where(p=>p.Player==active.Key).ToList();
        }
        void DrawProfiles(){
            var list=F<StackPanel>("ProfileRows");list.Children.Clear();
            var profiles=Profiles();
            Tx("ProfileHelp").Text=profiles.Count==0?"Save a set of stars for this character. Switching changes your pins and keeps all XP and goals.":
                "Cycle from the tracker   ·   "+KeyLabel(bindings[8])+" next   ·   "+KeyLabel(bindings[9])+" previous";
            foreach(var item in profiles){
                var row=new StackPanel();
                bool match=item.Matches(active,prefs);
                var buttons=new StackPanel{Orientation=Orientation.Horizontal};
                buttons.Children.Add(Chip("Edit",false,()=>EditProfile(item)));
                buttons.Children.Add(Chip(match?"Active":"Use",true,()=>ApplyProfile(item)));
                row.Children.Add(Pair(Note(item.Name,match?gold:Surface("TextInk"),14,true),buttons));
                var skills=Note(String.Join("   ·   ",item.Pins),HintInk);skills.TextWrapping=TextWrapping.Wrap;row.Children.Add(skills);
                list.Children.Add(Tile(row));
            }
        }
        void UsePins(){
            selections.Clear();
            foreach(var skill in active.Tracked.Where(s=>active.Pinned(s,prefs)))selections.Add(skill);
            ProfileChips();
        }
        void ProfileChips(){
            var host=F<WrapPanel>("ProfileSkills");host.Children.Clear();
            foreach(string skill in active.Tracked.OrderByDescending(s=>active.Skills.ContainsKey(s)).ThenBy(s=>s)){
                host.Children.Add(Chip(skill,selections.Contains(skill),()=>{
                    if(!selections.Add(skill))selections.Remove(skill);
                    ProfileChips();
                }));
            }
            Tx("ProfileStatus").Text=selections.Count+" selected. Choose skills from either XP tab.";
        }
        void EditProfile(PinProfile item){
            profile=item;removePending=false;
            SetEditor(true,true);Vis("DeleteProfile",item!=null);Btn("DeleteProfile").Content="Delete";
            Box("ProfileName").Text=item==null?"":item.Name;
            if(item==null)UsePins();
            else {selections.Clear();selections.UnionWith(item.Pins);ProfileChips();}
        }
        void DeleteProfile(){
            if(profile==null || profile.Player!=active.Key)return;
            if(!removePending){
                removePending=true;Btn("DeleteProfile").Content="Confirm";
                Tx("ProfileStatus").Text="Delete this loadout? Your current pins stay.";return;
            }
            prefs.Profiles.Remove(profile);Remember();FarmTab(3);
        }
        void SaveProfile(){
            string name=Box("ProfileName").Text.Trim();
            var help=Tx("ProfileStatus");
            if(name.Length==0 || Profiles().Any(p=>p!=profile && String.Equals(p.Name,name,StringComparison.OrdinalIgnoreCase))){
                help.Text="Choose a unique loadout name.";return;
            }
            if(selections.Count==0 || selections.Except(active.Tracked).Any()){help.Text="Select at least one available skill.";return;}
            if(profile==null){profile=new PinProfile{Player=active.Key};prefs.Profiles.Add(profile);}
            profile.Name=name;profile.Pins=selections.OrderBy(s=>s).ToList();
            ApplyProfile(profile);
        }
        void ApplyProfile(PinProfile item){
            if(!item.Apply(active,prefs)){Tx("ProfileHelp").Text="Some saved skills have no data here. Edit the loadout to update it.";return;}
            if(!item.Pins.Any(s=>prefs.XpMode==0?active.Skills.ContainsKey(s):active.Leveling(s))){
                prefs.XpMode=1-prefs.XpMode;FitTitle();
            }
            Choose(1);
            if(page==7){parentTool=null;Back();}
        }
        void CycleProfile(int step){
            if(active==null)return;
            var profiles=Profiles();
            if(profiles.Count==0){OpenFarm();FarmTab(3);return;}
            int i=profiles.FindIndex(p=>p.Matches(active,prefs));
            if(i<0)i=step>0?-1:0;
            ApplyProfile(profiles[(i+step+profiles.Count)%profiles.Count]);
        }
        void DrawAreaFilters(){
            var host=F<WrapPanel>("AreaSkills");host.Children.Clear();
            var regular=active.Regular.Earned.Where(p=>p.Value.Total>0).Select(p=>p.Key);
            var names=scope==1?regular:scope==0?active.Skills.Keys.AsEnumerable():active.Skills.Keys.Union(regular);
            foreach(string s in new string[]{null}.Concat(names.OrderBy(n=>n))){
                host.Children.Add(Chip(s??"All skills",areaSkill==s,()=>{
                    areaSkill=s;Vis("AreaSkills",false);DrawAreas(DateTime.Now);
                }));
            }
        }
        void DrawAreas(DateTime now){
            ChooseButton("AreaXP",!byTokens);ChooseButton("AreaTokens",byTokens);
            Btn("AreaFilter").Content=(areaSkill??"All skills")+"   ▾";
            var all=Book.Areas.Rank(SecondsAt(now),areaSkill,byTokens);
            var list=F<StackPanel>("AreaRows");list.Children.Clear();
            if(all.Count==0){
                var hint=Note("No timed visits with "+ScopeName+" yet. Enter an area and earn XP there.",HintInk,13);
                hint.TextWrapping=TextWrapping.Wrap;list.Children.Add(Tile(hint));return;
            }
            double peak=byTokens?all[0].TokenRate:all[0].Rate;
            int i=0;
            foreach(var a in all){
                var row=new StackPanel();
                string tokens=a.TokenRate.ToString("0.##",US)+" tokens/h";
                string rate=RateText(a.Rate,false);
                row.Children.Add(Pair(Note((++i).ToString("00")+"   "+a.Name,Surface("TextInk"),14,true),Note(byTokens?tokens:rate,gold,13,true)));
                row.Children.Add(Gauge(peak==0?0:(byTokens?a.TokenRate:a.Rate)/peak,byTokens?gold:green));
                string time=SessionDuration(a.Seconds);
                row.Children.Add(Pair(Note(time+"  ·  "+a.Visits+(a.Visits==1?" visit":" visits"),HintInk),
                    Note(scope==1?Short(a.XP)+" XP":byTokens?rate:tokens,HintInk)));
                var tile=Tile(row);
                tile.ToolTip=a.Name+"\n"+Num(a.XP)+" "+ScopeName+(scope==1?"":"   ·   "+TokenCount(a.Tokens))+"\n"+time+" in area"+
                    (a.Seconds<300?"\nShort sample · rates may vary.":"");
                list.Children.Add(tile);
            }
        }
        int cursor=-1;
        readonly List<Tuple<string,long[],Brush>> series=new List<Tuple<string,long[],Brush>>();
        Line guide;
        void InspectPace(){
            string text="Lines show the last 60s at an hourly rate. Select a skill to isolate it.";
            if(guide!=null){
                guide.Visibility=cursor<0?Visibility.Collapsed:Visibility.Visible;
                if(cursor>=0){
                    guide.X1=guide.X2=cursor*F<Canvas>("PaceChart").ActualWidth/120;
                    text=(cursor==120?"Latest":SessionDuration((120-cursor)*span*60/120)+" ago")+"   ·   "+
                        String.Join("    ",series.Select(s=>s.Item1+"  "+Short(s.Item2[cursor])+"/h"));
                }
            }
            Tx("PaceReadout").Text=text;
        }
        List<LoginSummary> Earlier(){
            return Book.Sessions.Skip(1).Where(s=>s.Count>0 && s.End>s.Start && s.Start>0).ToList();
        }
        void StepPace(int step){
            previous=Math.Max(1,Math.Min(Earlier().Count,previous+step));showPrevious=true;DrawPace(DateTime.Now);
        }
        void DrawPace(DateTime now){
            foreach(int mins in new[]{5,15,30,60})ChooseButton("Span"+mins,mins==span);
            var chart=F<Canvas>("PaceChart");
            var legend=F<WrapPanel>("PaceLegend");
            // Do not detach a legend button between mouse-down and mouse-up.
            if(legend.IsMouseCaptureWithin)return;
            var current=Book.Sessions[0];var earlier=Earlier();
            previous=Math.Max(1,Math.Min(previous,earlier.Count));
            var other=earlier.Count>0?earlier[previous-1]:null;
            var until=current.End??SecondsAt(now);
            var available=current.Start>0 && until>=current.Start;
            if(focusSkill!=null && current.Trend(focusSkill)==null)focusSkill=null;
            string label=focusSkill??ScopeName;
            long best=Book.Best(focusSkill)*12;
            Tx("PaceScope").Text=(current.Live?"Live   ·   ":"Last session   ·   ")+label;
            Tx("PaceBest").Text=best>0?"Personal best   ·   "+RateText(best,false)+" over 5 min":"Personal best starts after 5 minutes.";
            Tx("XAxisStart").Text="−"+span+" min";Tx("XAxisEnd").Text=current.Live?"Now":"End";
            double rate=WindowRate(current,until);
            Tx("PaceRate").Text=available?RateText(rate,false)+"   ·   "+span+" min":"No timed session";
            string summary=other==null?"No earlier timed session with "+ScopeName+".":RunLabel(other);
            if(other!=null && available){
                double reference=WindowRate(other,other.End.Value);
                summary+="   ·   "+RateText(reference,false)+(reference>0?"   ·   "+((rate/reference-1)*100).ToString("+0.#;-0.#;0",US)+"% vs prior":"");
            }
            SessionArrow("EarlierPace",previous<earlier.Count);SessionArrow("LaterPace",previous>1);
            SessionArrow("TogglePace",other!=null);
            Btn("TogglePace").Content=showPrevious && other!=null?"Hide previous line":"Compare previous run";
            Tx("PaceCompare").Text=summary+(showPrevious && other!=null?"\nDashed line shows the prior run’s "+label+" rate.":"");
            series.Clear();legend.Children.Clear();chart.Children.Clear();
            var colors=new HashSet<string>();
            if(available && showPrevious && other!=null){
                var trace=other.Trend(focusSkill);
                series.Add(Tuple.Create("Previous",trace==null?new long[121]:trace.Points(other.End.Value,span),HintInk));
            }
            foreach(var s in current.Rows(SessionSort.Name)){
                var trace=current.Trend(s.Name);
                if(trace==null || !available || trace.Window(until-span*60-60,until)<=0)continue;
                string rgb;Symbol(s.Name,out rgb);
                Brush color=Ink(SliceColor(rgb,colors));
                bool enabled=focusSkill==null || focusSkill==s.Name;
                if(enabled)series.Add(Tuple.Create(s.Name,trace.Points(until,span),color));
                var b=Chip("●  "+s.Name,focusSkill==s.Name,()=>{focusSkill=focusSkill==s.Name?null:s.Name;DrawPace(DateTime.Now);});
                b.Foreground=enabled?color:HintInk;legend.Children.Add(b);
            }
            if(focusSkill!=null && !series.Any(s=>s.Item1==focusSkill)){
                legend.Children.Add(Chip("Show all",true,()=>{focusSkill=null;DrawPace(DateTime.Now);}));
            }
            double max=series.Count==0?1:Math.Max(1,series.Max(s=>s.Item2.Max()));
            double step=Math.Pow(10,Math.Floor(Math.Log10(max)));
            max=Math.Ceiling(max/step)*step;
            double w=Math.Max(1,chart.ActualWidth),h=Math.Max(1,chart.ActualHeight);
            var scale=F<StackPanel>("ScaleMarks");scale.Children.Clear();
            for(int n=0;n<=4;n++){
                var mark=Note(Short((long)Math.Round(max*(4-n)/4)),HintInk,11);
                mark.Height=16;mark.Margin=new Thickness(0,n==0?0:24,0,0);scale.Children.Add(mark);
                chart.Children.Add(new Line{X2=w,Y1=h*n/4,Y2=h*n/4,Stroke=Surface("Separator"),StrokeThickness=1});
            }
            foreach(var trace in series){
                bool dashed=trace.Item1=="Previous";
                var path=new Polyline{Stroke=trace.Item3,StrokeThickness=dashed?1.5:2,StrokeLineJoin=PenLineJoin.Round};
                if(dashed)path.StrokeDashArray=new DoubleCollection{4,3};
                long start=dashed?other.Start:current.Start,through=dashed?other.End.Value:until;
                for(int i=0;i<=120;i++){
                    if(through-(120-i)*span*60L/120<start)continue;
                    path.Points.Add(new Point(i*w/120,h*(1-trace.Item2[i]/max)));
                }
                chart.Children.Add(path);
                var dot=new Ellipse{Width=6,Height=6,Fill=trace.Item3};
                Canvas.SetLeft(dot,w-3);Canvas.SetTop(dot,h*(1-trace.Item2[120]/max)-3);chart.Children.Add(dot);
            }
            guide=new Line{Y2=h,Stroke=gold,IsHitTestVisible=false,Opacity=.75};
            chart.Children.Add(guide);InspectPace();
            if(series.Count==0)Tx("PaceReadout").Text="No "+ScopeName+" in this time range.";
        }
        double WindowRate(LoginSummary run,long end){
            var trace=run.Trend(focusSkill);
            if(trace==null || end<run.Start)return 0;
            long since=end-span*60;
            return LoginSummary.Hourly(trace.Window(since,end),Math.Min(end-run.Start,span*60L));
        }
    }
}
