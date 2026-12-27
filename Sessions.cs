using System;
using System.Collections.Generic;
using System.Linq;

namespace GorgonProdigy {
    // A manual session begins after a specific complete log record, even if the
    // next award has the same timestamp. Only these boundaries go in settings.
    public sealed class SessionStart {
        public string Player;
        public long LoginId,LoginSecond,AfterId,ClosedAt,StartedAt;
    }

    public sealed partial class Ledger {
        LoginSummary currentSession,lastAwardSession;
        int ordinal;
        internal event Action<Character,string,long> TokenEarned;
        internal event Action<Character,int,long> RecordBroken;
        long loginId,afterId;
        readonly Dictionary<long,SessionStart> replayStarts=new Dictionary<long,SessionStart>();

        void BeginSummary(long start,bool manual){
            ordinal++;
            foreach(var view in Player.Views){
                var run=new LoginSummary(start,manual,ordinal,loginId,manual?afterId:loginId);
                run.ReadName(Options,Player.Key);
                view.Sessions.Insert(0,run);
                if(view.Sessions.Count>LoginSummary.HistoryLimit)view.Sessions.RemoveAt(LoginSummary.HistoryLimit);
            }
            currentSession=Player.Sessions[0];
        }
        void BeginLogin(long id){
            loginId=id;
            lastAwardSession=null;
            replayStarts.Clear();
            foreach(var mark in Options.SessionStarts){
                if(mark!=null && mark.LoginId==id && mark.LoginSecond==LoginSecond &&
                    String.Equals(mark.Player,Player.Key,StringComparison.OrdinalIgnoreCase) &&
                    mark.ClosedAt>=LoginSecond && mark.StartedAt>=mark.ClosedAt &&
                    mark.StartedAt<=DateTime.MaxValue.Ticks/TimeSpan.TicksPerSecond)
                    replayStarts[mark.AfterId]=mark;
            }
            BeginSummary(LoginSecond,false);
            CheckSessionStart(id);
        }
        void CheckSessionStart(long id){
            afterId=id;
            SessionStart mark;
            if(replayStarts.TryGetValue(id,out mark)){
                replayStarts.Remove(id);
                SplitSession(mark);
            }
        }
        void SplitSession(SessionStart mark){
            // Resetting an empty timer should not fill history with empty sessions.
            lastFight=0;
            bool empty=Player.Combined.Sessions[0].Count==0 && Player.Loot.Last<=currentSession.AfterId;
            foreach(var view in Player.Views){
                if(empty)view.Sessions.RemoveAt(0);
                else {view.Sessions[0].FirstFive(view,mark.ClosedAt);view.Sessions[0].Finish(mark.ClosedAt);}
            }
            BeginSummary(mark.StartedAt,true);
        }
        internal bool NewSession(DateTime now,Func<bool> save){
            if(!Online || currentSession==null || !currentSession.Live)return false;
            long second=Math.Max(currentSession.Start,now.Ticks/TimeSpan.TicksPerSecond);
            var mark=new SessionStart{Player=Player.Key,LoginId=loginId,LoginSecond=LoginSecond,
                AfterId=afterId,ClosedAt=second,StartedAt=second};
            var original=Options.SessionStarts;
            var updated=new List<SessionStart>{mark};
            int kept=1;
            foreach(var prior in original){
                if(prior==null)continue;
                if(String.Equals(prior.Player,Player.Key,StringComparison.OrdinalIgnoreCase)){
                    if(prior.LoginId==loginId && prior.LoginSecond==LoginSecond && prior.AfterId==afterId){
                        mark.ClosedAt=prior.ClosedAt;
                        continue;
                    }
                    if(kept>=LoginSummary.HistoryLimit)continue;
                    kept++;
                }
                updated.Add(prior);
            }
            Options.SessionStarts=updated;
            bool saved=false;
            try{saved=save();}
            finally{if(!saved)Options.SessionStarts=original;}
            if(!saved)return false;
            SplitSession(mark);
            Version++;
            return true;
        }
    }

    // Store the counters, never a reference to a mutable skill from a later login.
    internal sealed class SessionGain {
        internal readonly string Name;
        internal long XP;
        internal int Tokens;
        internal SessionGain(string name){Name=name;}
    }

    internal enum SessionSort { XP, Tokens, Name }

    internal sealed partial class LoginSummary {
        internal const int HistoryLimit=20;
        internal readonly long Start;
        internal readonly bool Manual;
        internal long? End {get;private set;}
        internal bool Live {get{return !End.HasValue;}}
        readonly Dictionary<string,SessionGain> gains=new Dictionary<string,SessionGain>(StringComparer.OrdinalIgnoreCase);
        internal long XP {get;private set;}
        internal int Tokens {get;private set;}
        internal int Count {get{return gains.Count;}}

        internal LoginSummary(long start,bool manual,int ordinal,long login,long after){
            Start=lastActivity=start;Manual=manual;Ordinal=ordinal;LoginId=login;AfterId=after;
        }
        internal void Record(string name,long amount,bool token){
            SessionGain row;
            if(!gains.TryGetValue(name,out row))gains[name]=row=new SessionGain(name);
            XP+=amount;
            row.XP+=amount;
            if(token){Tokens++;row.Tokens++;}
        }
        internal void Finish(long end){
            // A second login without a logout gives no reliable end time.
            if(Live)End=end;
        }
        internal long? Seconds(DateTime now,bool pauseIdle=false){
            long through=End??(now.Ticks/TimeSpan.TicksPerSecond);
            if(Start<=0 || through<Start)return null;
            long elapsed=through-Start;
            return pauseIdle?Math.Max(0,elapsed-idle-Math.Max(0,through-lastActivity-IdleLimit)):elapsed;
        }
        internal static double Hourly(long xp,long seconds){return xp*3600.0/Math.Max(1L,seconds);}
        internal List<SessionGain> Rows(SessionSort order){
            var rows=gains.Values;
            if(order==SessionSort.Name)return rows.OrderBy(x=>x.Name,StringComparer.OrdinalIgnoreCase).ToList();
            var ranked=order==SessionSort.Tokens?rows.OrderByDescending(x=>x.Tokens).ThenByDescending(x=>x.XP):
                rows.OrderByDescending(x=>x.XP);
            return ranked.ThenBy(x=>x.Name,StringComparer.OrdinalIgnoreCase).ToList();
        }
    }
}
