using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Serialization;

namespace GorgonProdigy {
    public class SkillSetting {
        public string Player,Name;
        public bool Pinned;
        public long Target, Anchor, AnchorXP, AnchorGain;
        public long SyncTicks;
        public int ManualProdigy=-1,ManualRegular=-1;
        public int GoalTokens;
        public long GoalAfter;
        public long LevelAfter;
        public int AlertThreshold;
        public long AlertToken;
        public bool AlertLive,AlertRead;
        public string Stamp;
    }

    public class Settings {
        public const string DefaultShortcuts="loot,planner,session";
        public string MenuShortcuts=DefaultShortcuts;
        public FieldOptions Field=new FieldOptions();
        public List<LootGoal> LootGoals=new List<LootGoal>();
        public bool ShowLootGoals,TargetLoot=true;
        public double LootLeft=double.NaN,LootTop=double.NaN;
        public int XpMode;
        public SkillView ProdigyView=new SkillView(),RegularView=new SkillView();
        public int Recent=4, Alpha=97, Rows=6, Scale=100, RateMinutes=15;
        public int TargetAlpha=100, CombatAlpha=100;
        public double X=double.NaN,Y=double.NaN,Width=422;
        public bool Compact, OnTop=true;
        public bool GorgonTheme=true;
        public int[] Hotkeys;
        public bool ShowCombatClock=true;
        // Keep unrecognized preferences intact when sharing settings with another build.
        [XmlAnyElement] public System.Xml.XmlElement[] OtherPreferences;
        public double CombatLeft=double.NaN,CombatTop=double.NaN;
        public bool AutoShow=true;
        public bool TargetEnabled;
        public bool KeepTargetVisible=true;
        public bool BuffEnabled;
        public bool BuffIcons=true;
        public bool ScanBuffArea {get{return BuffEnabled && BuffIcons && HasBuffArea;}}
        public int BuffX,BuffY,BuffW,BuffH,BuffGameW,BuffGameH;
        public bool HasBuffArea {get{return BuffGameW>0 && BuffGameH>0 && BuffX>=0 && BuffY>=0 &&
            BuffW>=20 && BuffH>=20 && BuffW<=2000 && BuffH<=1200 && BuffW*BuffH<=480000 &&
            (long)BuffX+BuffW<=BuffGameW && (long)BuffY+BuffH<=BuffGameH;}}
        public int NameX,NameY,NameW,NameH,GameW,GameH;
        public int CardX=-1,CardY=-1;
        public bool HasNameArea {get{return GameW>0 && GameH>0 && NameX>=0 && NameY>=0 && NameW>=24 && NameH>=8 && NameW<=1200 && NameH<=220 && NameX+NameW<=GameW && NameY+NameH<=GameH;}}
        public int ShowAtTenths=900;
        public List<string> ThresholdViews=new List<string>();
        public string ShowAtText {get{return (ShowAtTenths/10m).ToString("0.#",CultureInfo.InvariantCulture);}}
        public int ActiveThreshold {get{return AutoShow?ShowAtTenths:0;}}
        public static bool TryThreshold(string input,out int tenths) {
            tenths=0;
            decimal value;
            if(!decimal.TryParse(input.Trim().TrimEnd('%').Trim().Replace(',','.'),NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,out value) || value<0.1m || value>99.9m || value*10m!=decimal.Truncate(value*10m))return false;
            tenths=(int)(value*10m);return true;
        }
        public string Folder=Reader.DefaultFolder;
        public List<SkillSetting> Skills = new List<SkillSetting>();
        public List<PinProfile> Profiles=new List<PinProfile>();
        public bool FloatTokens,FloatBest,FloatGoals=true,EventSound;
        public int NoticeCorner=1,NoticeAlpha=96,NoticeSeconds=6;
        public bool WarnTen,WarnFive,PulseTimer,ShowExpired;
        public List<string> ReminderSkills=new List<string>();
        public List<SessionStart> SessionStarts = new List<SessionStart>();
        public List<SessionName> SessionNames = new List<SessionName>();
        public bool ActiveRates;
        public bool PauseIdle,TokenBanner,TokenSound;
        public int DailyGoal;
        public List<string> ShowPins = new List<string>();
        public List<string> ShowSkillPins=new List<string>();
        public static string FileName {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GorgonProdigy","settings.xml"); }
        }
        public static int Clip(int n,int a,int b) {return Math.Max(a,Math.Min(b,n));}
        public static Settings Read(string file) {
            try {
                using(var stream=File.OpenRead(file)) {
                    var x=(Settings)new XmlSerializer(typeof(Settings)).Deserialize(stream);
                    x.Alpha=Clip(x.Alpha,50,100);
                    x.TargetAlpha=Clip(x.TargetAlpha,10,100);
                    x.CombatAlpha=Clip(x.CombatAlpha,10,100);
                    if(x.LootGoals==null)x.LootGoals=new List<LootGoal>();
                    if(x.Field==null)x.Field=new FieldOptions();
                    x.Field.Normalize();
                    x.Width=Math.Max(326,Math.Min(860,x.Width));
                    x.Recent=Clip(x.Recent,2,20);
                    x.Rows=Clip(x.Rows,1,30);
                    x.DailyGoal=Clip(x.DailyGoal,0,9999);
                    x.XpMode=Clip(x.XpMode,0,1);
                    if(x.ProdigyView==null)x.ProdigyView=new SkillView();
                    if(x.RegularView==null || x.RegularView.Order>SkillOrder.Level)x.RegularView=new SkillView();
                    x.NoticeCorner=Clip(x.NoticeCorner,0,3);
                    x.NoticeAlpha=Clip(x.NoticeAlpha,20,100);
                    x.NoticeSeconds=Clip(x.NoticeSeconds,2,20);
                    x.Scale=Clip(x.Scale,80,150);
                    if(!new[]{0,5,15,60}.Contains(x.RateMinutes))x.RateMinutes=15;
                    if(x.ShowAtTenths<1 || x.ShowAtTenths>999)x.ShowAtTenths=900;
                    return x;
                }
            } catch {return new Settings();}
        }
        public bool Save(string file) {
            try {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                string temp=file+".tmp";
                using (var stream=File.Create(temp)) new XmlSerializer(typeof(Settings)).Serialize(stream,this);
                LocalBackup.BeforeWrite(file);
                if(File.Exists(file)) File.Replace(temp,file,null); else File.Move(temp,file);
                return true;
            } catch {return false;}
        }
    }

    public struct Gain {
        public long Id,XP,When;
        public bool Token;
        public Gain(long id, long xp, bool token,long when) {Id=id;XP=xp;Token=token;When=when;}
    }

    // Only credited Prodigy awards count toward the rate. Edits to the balance,
    // sheet refreshes and spending tokens must never look like XP gains.
    public struct Pace {
        public long XP,Seconds,Remaining,Observed,Age;
        public int Samples;
        public string Quality {get{return XP<=0?"No gains":Age>60?"No recent gains":Samples<4 || Observed<60?"Early estimate":
            Samples<12 || Observed<180?"Limited history":"Established pace";}}
        public double PerHour {get{return Seconds>0?XP*3600.0/Seconds:0;}}
        public double EtaSeconds {get{return XP>0 && Seconds>0?Remaining*(double)Seconds/XP:double.NaN;}}
    }

    public sealed partial class Skill {
        public readonly string Name,Player;
        public SkillSetting Pref;
        public long Target,Low,High,LastId,LastXP,Total,LoginXP;
        public int Tokens,LoginTokens,Session=-1;
        public long LastTokenId;
        public bool Unread {get{return Pref.AlertThreshold>0 && !Pref.AlertRead;}}
        // Persist a single alert per character and skill. Replaying earlier XP
        // on launch must not recreate a dot the user has already cleared.
        public bool UpdateAlert(Settings settings) {
            int cutoff=settings.ActiveThreshold;
            if(cutoff==0)return false;
            if(AtThreshold(cutoff)){
                if(Pref.AlertLive && Pref.AlertThreshold==cutoff && Pref.AlertToken==LastTokenId)return false;
                Pref.AlertLive=true;Pref.AlertRead=false;
                Pref.AlertThreshold=cutoff;Pref.AlertToken=LastTokenId;
            }else{
                if(!Pref.AlertLive)return false;
                Pref.AlertLive=false;
            }
            SaveSetting(settings);return true;
        }
        public void Acknowledge(){if(Unread)Pref.AlertRead=true;}
        public int ManualLevel {get;private set;}
        public void SetManualLevel(Settings settings,int level){
            ManualLevel=Pref.ManualProdigy=level;
            Pref.LevelAfter=LastId;
            SaveSetting(settings);
        }
        public string LastStamp="";
        public bool Synced, Conflict,FromSheet;
        public SheetSkill SheetData;
        public DateTime SheetAt;
        bool startPossible;
        readonly SkillPace paceHistory=new SkillPace();
        readonly List<Gain> history=new List<Gain>();
        public Skill(string name, string player,Settings settings) {
            Name=name;Player=player;
            Pref=settings.Skills.FirstOrDefault(s=>s.Player==player && s.Name==name) ?? new SkillSetting {Name=name,Player=player};
            ManualLevel=Pref.ManualProdigy;
            Initialize();
            if(Pref.SyncTicks>0 && Pref.Anchor==0 && Pref.AnchorXP>=0 && Pref.AnchorXP<Target) {
                Low=High=Pref.AnchorXP;Synced=true;
            }
        }
        public long DefaultTarget {get{return Name=="Endurance"?250000L:250000000L;}}
        void Initialize() {
            Target=Pref.Target>0?Pref.Target:DefaultTarget;
            Low=0;High=Target-1;Synced=false;FromSheet=false;Conflict=false;startPossible=true;
        }
        public void SaveSetting(Settings settings) {
            if(!settings.Skills.Contains(Pref))settings.Skills.Add(Pref);
        }
        // A token means the pre-award balance plus this grant crossed the threshold.
        // Intersect the possible balances with this fact, retaining any excess XP.
        void Step(Gain g) {
            Low+=g.XP; High+=g.XP;
            if(g.Token) {
                if(Low<Target) startPossible=false;
                Low=Math.Max(0,Low-Target);High=Math.Min(Target-1,High-Target);
            } else High=Math.Min(High,Target-1);
            if(Low>High) {
                // A log gap or an incorrect manual reading. Re-anchor at the newest evidence.
                if(Synced) Conflict=true;
                Synced=false;FromSheet=false;startPossible=false;
                Low=g.Token?0:(g.XP%Target);
                High=g.Token?Math.Min(Target-1,g.XP-1):Target-1;
            }
        }
        public void Add(long id,string stamp,long amount,bool token,int session) {
            if(Session!=session){Session=session;LoginXP=0;LoginTokens=0;paceHistory.Clear();}
            LastStamp=stamp; LastId=id;LastXP=amount;
            Total+=amount;LoginXP+=amount;
            if(token){Tokens++;LoginTokens++;LastTokenId=id;}
            if(token && Pref.GoalTokens>0 && id>Pref.GoalAfter)GoalEarned++;
            if(token && ManualLevel>=0 && id>Pref.LevelAfter)ManualLevel++;
            long when=TimeCode(stamp);
            Gain g=new Gain(id,amount,token,when);
            history.Add(g);paceHistory.Add(when,amount);
            if(FromSheet && when<=SheetAt.Ticks/TimeSpan.TicksPerSecond)return;
            Step(g);
            if(Pref.Anchor==id && Pref.Stamp==stamp && Pref.AnchorGain==amount && Pref.AnchorXP>=0 && Pref.AnchorXP<Target) {
                Low=High=Pref.AnchorXP; Synced=true; Conflict=false;
            }
        }
        [ThreadStatic] static string cachedStamp;
        [ThreadStatic] static long cachedSecond;
        internal static long TimeCode(string stamp) {
            if(stamp!=null && stamp==cachedStamp)return cachedSecond;
            DateTime parsed;
            cachedStamp=stamp;
            return cachedSecond=DateTime.TryParseExact("20"+stamp,"yyyy-MM-dd HH:mm:ss",CultureInfo.InvariantCulture,
                DateTimeStyles.None,out parsed)?parsed.Ticks/TimeSpan.TicksPerSecond:0;
        }
        public Pace Measure(Ledger data,DateTime now,int minutes) {
            var pace=new Pace {Remaining=Target-Current};
            if(!data.Online || data.LoginSecond==0 || data.Player==null || Player!=data.Player.Key)return pace;
            long through=now.Ticks/TimeSpan.TicksPerSecond;
            if(through<data.LoginSecond)return pace;
            // Use the last N whole seconds, limited to the active login. Same-second
            // character changes are separated by the login index, not just time.
            long elapsed=Math.Max(1,through-data.LoginSecond);
            pace.Seconds=minutes==0?elapsed:Math.Min(elapsed,minutes*60L);
            if(Session!=data.Session)return pace;
            pace=paceHistory.Read(data.LoginSecond,through,minutes,data.Options.ActiveRates);
            pace.Remaining=Target-Current;
            return pace;
        }
        public void ApplySheet(SheetSkill info, DateTime at) {
            SheetData=info;SheetAt=at;
            if(info.Current<0 || (Synced && !FromSheet && Pref.SyncTicks>=at.Ticks))return;
            Target=info.Target;Low=High=info.Current;Synced=true;FromSheet=true;Conflict=false;
            long cut=at.Ticks/TimeSpan.TicksPerSecond;
            foreach(var g in history)if(g.When>cut)Step(g);
        }
        public void Calibrate(Settings settings,long now,long target) {
            Pref.Target=target;
            Pref.SyncTicks=DateTime.Now.Ticks;
            Pref.Anchor=LastId;Pref.AnchorXP=now;Pref.Stamp=LastStamp;Pref.AnchorGain=LastXP;
            SaveSetting(settings);
            Target=target;Low=High=now;Synced=true;Conflict=false;FromSheet=false;
        }
        public void Clear(Settings settings) {
            Pref.Target=Pref.Anchor=Pref.AnchorXP=Pref.AnchorGain=Pref.SyncTicks=0;Pref.Stamp=null;
            Initialize();
            foreach(var g in history)Step(g);
            if(SheetData!=null)ApplySheet(SheetData,SheetAt);
            SaveSetting(settings);
        }
        public bool Exact {get{return Synced || Low==High;}}
        internal bool NeedsBalance {get{return LastId==0 && !Exact;}}
        public bool Minimum {get{return !Exact && (Tokens==0 || (High-Low)>Target/10);}}
        public long Current {get{return Exact || Minimum || startPossible ? Low : Low+(High-Low)/2;}}
        public string Prefix {get{return Exact?"":Minimum?"≥":"≈";}}
        // Use unrounded XP, so even one XP short of the requested percentage stays below it.
        public bool AtThreshold(int tenths) {return tenths>0 && Target>0 && Current*1000L>=Target*tenths;}
        public string PercentText {get{return Prefix+((Current*1000L/Target)/10m).ToString("0.0",CultureInfo.InvariantCulture)+"%";}}
    }

    public struct SkillLevels {
        public int Regular,Prodigy;
        public bool Manual,RegularManual;
        public string Text {get{return (Regular<0?"—":Regular.ToString(CultureInfo.InvariantCulture))+
            " ["+(Prodigy<0?"—":Prodigy.ToString(CultureInfo.InvariantCulture))+"]";}}
    }
    public sealed partial class Character {
        sealed class LoggedLevels {
            public int Regular=-1,Prodigy=-1;
            public long RegularAt;
            public string ProdigyStamp;
        }
        readonly Dictionary<string,LoggedLevels> levels=new Dictionary<string,LoggedLevels>(StringComparer.OrdinalIgnoreCase);
        internal bool RecordLevel(string name,bool prodigy,int value,string stamp){
            LoggedLevels item;
            if(!levels.TryGetValue(name,out item))levels[name]=item=new LoggedLevels();
            if(prodigy){
                item.ProdigyStamp=stamp;
                if(item.Prodigy==value)return false;
                item.Prodigy=value;
            }else{
                long at=Skill.TimeCode(stamp);
                if(at==0 || at<item.RegularAt)return false;
                item.RegularAt=at;
                item.Regular=value;
            }
            return true;
        }
        // A character may have detailed XP records from an earlier login.
        // A level reported alongside a token already includes that token.
        internal void TokenLevel(string name,string stamp){
            LoggedLevels item;
            if(levels.TryGetValue(name,out item) && item.Prodigy>=0 && item.ProdigyStamp!=stamp)item.Prodigy++;
        }
        public SkillLevels Levels(string name){
            var result=new SkillLevels{Regular=-1,Prodigy=-1};
            LoggedLevels logged;
            if(levels.TryGetValue(name,out logged)){
                result.Regular=logged.Regular;
                result.Prodigy=logged.Prodigy;
            }
            SheetSkill sheet;
            if(Report!=null && Report.Skills.TryGetValue(name,out sheet) && sheet.Level>=0 &&
                (logged==null || logged.RegularAt<=Report.At.Ticks/TimeSpan.TicksPerSecond))result.Regular=sheet.Level;
            Skill skill;
            if(Skills.TryGetValue(name,out skill)){
                if(result.Regular<0 && skill.Pref.ManualRegular>=0){
                    result.Regular=skill.Pref.ManualRegular;result.RegularManual=true;
                }
                if(result.Prodigy<0 && skill.ManualLevel>=0){
                    result.Prodigy=skill.ManualLevel;result.Manual=true;
                }
            }
            return result;
        }
        public string Name,Server,Key;
        public readonly Hunt Hunt=new Hunt();
        public readonly Effects Effects=new Effects();
        public Sheet Report;
        internal readonly OfflineClock Away=new OfflineClock();
        public Dictionary<string,Skill> Skills=new Dictionary<string,Skill>(StringComparer.OrdinalIgnoreCase);
        public Character(string player,string server) {Name=player;Server=server;Key=player+" @ "+server;}
        internal Skill TrackProdigy(string name,Settings options){
            Skill skill;
            if(Skills.TryGetValue(name,out skill))return skill;
            Skills[name]=skill=new Skill(name,Key,options);
            SheetSkill meta;
            if(Report!=null && Report.Skills.TryGetValue(name,out meta))skill.ApplySheet(meta,Report.At);
            return skill;
        }
        internal bool HasProdigyRecord(string name){
            LoggedLevels logged;
            SheetSkill sheet;
            return (levels.TryGetValue(name,out logged) && logged.Prodigy>=0) ||
                (Report!=null && Report.Skills.TryGetValue(name,out sheet) && sheet.ProdigyReady);
        }
        public List<Skill> Select(int mode,int count) {
            var rows=Skills.Values.AsEnumerable();
            if(mode==0) rows=rows.Where(x=>!x.NeedsBalance).OrderByDescending(x=>x.LastId).Take(count);
            if(mode==1) rows=rows.Where(x=>x.Pref.Pinned);
            return rows.OrderBy(x=>x.Name,StringComparer.OrdinalIgnoreCase).ToList();
        }
    }

    // Keep the most recent crossings first. A gain on a skill that was already
    // visible should not shuffle the rows or pull the user away from a scrolled list.
    public sealed class ThresholdList {
        readonly List<Skill> matches=new List<Skill>();
        Character owner;
        int cutoff;
        public bool Update(Character ch,int tenths) {
            if(ch!=owner || cutoff!=tenths){matches.Clear();owner=ch;cutoff=tenths;}
            if(ch==null || tenths==0)return false;
            var eligible=ch.Skills.Values.Where(s=>s.AtThreshold(tenths)).ToList();
            matches.RemoveAll(s=>!eligible.Contains(s));
            var added=eligible.Except(matches).OrderByDescending(s=>(decimal)s.Current/s.Target)
                .ThenBy(s=>s.Name,StringComparer.OrdinalIgnoreCase).ToList();
            matches.InsertRange(0,added);
            return added.Count>0;
        }
        public List<Skill> Rows(int mode,int recent) {
            if(owner==null || mode==3)return matches.ToList();
            if(mode==1)return owner.Select(mode,recent).Except(matches).ToList();
            return matches.Union(owner.Select(mode,recent)).ToList();
        }
    }

    public sealed partial class Ledger {
        public Dictionary<string,Character> Players=new Dictionary<string,Character>(StringComparer.OrdinalIgnoreCase);
        public Character Player;
        public bool Online;
        public int Version, Session, Awards;
        public int LoginAwards,RegularAwards,LoginRegular;
        public bool HasCombat,HasDetailedXP;
        public long LoginSecond;
        public byte[] CombatPrefix,Recipient;
        internal readonly CombatClock Clock=new CombatClock();
        internal string ClockSince;
        internal bool Recent(string stamp){return ClockSince==null || String.CompareOrdinal(stamp,ClockSince)>=0;}
        internal void SelfCombat(string attack,string stamp){
            if(!HasCombat){HasCombat=true;Version++;}
            if(Recent(stamp))Clock.Action(attack,stamp);
            if(attack.IndexOf('#')<0){Player.Hunt.Break();return;}
            var hit=Player.Hunt.Combat(attack,stamp);
            if(hit==null)return;
            Player.Loot.Observe(hit.Enemy,hit.Area,hit.At,hit.At);
            foreach(var view in Player.Views){
                view.Sessions[0].Activity(hit.At);
                if(hit.Gains.Count==0 || lastAwardSession==null)continue;
                var run=view.Sessions.FirstOrDefault(s=>s.Ordinal==lastAwardSession.Ordinal);
                if(run!=null && run.AddKill(hit,view.Mode))Version++;
            }
        }
        public readonly Settings Options;
        static readonly Regex Login=new Regex(@"^\*+\s+Logged In As (.+?)\. Server (.+?)\.(?:\s|$)",RegexOptions.Compiled);
        static readonly Regex Award=new Regex(@"^\[Status\] You earned ([0-9,]+) Prodigy XP (?:and reached (?:Prodigy )?level (?<rank>[\d,]+) )?in (.+?)( and gained a Prodigy Token)?[.!]$",RegexOptions.Compiled);
        public Ledger(Settings options) {Options=options;}
        readonly Dictionary<string,string> levelNames=new Dictionary<string,string>(StringComparer.Ordinal);
        static readonly Regex LevelName=new Regex(@"""Skill""\s*:\s*""([A-Za-z0-9_ '\-]+)""",RegexOptions.Compiled);
        static readonly Regex NewLevel=new Regex(@"""NewLevel""\s*:\s*([0-9]+)\s*[,}]",RegexOptions.Compiled);
        // The JSON record precedes the matching English award. It supplies
        // metadata only and must not break a pending multi-skill kill batch.
        void ReadLevel(string body,string stamp,bool prodigy){
            var key=LevelName.Match(body);
            var number=NewLevel.Match(body);
            int value;
            if(!key.Success || !number.Success || !Int32.TryParse(number.Groups[1].Value,out value))return;
            if(!HasDetailedXP){HasDetailedXP=true;Version++;}
            string id=key.Groups[1].Value,name;
            if(!levelNames.TryGetValue(id,out name))levelNames[id]=name=Sheet.ShowName(id);
            // Rank zero also means the skill has entered Prodigy. Only the
            // English award below is allowed to credit XP or award a token.
            if(prodigy)Player.TrackProdigy(name,Options);
            if(Player.RecordLevel(name,prodigy,value,stamp))Version++;
        }
        public void Parse(string body, long id,string stamp) {
            if(body[0]=='*') {
                if(body.IndexOf("Logged Out",StringComparison.Ordinal)>=0) {
                    if(currentSession!=null && Online){
                        long end=Skill.TimeCode(stamp);
                        Player.Away.Logout(end);
                        foreach(var view in Player.Views){
                            view.Areas.Enter("",end);
                            view.Sessions[0].FirstFive(view,end);
                            view.Sessions[0].Finish(end);
                        }
                    }
                    if(Player!=null){Player.Hunt.Reset("");Player.Effects.Clear();}
                    ClearCorpses();Clock.Clear();Online=false;Version++;return;
                }
                const string area="Entering Area: ";
                int idx=body.IndexOf(area,StringComparison.Ordinal);
                if(idx>=0 && Player!=null && Online) {
                    string place=body.Substring(idx+area.Length).Trim();
                    ClearCorpses();Player.Hunt.Reset(place);
                    Player.Visit++;
                    long entered=Skill.TimeCode(stamp);
                    Player.LastVisitAt=entered;
                    foreach(var view in Player.Views)view.Areas.Enter(place,entered);
                    Version++;return;
                }
                var l=Login.Match(body);
                if(!l.Success)return;
                if(currentSession!=null && Online)foreach(var view in Player.Views){view.Areas.Enter("",0);view.Sessions[0].Finish(0);}
                var ch=new Character(l.Groups[1].Value,l.Groups[2].Value);
                if(!Players.TryGetValue(ch.Key,out Player)) {
                    Players[ch.Key]=Player=ch;
                    foreach(var p in Options.Skills.Where(s=>s.Player==ch.Key && (s.SyncTicks>0 || s.ManualProdigy>=0)))
                        ch.Skills[p.Name]=new Skill(p.Name,ch.Key,Options);
                }
                Player.Hunt.Reset("");
                Player.Effects.Clear();
                LoginAwards=LoginRegular=0;HasCombat=HasDetailedXP=false;
                Clock.Clear();
                Recipient=Encoding.UTF8.GetBytes(" on "+Player.Name+"!");
                CombatPrefix=Encoding.UTF8.GetBytes("[Combat] "+Player.Name+": ");
                LoginSecond=Skill.TimeCode(stamp);
                Player.Away.Login(LoginSecond);
                ClearCorpses();BeginLogin(id);
                Session++;Online=true;Version++;return;
            }
            if(!Online || Player==null)return;
            if(body.StartsWith("[JSON:ParagonXP]",StringComparison.Ordinal)){ReadLevel(body,stamp,true);return;}
            if(body.StartsWith("[JSON:EarnedXP]",StringComparison.Ordinal)){ReadLevel(body,stamp,false);return;}
            if(body.StartsWith("[JSON:AddItem] ",StringComparison.Ordinal)){ReceiveLoot(body,id,stamp);return;}
            if(body.StartsWith("[JSON:DeltaFavor] ",StringComparison.Ordinal)){ReadFavor(body,stamp,true);return;}
            if(body.StartsWith("[Status] You gained ",StringComparison.Ordinal)){ReadFavor(body,stamp,false);return;}
            if(body.StartsWith("[JSON:",StringComparison.Ordinal))return;
            if(body.StartsWith("[Combat] ",StringComparison.Ordinal)) {
                if(body.EndsWith(" on "+Player.Name+"!",StringComparison.Ordinal))Player.Effects.Read(body,Player.Name,stamp);
                string prefix="[Combat] "+Player.Name+": ";
                bool own=body.StartsWith(prefix,StringComparison.Ordinal);
                var prior=Player.Hunt.LastKill;
                if(own)SelfCombat(body.Substring(prefix.Length),stamp);
                else Player.Hunt.Break();
                if(body.EndsWith("(FATALITY!)",StringComparison.Ordinal)){
                    int start=body.IndexOf(": ",9,StringComparison.Ordinal);
                    if(start>=0)Fatality(body.Substring(start+2),id,stamp,prior==Player.Hunt.LastKill?null:Player.Hunt.LastKill);
                }
                return;
            }
            if(body.IndexOf(" Prodigy XP ",StringComparison.Ordinal)<0) {
                string normal;long amount;
                if(Player.Hunt.OrdinaryAward(body,stamp,Recent(stamp)?Clock:null,Player,currentSession.Ordinal,out normal,out amount)){
                    RecordAward(normal,amount,false,false,id,Skill.TimeCode(stamp));
                    LoginRegular++;RegularAwards++;Version++;
                }
                return;
            }
            var m=Award.Match(body);
            long xp;
            if(!m.Success || !long.TryParse(m.Groups[1].Value.Replace(",",""),out xp) || xp<=0 || xp>10000000000L)return;
            string name=m.Groups[2].Value;
            int rank;
            if(m.Groups["rank"].Success && Int32.TryParse(m.Groups["rank"].Value.Replace(",",""),out rank))
                Player.RecordLevel(name,true,rank,stamp);
            Player.Hunt.Collect(name,xp,true,stamp,currentSession.Ordinal);
            Skill skill=Player.TrackProdigy(name,Options);
            bool token=m.Groups[3].Success;
            if(token)Player.TokenLevel(name,stamp);
            skill.Add(id,stamp,xp,token,Session);
            long when=Skill.TimeCode(stamp);
            RecordAward(skill.Name,xp,true,token,id,when);
            if(token && TokenEarned!=null)TokenEarned(Player,skill.Name,when);
            if(Recent(stamp))Clock.Award(name,xp,when);
            LoginAwards++;Awards++;Version++;
        }
    }

    public sealed partial class Reader {
        public static string DefaultFolder {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"AppData","LocalLow","Elder Game","Project Gorgon","ChatLogs");}}
        public readonly string Folder;
        public Ledger Data;
        public string Issue,FilePath;
        public bool NeedReload;
        public volatile int Progress;
        readonly CombatUseReader uses=new CombatUseReader();
        internal string ClientStatus {get{return uses.Status;}}
        internal int FilesRead;
        long position, day;
        byte[] tail=new byte[0];
        readonly byte[] buffer=new byte[131072];
        readonly MemoryStream partial=new MemoryStream();
        static readonly byte[] Start=Encoding.ASCII.GetBytes("[Status] You earned ");
        static readonly byte[] FavorStart=Encoding.ASCII.GetBytes("[Status] You gained ");
        DateTime discover;
        public Reader(Settings prefs){Data=new Ledger(prefs);Folder=prefs.Folder;}
        static FileStream Open(string path){return new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete,65536,FileOptions.SequentialScan);}
        string[] Paths() {
            return Directory.GetFiles(Folder,"Chat-??-??-??.log")
              .Where(p=>Regex.IsMatch(Path.GetFileName(p),@"^Chat-\d\d-\d\d-\d\d\.log$",RegexOptions.IgnoreCase))
              .OrderBy(p=>p,StringComparer.OrdinalIgnoreCase).ToArray();
        }
        public void Load() {
            try {
                Data.ClockSince=DateTime.Now.AddMinutes(-2).ToString("yy-MM-dd HH:mm:ss",CultureInfo.InvariantCulture);
                var files=Paths();
                if(files.Length==0){Issue="Waiting for a daily log";return;}
                for(int i=0;i<files.Length;i++) {
                    StartFile(files[i]);
                    Progress=(i+1)*100/files.Length;
                }
                CheckSheet(true);
                uses.Poll(Data,Folder,DateTime.UtcNow);
                discover=DateTime.UtcNow.AddSeconds(1);
            } catch(Exception ex){Error(ex);NeedReload=true;}
            finally {Data.ClockSince=null;}
        }
        void Error(Exception ex) {
            Issue=ex is DirectoryNotFoundException?"Choose the ChatLogs folder in settings":
                ex is UnauthorizedAccessException?"Log access denied. Check settings":"Cannot read log. Retrying…";
        }
        void StartFile(string path) {
            FilePath=path;
            day=long.Parse(Path.GetFileName(path).Substring(5,8).Replace("-",""),CultureInfo.InvariantCulture)*10000000000L;
            tail=new byte[0];partial.SetLength(0);position=0;
            using(var s=Open(path)) Read(s);
            FilesRead++;
        }
        public void Poll(bool force) {
            if(NeedReload)return;
            try {
                if(FilePath!=null) {
                    using(var stream=Open(FilePath)) {
                        if(stream.Length<position){NeedReload=true;return;}
                        stream.Position=position-tail.Length;
                        for(int i=0;i<tail.Length;i++) if(stream.ReadByte()!=tail[i]){NeedReload=true;return;}
                        if(stream.Length>position)Read(stream);
                    }
                    Issue=null;
                }
                if(force||DateTime.UtcNow>=discover) {
                    discover=DateTime.UtcNow.AddSeconds(2);
                    var files=Paths();
                    if(FilePath==null && files.Length>0){NeedReload=true;return;}
                    foreach(var p in files)if(StringComparer.OrdinalIgnoreCase.Compare(p,FilePath)>0)StartFile(p);
                }
                CheckSheet(force);
                uses.Poll(Data,Folder,DateTime.UtcNow);
            } catch(Exception ex){Error(ex);NeedReload=true;}
        }
        // Bursts of combat lines usually share the same second.
        string lastStamp;
        string Stamp(byte[] src,int offset){
            if(lastStamp!=null){
                int i=0;while(i<17 && src[offset+i]==lastStamp[i])i++;
                if(i==17)return lastStamp;
            }
            return lastStamp=Encoding.ASCII.GetString(src,offset,17);
        }
        void Line(byte[] src,int offset,int count,long end) {
            if(count<30)return;
            if(src[offset]==0xef && src[offset+1]==0xbb && src[offset+2]==0xbf){offset+=3;count-=3;}
            if(src[offset+2]!='-' || src[offset+5]!='-' || src[offset+11]!=':' || src[offset+14]!=':' || (src[offset+17]!=9 && src[offset+17]!=32)) return;
            int last=offset+count;
            if(src[last-1]==13)last--;
            int p=offset+18;
            while(p<last && (src[p]==9||src[p]==32))p++;
            if(p==last)return;
            if(src[p]=='[' && last-p>16 && src[p+1]=='J' && src[p+2]=='S' && src[p+3]=='O' && src[p+4]=='N' &&
                src[p+5]==':' && (src[p+6]=='P' || src[p+6]=='E' || src[p+6]=='A' || src[p+6]=='D')){
                if(Data.Online)Data.Parse(Encoding.UTF8.GetString(src,p,last-p),day+end,Stamp(src,offset));
                return;
            }
            if(src[p]=='[' && last-p>9 && src[p+1]=='C' && src[p+2]=='o' && src[p+3]=='m' && src[p+4]=='b' &&
                src[p+5]=='a' && src[p+6]=='t' && src[p+7]==']') {
                if(!Data.Online || Data.Player==null)return;
                if(src[last-1]==')' && last-p>=11 && src[last-11]=='(' && src[last-10]=='F'){
                    Data.Parse(Encoding.UTF8.GetString(src,p,last-p),day+end,Stamp(src,offset));
                    return;
                }
                var hunt=Data.Player.Hunt;
                if(src[last-1]=='!' && last-p>Data.Recipient.Length){
                    var tailMarker=Data.Recipient;
                    int i=tailMarker.Length-1;
                    for(;i>=0 && src[last-tailMarker.Length+i]==tailMarker[i];i--){}
                    if(i<0)Data.Player.Effects.Read(Encoding.UTF8.GetString(src,p,last-p),Data.Player.Name,Stamp(src,offset));
                }
                var prefix=Data.CombatPrefix;
                int body=p+prefix.Length;
                if(body>=last) {hunt.Break();return;}
                for(int j=0;j<prefix.Length;j++)if(src[p+j]!=prefix[j]){hunt.Break();return;}
                string stamp=Stamp(src,offset);
                if(!Data.Recent(stamp) && Array.IndexOf(src,(byte)'#',body,last-body)<0){hunt.Break();return;}
                Data.SelfCombat(Encoding.UTF8.GetString(src,body,last-body),stamp);
                return;
            }
            if(src[p]!='*') {
                if(last-p<Start.Length+10)return;
                if(src[p+13]=='g'){
                    for(int j=0;j<FavorStart.Length;j++)if(src[p+j]!=FavorStart[j])return;
                    if(Data.Online)Data.Parse(Encoding.UTF8.GetString(src,p,last-p),day+end,Stamp(src,offset));
                    return;
                }
                for(int j=0;j<Start.Length;j++) if(src[p+j]!=Start[j])return;
                if(Array.IndexOf(src,(byte)'P',p+Start.Length,last-p-Start.Length)<0)return;
            }
            Data.Parse(Encoding.UTF8.GetString(src,p,last-p),day+end,Stamp(src,offset));
        }
        void Read(FileStream s) {
            long limit=s.Length;
            while(s.Position<limit) {
                long at=s.Position;
                int n=s.Read(buffer,0,(int)Math.Min(buffer.Length,limit-at));
                if(n<=0)break;
                int begin=0;
                while(begin<n) {
                    int nl=Array.IndexOf(buffer,(byte)10,begin,n-begin);
                    if(nl<0){partial.Write(buffer,begin,n-begin);break;}
                    if(partial.Length>0) {
                        partial.Write(buffer,begin,nl-begin);
                        Line(partial.GetBuffer(),0,(int)partial.Length,at+nl+1);partial.SetLength(0);
                    } else Line(buffer,begin,nl-begin,at+nl+1);
                    begin=nl+1;
                }
                if(partial.Length>1024*1024)partial.SetLength(0);
            }
            position=s.Position;
            tail=new byte[(int)Math.Min(80,position)];
            s.Position=position-tail.Length;
            for(int i=0;i<tail.Length;i++)tail[i]=(byte)s.ReadByte();
        }
    }
}
