using System;
using System.Collections.Generic;
using System.Linq;

namespace GorgonProdigy {
    // Log offsets distinguish two runs started in the same second.
    public sealed class SessionName {
        public string Player,Name;
        public long LoginId,AfterId,Start;
        public bool Manual;
    }

    internal sealed class DayTotal {
        internal readonly DateTime Date;
        internal long XP;
        internal int Tokens;
        internal DayTotal(DateTime date){Date=date;}
    }
    internal sealed class DailyHistory {
        readonly Dictionary<DateTime,DayTotal> days=new Dictionary<DateTime,DayTotal>();
        internal void Add(long when,long xp,bool token){
            if(when<=0)return;
            var date=new DateTime(when*TimeSpan.TicksPerSecond).Date;
            DayTotal row;
            if(!days.TryGetValue(date,out row))days[date]=row=new DayTotal(date);
            row.XP+=xp;
            if(token)row.Tokens++;
        }
        internal DayTotal[] Ending(DateTime day,int length){
            var results=new DayTotal[length];
            for(int i=0;i<length;i++){
                var date=day.Date.AddDays(i+1-length);
                if(!days.TryGetValue(date,out results[i]))results[i]=new DayTotal(date);
            }
            return results;
        }
    }

    internal enum EnemySort { PerKill, PerMinute, Kills }
    internal sealed class EnemyTotal {
        internal string Name,Area;
        internal int Kills,Timed;
        internal long XP,TimedXP,Seconds;
        internal double PerKill {get{return XP/(double)Kills;}}
        internal double? PerMinute {get{return Seconds==0?(double?)null:TimedXP*60.0/Seconds;}}
        internal double Value(EnemySort order){
            return order==EnemySort.PerMinute?PerMinute??0:order==EnemySort.Kills?Kills:PerKill;
        }
    }

    internal sealed class SkillPair {
        internal string Name;
        internal SessionGain Current,Earlier;
    }

    internal sealed partial class LoginSummary {
        internal readonly int Ordinal;
        internal readonly long LoginId,AfterId;
        internal string Name {get;private set;}
        internal const long IdleLimit=300;
        long lastActivity,idle;
        readonly Dictionary<string,EnemyTotal> enemies=new Dictionary<string,EnemyTotal>(StringComparer.OrdinalIgnoreCase);
        internal void Activity(long at){
            if(at<=lastActivity || !Live)return;
            idle+=Math.Max(0,at-lastActivity-IdleLimit);
            lastActivity=at;
        }
        internal bool Paused(DateTime now){
            return Live && Start>0 && now.Ticks/TimeSpan.TicksPerSecond-lastActivity>=IdleLimit;
        }

        bool Matches(SessionName mark,string player){
            return mark!=null && String.Equals(player,mark.Player,StringComparison.OrdinalIgnoreCase)
                && mark.LoginId==LoginId && mark.AfterId==AfterId && mark.Start==Start && mark.Manual==Manual;
        }
        internal void ReadName(Settings settings,string player){
            var mark=settings.SessionNames.FirstOrDefault(x=>Matches(x,player));
            Name=mark==null?"":mark.Name??"";
        }
        internal bool Rename(Settings settings,Character owner,string text,Func<bool> save){
            if(!owner.Views.Any(v=>v.Sessions.Contains(this)))return false;
            string name=text.Trim();
            if(name.Length>40 || name.Any(Char.IsControl))return false;
            var original=settings.SessionNames;
            var updated=new List<SessionName>();
            if(name.Length!=0)updated.Add(new SessionName{Player=owner.Key,Name=name,LoginId=LoginId,
                AfterId=AfterId,Start=Start,Manual=Manual});
            foreach(var mark in original){
                if(mark==null || Matches(mark,owner.Key))continue;
                if(!String.Equals(mark.Player,owner.Key,StringComparison.OrdinalIgnoreCase) ||
                    owner.Sessions.Any(x=>x.Matches(mark,owner.Key)))updated.Add(mark);
            }
            settings.SessionNames=updated;
            bool saved=false;
            try{saved=save();}
            finally{if(!saved)settings.SessionNames=original;}
            if(saved)foreach(var view in owner.Views)foreach(var run in view.Sessions)if(run.Ordinal==Ordinal)run.Name=name;
            return saved;
        }

        // XP precedes its fatality. A saved reset can fall between those lines
        // on replay. Credit the earning run, excluding batches split across runs.
        internal bool AddKill(Kill hit,int mode=0){
            long amount=0;
            foreach(var gain in hit.Gains){
                if(mode!=2 && gain.Prodigy!=(mode==0))continue;
                if(gain.Run!=Ordinal)return false;
                amount+=gain.XP;
            }
            if(amount==0)return false;
            string key=hit.Enemy+"\t"+hit.Area;
            EnemyTotal row;
            if(!enemies.TryGetValue(key,out row))
                enemies[key]=row=new EnemyTotal{Name=hit.Enemy,Area=hit.Area};
            row.XP+=amount;row.Kills++;
            if(hit.FirstHit>=Start && hit.FirstHit>0 && hit.At>hit.FirstHit && (!End.HasValue || End==0 || hit.At<=End)){
                row.Seconds+=hit.At-hit.FirstHit;row.TimedXP+=amount;row.Timed++;
            }
            return true;
        }
        internal List<EnemyTotal> Enemies(EnemySort order){
            return enemies.Values.OrderByDescending(x=>x.Value(order)).ThenByDescending(x=>x.XP)
                .ThenBy(x=>x.Name,StringComparer.OrdinalIgnoreCase).ThenBy(x=>x.Area,StringComparer.OrdinalIgnoreCase).ToList();
        }
        internal List<SkillPair> Compare(LoginSummary earlier){
            var results=new List<SkillPair>();
            foreach(string name in gains.Keys.Union(earlier.gains.Keys,StringComparer.OrdinalIgnoreCase)){
                SessionGain a,b;
                gains.TryGetValue(name,out a);
                earlier.gains.TryGetValue(name,out b);
                results.Add(new SkillPair{Name=name,Current=a??new SessionGain(name),Earlier=b??new SessionGain(name)});
            }
            return results.OrderByDescending(x=>x.Current.XP).ThenByDescending(x=>x.Earlier.XP)
                .ThenBy(x=>x.Name,StringComparer.OrdinalIgnoreCase).ToList();
        }
    }
}
