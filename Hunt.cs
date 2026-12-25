using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace GorgonProdigy {
    public sealed class Reward {
        public string Skill;
        public long XP;
        public bool Prodigy;
        public Reward(string name,long amount,bool prodigy) {Skill=name;XP=amount;Prodigy=prodigy;}
        public long? KillsLeft(Character character){
            Skill skill;
            if(!Prodigy || XP<=0 || character==null || !character.Skills.TryGetValue(Skill,out skill) ||
                skill.Conflict || skill.Target<=skill.Current)return null;
            return 1+(skill.Target-skill.Current-1)/XP;
        }
    }
    // Treat misses and provisional readings separately. Use elapsed time even if
    // recognition temporarily stops, and never accept a single stray frame.
    public sealed class TargetLock {
        string current,proposed;
        int repeats;
        long seen,attempt;
        public void Clear(){current=proposed=null;repeats=0;}
        public string At(long ms){
            if(ms-seen>=3000)current=null;
            return current;
        }
        public void Observe(string name,bool known,long ms) {
            if(name==null){proposed=null;repeats=0;return;}
            if(name==proposed && ms-attempt<1400)repeats++;
            else {proposed=name;repeats=1;}
            attempt=ms;
            if(name==At(ms) || repeats>=(known?2:3)){current=name;seen=ms;}
        }
    }
    public sealed class Kill {
        public string Enemy,Area,Id,Stamp;
        public List<Reward> Gains=new List<Reward>();
    }
    public sealed class Prediction {
        public string Name,Area;
        public int Samples;
        public List<Reward> Gains=new List<Reward>();
    }
    public sealed class Hunt {
        // The direct final blow follows the skill awards in the English daily log.
        // Keep only adjacent, same-second batches, and reject a duplicate skill in a batch.
        const int Limit=8;
        static readonly Regex Hit=new Regex(@"^.+? on (.+?) #(\d+)(?:!| \(CRIT!\))\s+Dmg:\s+(.+)$",RegexOptions.Compiled);
        static readonly Regex Ordinary=new Regex(@"^\[Status\] You earned ([\d,]+) XP (?:and reached level [\d,]+ )?in (.+?)[.!]$",RegexOptions.Compiled);
        static readonly HashSet<string> Eligible=new HashSet<string>(("Animal Handling|Archery|Armor Patching|Bard|Battle Chemistry|Cow|Crossbow|Deer|Druid|Endurance|Fairy Magic|Fire Magic|First Aid|Giant Bat|Hammer|Hardcore Living|Ice Magic|Knife Fighting|Mentalism|Necromancy|Pig|Priest|Psychology|Rabbit|Shield|Sigil Scripting|Spider|Spirit Fox|Staff|Survival Instincts|Sword|Unarmed|Vampirism|Warden|Weather Witching|Lycanthropy").Split('|'),StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string,List<Kill>> samples=new Dictionary<string,List<Kill>>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string,string> known=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        readonly List<Reward> pending=new List<Reward>();
        string pendingStamp;
        bool ambiguous;
        public int Recorded,Finishes;
        public string Area="";
        public Kill LastKill,LastHit;
        public void Reset(string area) {
            Area=area??"";LastHit=null;LastKill=null;Break();
        }
        public void Break() {pending.Clear();pendingStamp=null;ambiguous=false;}
        public void OrdinaryAward(string body,string stamp) {
            var m=Ordinary.Match(body);
            long xp;
            if(m.Success && Eligible.Contains(m.Groups[2].Value) && long.TryParse(m.Groups[1].Value.Replace(",",""),out xp) && xp>0)
                Collect(m.Groups[2].Value,xp,false,stamp);
            else Break();
        }
        public void Collect(string skill,long xp,bool prodigy,string stamp) {
            if(stamp!=pendingStamp){Break();pendingStamp=stamp;}
            if(pending.Count>=16 || pending.Any(g=>g.Skill==skill)){ambiguous=true;return;}
            pending.Add(new Reward(skill,xp,prodigy));
        }
        public void Combat(string attack,string stamp) {
            var m=Hit.Match(attack);
            if(m.Success) {
                var hit=new Kill{Enemy=m.Groups[1].Value,Id=m.Groups[2].Value,Area=Area,Stamp=stamp};
                string key=Normalize(hit.Enemy);
                if(key.Length>0 && !known.ContainsKey(key))known[key]=hit.Enemy;
                if(attack.EndsWith("(FATALITY!)",StringComparison.Ordinal)){
                    Finishes++;
                    if(pendingStamp==stamp && pending.Count>0 && !ambiguous) {
                        hit.Gains.AddRange(pending);
                        Remember(hit.Enemy,hit);
                        if(Area.Length>0)Remember(hit.Enemy+"\t"+Area,hit);
                        Recorded++;
                    }
                    LastKill=hit;
                    if(LastHit!=null && LastHit.Id==hit.Id)LastHit=null;
                } else LastHit=hit;
            }
            Break();
        }
        void Remember(string key,Kill k) {
            List<Kill> queue;
            if(!samples.TryGetValue(key,out queue))samples[key]=queue=new List<Kill>();
            if(queue.Count==Limit)queue.RemoveAt(0);
            queue.Add(k);
        }
        public Prediction Estimate(string enemy) {
            var result=new Prediction{Name=enemy};
            List<Kill> queue;
            if(Area.Length>0 && samples.TryGetValue(enemy+"\t"+Area,out queue))result.Area=Area;
            else if(!samples.TryGetValue(enemy,out queue))return result;
            result.Samples=queue.Count;
            var grants=queue.SelectMany(k=>k.Gains).ToList();
            foreach(var group in grants.GroupBy(g=>g.Skill)) {
                // If a skill has transitioned into Prodigy, use only the newer XP type.
                bool prodigy=group.Last().Prodigy;
                var sorted=group.Where(x=>x.Prodigy==prodigy).Select(x=>x.XP).OrderBy(x=>x).ToList();
                long median=(sorted[(sorted.Count-1)/2]+sorted[sorted.Count/2]+1)/2;
                result.Gains.Add(new Reward(group.Key,median,prodigy));
            }
            result.Gains=result.Gains.OrderByDescending(g=>g.XP).ToList();
            return result;
        }
        static string Normalize(string s) {
            var sb=new StringBuilder();
            foreach(char c in s)if(char.IsLetter(c))sb.Append(char.ToLowerInvariant(c));
            // In serif fonts Windows OCR can read the "kin" ending as "ldn".
            return sb.ToString().Replace("ldn","kin");
        }
        // Compare OCR output to names already present in this character's combat log.
        // Prefer an exact key. Permit only a small, unambiguous spelling error.
        public string Identify(string raw) {
            if(String.IsNullOrWhiteSpace(raw) || raw.Length>100)return null;
            string key=Normalize(Regex.Replace(raw,@"\b(?:level|lv|lvl)\.?\s*\d+\b","",RegexOptions.IgnoreCase));
            string name;
            if(known.TryGetValue(key,out name))return name;
            if(key.Length<6)return null;
            int allowed=key.Length>=13?2:1,best=allowed+1;
            string match=null;
            foreach(var pair in known) {
                if(Math.Abs(pair.Key.Length-key.Length)>allowed)continue;
                int cost=Distance(key,pair.Key);
                if(cost<best){best=cost;match=pair.Value;}
                else if(cost==best)match=null;
            }
            return best<=allowed?match:null;
        }
        static int Distance(string a,string b) {
            int[] row=new int[b.Length+1];
            for(int j=0;j<=b.Length;j++)row[j]=j;
            for(int i=1;i<=a.Length;i++) {
                int prev=row[0];row[0]=i;
                for(int j=1;j<=b.Length;j++) {
                    int old=row[j];
                    row[j]=Math.Min(Math.Min(row[j]+1,row[j-1]+1),prev+(a[i-1]==b[j-1]?0:1));prev=old;
                }
            }
            return row[b.Length];
        }
    }
}
