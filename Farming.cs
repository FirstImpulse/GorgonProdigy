using System;
using System.Collections.Generic;
using System.Linq;

namespace GorgonProdigy {
    public sealed partial class Skill {
        public int GoalEarned {get;private set;}
        internal int GoalDone {get{return Math.Min(GoalEarned,Pref.GoalTokens);}}
        internal void SetGoal(Settings settings,int target,bool restart){
            if(target<0 || target>9999)throw new ArgumentOutOfRangeException("target");
            if(restart || target==0 || Pref.GoalTokens<=0){
                GoalEarned=0;Pref.GoalAfter=LastId;
            }
            Pref.GoalTokens=target;
            SaveSetting(settings);
        }
        internal bool RestoreGoal(int target,long after){
            if(Pref.GoalTokens!=0)return false;
            Pref.GoalTokens=target;Pref.GoalAfter=after;GoalEarned=history.Count(g=>g.Token && g.Id>after);
            return true;
        }
        internal double GoalETA(Ledger data,DateTime now,int minutes){
            int left=Pref.GoalTokens-GoalDone;
            if(left<=0)return 0;
            var rate=Measure(data,now,minutes);
            return rate.PerHour>0?(left*Target-Current)*3600.0/rate.PerHour:double.NaN;
        }
    }

    public sealed class PinProfile {
        public string Player,Name;
        public List<string> Pins=new List<string>();
        internal bool Matches(Character owner,Settings settings){
            return Player==owner.Key && Pins.Count>0 &&
                owner.Tracked.Where(s=>owner.Pinned(s,settings)).OrderBy(n=>n)
                .SequenceEqual(Pins.OrderBy(n=>n),StringComparer.OrdinalIgnoreCase);
        }
        internal bool Apply(Character owner,Settings settings){
            if(owner==null || owner.Key!=Player || Pins.Count==0 || Pins.Except(owner.Tracked,StringComparer.OrdinalIgnoreCase).Any())return false;
            foreach(var s in owner.Tracked)owner.Pin(s,Pins.Contains(s,StringComparer.OrdinalIgnoreCase),settings);
            return true;
        }
    }

    // Keep closed visits separate from the visit in progress. A missing logout
    // must never charge the next login's time to the previous area.
    internal sealed class AreaResult {
        internal string Name;
        internal long Seconds,XP;
        internal int Visits,Tokens;
        internal double Rate {get{return XP*3600d/Seconds;}}
        internal double TokenRate {get{return Tokens*3600d/Seconds;}}
    }
    internal sealed class AreaBook {
        sealed class Visit {
            public string Name;
            public long Start,Last,Time;
            public int Visits;
            public readonly Dictionary<string,SessionGain> Skills=new Dictionary<string,SessionGain>(StringComparer.OrdinalIgnoreCase);
            public void Add(string skill,long xp,int tokens){
                SessionGain g;
                if(!Skills.TryGetValue(skill,out g))Skills[skill]=g=new SessionGain(skill);
                g.XP+=xp;g.Tokens+=tokens;
            }
        }
        Visit here;
        readonly Dictionary<string,Visit> past=new Dictionary<string,Visit>(StringComparer.OrdinalIgnoreCase);
        internal void Enter(string name,long when){
            if(here!=null && when>here.Start && when>=here.Last){
                Visit prior;
                if(!past.TryGetValue(here.Name,out prior))past[here.Name]=prior=new Visit{Name=here.Name};
                prior.Time+=when-here.Start;prior.Visits++;
                foreach(var g in here.Skills.Values)prior.Add(g.Name,g.XP,g.Tokens);
            }
            here=when<=0 || String.IsNullOrWhiteSpace(name)?null:new Visit{Name=name,Start=when};
        }
        internal void Record(string skill,long when,long xp,bool token){
            if(here==null || when<here.Start)return;
            here.Last=Math.Max(here.Last,when);
            here.Add(skill,xp,token?1:0);
        }
        internal List<AreaResult> Rank(long now,string skill,bool byTokens){
            var rows=new Dictionary<string,AreaResult>(StringComparer.OrdinalIgnoreCase);
            foreach(var v in past.Values.Concat(new[]{here})){
                if(v==null || (v==here && (now<=v.Start || now<v.Last)))continue;
                AreaResult row;
                if(!rows.TryGetValue(v.Name,out row))rows[v.Name]=row=new AreaResult{Name=v.Name};
                row.Seconds+=v==here?now-v.Start:v.Time;
                row.Visits+=v==here?1:v.Visits;
                foreach(var g in v.Skills.Values){
                    if(skill!=null && g.Name!=skill)continue;
                    row.XP+=g.XP;row.Tokens+=g.Tokens;
                }
            }
            return rows.Values.Where(x=>x.XP>0 && x.Seconds>0)
                .OrderByDescending(x=>byTokens?x.TokenRate:x.Rate).ThenByDescending(x=>x.XP).ThenBy(x=>x.Name).ToList();
        }
    }

    internal sealed class Earnings {
        internal long Login,Total,LastId;
        internal int Session;
        readonly SkillPace paceHistory=new SkillPace();
        readonly List<Gain> awards=new List<Gain>();
        internal long Since(long since){
            long result=0;
            for(int i=awards.Count-1;i>=0 && awards[i].When>since;i--)result+=awards[i].XP;
            return result;
        }
        internal void Add(int session,long id,long at,long xp){
            if(Session!=session){paceHistory.Clear();Login=0;Session=session;}
            Login+=xp;Total+=xp;LastId=id;
            paceHistory.Add(at,xp);
            awards.Add(new Gain(id,xp,false,at));
        }
        internal double Rate(Ledger ledger,long now,int minutes){
            if(Session!=ledger.Session || !ledger.Online || ledger.LoginSecond<=0 || now<ledger.LoginSecond)return 0;
            return paceHistory.Read(ledger.LoginSecond,now,minutes,ledger.Options.ActiveRates).PerHour;
        }
    }
    public sealed partial class Ledger {
        void RecordAward(string name,long amount,bool prodigy,bool token,long id,long when){
            Player.Events.MatchXP(name,amount,when);
            Player.Journal.Add(new FieldGain{At=when,Session=currentSession.AfterId,Visit=Player.Visit,
                Area=Player.Hunt.Area,Skill=name,XP=amount,Token=token});
            lastAwardSession=currentSession;
            foreach(var view in Player.Views){
                if(view.Mode!=2 && prodigy!=(view.Mode==0))continue;
                var run=view.Sessions[0];
                run.Activity(when);
                run.Record(name,amount,token);
                view.Areas.Record(name,when,amount,token);
                view.Days.Add(when,amount,token);
                if(view.Mode==1){
                    Earnings earnings;
                    if(!view.Earned.TryGetValue(name,out earnings))view.Earned[name]=earnings=new Earnings();
                    earnings.Add(Session,id,when,amount);
                }
                if(run.Sample(name,amount,when,view) && RecordBroken!=null)RecordBroken(Player,view.Mode,when);
            }
            CheckSessionStart(id);
        }
    }
    public sealed partial class Character : XPHistory {
        internal readonly XPHistory Regular=new XPHistory(1),Combined=new XPHistory(2);
        XPHistory[] views;
        internal XPHistory[] Views {get{return views??(views=new XPHistory[]{this,Regular,Combined});}}
        internal IEnumerable<string> Tracked {get{return Skills.Keys.Union(Regular.Earned.Keys,StringComparer.OrdinalIgnoreCase);}}
        // Keep earlier leveling gains in session history when a skill moves on to Prodigy.
        internal bool Leveling(string name){return Regular.Earned.ContainsKey(name) && !Skills.ContainsKey(name);}
        internal bool Pinned(string name,Settings settings){
            Skill skill;
            if(Skills.TryGetValue(name,out skill))return skill.Pref.Pinned;
            return settings.Skills.Any(p=>p.Player==Key && p.Name==name && p.Pinned);
        }
        internal void Pin(string name,bool pin,Settings settings){
            if(Pinned(name,settings)==pin)return;
            Skill skill;
            if(!Skills.TryGetValue(name,out skill))skill=new Skill(name,Key,settings);
            skill.Pref.Pinned=pin;skill.SaveSetting(settings);
        }
    }
    public class XPHistory {
        internal readonly int Mode;
        internal XPHistory(int mode=0){Mode=mode;}
        internal readonly Dictionary<string,Earnings> Earned=new Dictionary<string,Earnings>(StringComparer.OrdinalIgnoreCase);
        internal readonly List<LoginSummary> Sessions=new List<LoginSummary>();
        internal readonly DailyHistory Days=new DailyHistory();
        internal readonly AreaBook Areas=new AreaBook();
        internal long BestFive;
        internal readonly Dictionary<string,long> SkillBests=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
        internal long Best(string name){
            long amount;
            return name==null?BestFive:SkillBests.TryGetValue(name,out amount)?amount:0;
        }
    }

    internal sealed partial class LoginSummary {
        // One sample per skill per second. Keep only the graph horizon plus the
        // trailing minute needed for the first point on the longest graph.
        internal sealed class Trace {
            struct Dot {
                internal long When,XP;
                internal Dot(long at,long amount){When=at;XP=amount;}
            }
            readonly List<Dot> dots=new List<Dot>();
            int first,five;
            long sum;
            internal long Peak {get;private set;}
            internal void Add(long at,long amount,long start){
                int end=dots.Count-1;
                if(end>=0 && at<dots[end].When)at=dots[end].When;
                if(end>=0 && dots[end].When==at)dots[end]=new Dot(at,dots[end].XP+amount);
                else dots.Add(new Dot(at,amount));
                sum+=amount;
                while(five<dots.Count && dots[five].When<=at-300)sum-=dots[five++].XP;
                if(at>=start+300)Peak=Math.Max(Peak,sum);
                while(first<dots.Count && dots[first].When<at-3660)first++;
                if(first>=512){dots.RemoveRange(0,first);five-=first;first=0;}
            }
            internal long Window(long from,long through){
                long total=0;
                for(int i=dots.Count-1;i>=first && dots[i].When>from;i--)
                    if(dots[i].When<=through)total+=dots[i].XP;
                return total;
            }
            internal long[] Points(long through,int minutes){
                long[] values=new long[121];
                int left=first,right=first;
                long sumXP=0;
                for(int i=0;i<values.Length;i++){
                    long at=through-(120-i)*minutes*60L/120;
                    while(right<dots.Count && dots[right].When<=at)sumXP+=dots[right++].XP;
                    while(left<right && dots[left].When<=at-60)sumXP-=dots[left++].XP;
                    values[i]=sumXP*60;
                }
                return values;
            }
        }
        readonly Dictionary<string,Trace> traces=new Dictionary<string,Trace>(StringComparer.OrdinalIgnoreCase);
        readonly Trace totalTrace=new Trace();
        bool firstWindow;
        internal Trace Trend(string name){
            Trace trace;
            return name==null?totalTrace:traces.TryGetValue(name,out trace)?trace:null;
        }
        internal bool FirstFive(XPHistory owner,long at){
            if(firstWindow || Start<=0 || at<Start+300)return false;
            firstWindow=true;
            long before=owner.BestFive;
            owner.BestFive=Math.Max(before,totalTrace.Window(Start-1,Start+300));
            foreach(var p in traces)
                owner.SkillBests[p.Key]=Math.Max(owner.Best(p.Key),p.Value.Window(Start-1,Start+300));
            return owner.BestFive>before;
        }
        internal bool Sample(string name,long amount,long at,XPHistory owner){
            if(Start<=0 || at<Start)return false;
            long previous=owner.BestFive;
            if(at>Start+300)FirstFive(owner,at);
            Trace line;
            if(!traces.TryGetValue(name,out line))traces[name]=line=new Trace();
            line.Add(at,amount,Start);
            totalTrace.Add(at,amount,Start);
            owner.BestFive=Math.Max(owner.BestFive,totalTrace.Peak);
            owner.SkillBests[name]=Math.Max(owner.Best(name),line.Peak);
            return owner.BestFive>previous && totalTrace.Peak==owner.BestFive;
        }
    }
}
