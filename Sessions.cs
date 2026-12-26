using System;
using System.Collections.Generic;
using System.Linq;

namespace GorgonProdigy {
    // Store the counters, never a reference to a mutable skill from a later login.
    internal sealed class SessionGain {
        internal readonly string Name;
        internal long XP;
        internal int Tokens;
        internal SessionGain(string name){Name=name;}
    }

    internal enum SessionSort { XP, Tokens, Name }

    internal sealed class LoginSummary {
        internal const int HistoryLimit=20;
        internal readonly long Start;
        internal long? End {get;private set;}
        internal bool Live {get{return !End.HasValue;}}
        readonly Dictionary<string,SessionGain> gains=new Dictionary<string,SessionGain>(StringComparer.OrdinalIgnoreCase);
        internal long XP {get;private set;}
        internal int Tokens {get;private set;}
        internal int Count {get{return gains.Count;}}

        internal LoginSummary(long start){Start=start;}
        internal void Record(Skill skill){
            SessionGain row;
            if(!gains.TryGetValue(skill.Name,out row))
                gains[skill.Name]=row=new SessionGain(skill.Name);
            XP+=skill.LoginXP-row.XP;
            Tokens+=skill.LoginTokens-row.Tokens;
            row.XP=skill.LoginXP;
            row.Tokens=skill.LoginTokens;
        }
        internal void Finish(long end){
            // A second login without a logout gives no reliable end time.
            if(Live)End=end;
        }
        internal long? Seconds(DateTime now){
            long through=End??(now.Ticks/TimeSpan.TicksPerSecond);
            if(Start<=0 || through<Start)return null;
            return through-Start;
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
