using System;
using System.Collections.Generic;
using System.Linq;

namespace GorgonProdigy {
    internal struct FieldGain {
        internal long At,Session,XP;
        internal int Visit;
        internal string Skill,Area;
        internal bool Token;
    }
    public sealed partial class Character {
        internal int Visit;
        internal long LastVisitAt;
        internal readonly List<FieldGain> Journal=new List<FieldGain>();
    }
    internal sealed class FarmEstimate {
        internal string Mob,Area;
        internal int Coverage,Sample;
        internal double Seconds,ExpectedXP,PerHour,Kills;
        internal long Units;
        internal static List<FarmEstimate> Rank(IEnumerable<LootEvent> entries,Dictionary<int,long> goals,bool areas){
            var result=new List<FarmEstimate>();
            if(goals.Count==0)return result;
            var groups=entries.Where(x=>x.Verified).GroupBy(x=>new{x.Area,Mob=areas?"":x.Mob});
            foreach(var g in groups){
                var yields=g.Where(x=>x.Pickup && goals.ContainsKey(x.Type)).GroupBy(x=>x.Type).ToDictionary(s=>s.Key,s=>s.Sum(x=>(long)x.Quantity));
                if(yields.Count==0)continue;
                var totals=new LootStats(g);
                double factor=yields.Max(kv=>Math.Max(0,goals[kv.Key])/(double)kv.Value);
                result.Add(new FarmEstimate{Mob=g.Key.Mob,Area=g.Key.Area,Coverage=yields.Count,Sample=totals.Kills,
                    Seconds=totals.Seconds>0?totals.Seconds*factor:double.NaN,Kills=Math.Ceiling(totals.Kills*factor),
                    ExpectedXP=Math.Round(totals.XP*factor),Units=yields.Values.Sum(),
                    PerHour=totals.Seconds>0?yields.Values.Sum()*3600.0/totals.Seconds:0});
            }
            return result.OrderByDescending(x=>x.Coverage).ThenBy(x=>double.IsNaN(x.Seconds)?double.MaxValue:x.Seconds)
                .ThenByDescending(x=>x.Sample).ToList();
        }
    }
    internal sealed class AreaIntel {
        internal string Name;
        internal int Sessions;
        internal long Best;
        internal List<string> Skills,Valuable,Wishlist,Loadout;
        internal List<LootEvent> Rows;
        internal static AreaIntel Build(Character owner,string area,IEnumerable<LootGoal> goals,Market prices=null){
            var rows=owner.Loot.Entries.Where(x=>x.Verified && x.Area==area).ToList();
            var gains=owner.Journal.Where(x=>x.Area==area).ToList();
            var types=new HashSet<int>(rows.Where(x=>x.Pickup).Select(x=>x.Type));
            var result=new AreaIntel{Name=area,Rows=rows,Sessions=gains.Select(x=>x.Session).Union(rows.Select(x=>x.Session)).Count(),
                Skills=gains.GroupBy(x=>x.Skill).OrderByDescending(g=>g.Sum(x=>x.XP)).Select(g=>g.Key).Take(4).ToList(),
                Wishlist=goals.Where(g=>types.Contains(g.Type) && owner.Loot.Count(g)<g.Amount).Select(g=>g.Name).Distinct().ToList(),
                Valuable=rows.Where(x=>x.Pickup).GroupBy(x=>x.Mob).OrderByDescending(g=>g.Sum(x=>x.Worth(prices))).Select(g=>g.Key).Take(3).ToList()};
            // Recommend skills that actually earned XP together in the best window.
            int bestVisit=-1;long bestSession=-1,bestEnd=0;
            foreach(var visit in gains.GroupBy(x=>new{x.Visit,x.Session})){
                var q=new Queue<FieldGain>();long total=0;
                foreach(var x in visit){
                    q.Enqueue(x);total+=x.XP;
                    while(q.Count>0 && q.Peek().At<=x.At-300)total-=q.Dequeue().XP;
                    if(total>result.Best){
                        result.Best=total;bestVisit=x.Visit;bestSession=x.Session;bestEnd=x.At;
                    }
                }
            }
            result.Loadout=gains.Where(x=>x.Visit==bestVisit && x.Session==bestSession && x.At>bestEnd-300 && x.At<=bestEnd)
                .GroupBy(g=>g.Skill).OrderByDescending(g=>g.Sum(x=>x.XP)).Select(g=>g.Key).Take(2).ToList();
            return result;
        }
    }
    internal sealed class FarmPeriod {
        internal long XP,Tokens,Units;
        internal int Kills;
        internal double Value;
        internal static FarmPeriod[] Bins(IEnumerable<FieldGain> gains,IEnumerable<LootEvent> rows,long start,long length,int count,Market prices=null){
            var bins=Enumerable.Range(0,count).Select(n=>new FarmPeriod()).ToArray();
            foreach(var g in gains){
                long n=(g.At-start)/length;
                if(g.At<start || n>=count)continue;
                bins[n].XP+=g.XP;if(g.Token)bins[n].Tokens++;
            }
            var seen=new HashSet<long>();
            foreach(var row in rows){
                if(!row.Verified || row.At<start)continue;
                long n=(row.At-start)/length;
                if(n>=count)continue;
                if(seen.Add(row.Source))bins[n].Kills++;
                if(row.Pickup){bins[n].Value+=row.Worth(prices);bins[n].Units+=row.Quantity;}
            }
            return bins;
        }
        internal static List<string> Route(IEnumerable<FieldGain> gains,IEnumerable<LootEvent> rows){
            var result=new List<string>();
            foreach(var x in gains.Select(g=>new{g.Area,g.At}).Concat(rows.Select(r=>new{r.Area,r.At})).OrderBy(r=>r.At)){
                if(!String.IsNullOrWhiteSpace(x.Area) && x.Area!=result.LastOrDefault())result.Add(x.Area);
            }
            return result;
        }
    }
    internal sealed class TickerLine {
        internal string Name,Flags;
        internal int Type;
        internal long At,Quantity;
        internal double Value;
        internal static void Push(List<TickerLine> list,LootEvent row,bool wished,FieldOptions opt,Market prices=null){
            if(!row.Verified || !row.Pickup || opt.OnlyWishlist && !wished)return;
            var last=list.FirstOrDefault();
            if(last==null || last.Type!=row.Type || last.Name!=row.Name || last.Flags!=row.Flags || row.At-last.At>opt.FadeSeconds){
                list.Insert(0,last=new TickerLine{Type=row.Type,Name=row.Name,Flags=row.Flags});
                if(list.Count>16)list.RemoveAt(16);
            }
            last.At=row.At;last.Quantity+=row.Quantity;last.Value+=row.Worth(prices);
        }
    }
}
