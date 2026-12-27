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
        internal int Run,Samples;
        public Reward(string name,long amount,bool prodigy) {Skill=name;XP=amount;Prodigy=prodigy;}
        public long? KillsLeft(Character character){
            Skill skill;
            if(!Prodigy || XP<=0 || character==null || !character.Skills.TryGetValue(Skill,out skill) ||
                skill.NeedsBalance || skill.Conflict || skill.Target<=skill.Current)return null;
            return 1+(skill.Target-skill.Current-1)/XP;
        }
    }
    // A blank frame does not erase useful evidence. Two independent renderings
    // of a known name can agree before the next 320 ms update.
    public sealed class TargetLock {
        string current;
        readonly Queue<KeyValuePair<long,string>> reads=new Queue<KeyValuePair<long,string>>();
        long seen;
        public void Clear(){current=null;reads.Clear();}
        public bool Fresh(long ms){return At(ms)!=null && ms-seen<950;}
        public string At(long ms){
            if(ms-seen>=3000)current=null;
            return current;
        }
        public void Observe(string name,bool known,long ms,bool agreement=false) {
            while(reads.Count>0 && ms-reads.Peek().Key>=2200)reads.Dequeue();
            if(name==null)return;
            reads.Enqueue(new KeyValuePair<long,string>(ms,name));
            if(name==At(ms) || (known && agreement) ||
                reads.Count(r=>String.Equals(name,r.Value,StringComparison.OrdinalIgnoreCase))>=(known?2:3)){
                if(current!=name)reads.Clear();
                current=name;seen=ms;
            }
        }
    }
    public sealed class Kill {
        public string Enemy,Area,Id,Stamp;
        internal long At,FirstHit;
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
        internal static readonly Regex Hit=new Regex(@"^.+? on (.+?) #(\d+)(?:!| \(CRIT!\))\s+Dmg:\s+(.+)$",RegexOptions.Compiled);
        static readonly Regex Ordinary=new Regex(@"^\[Status\] You earned ([\d,]+) XP (?:and reached level (?<rank>[\d,]+) )?in (.+?)[.!]$",RegexOptions.Compiled);
        internal static IEnumerable<string> ProdigySkills {get{return Eligible;}}
        internal static bool SupportsProdigy(string name){return Eligible.Contains(name);}
        static readonly HashSet<string> Eligible=new HashSet<string>(("Animal Handling|Archery|Armor Patching|Bard|Battle Chemistry|Cow|Crossbow|Deer|Druid|Endurance|Fairy Magic|Fire Magic|First Aid|Giant Bat|Hammer|Hardcore Living|Ice Magic|Knife Fighting|Mentalism|Necromancy|Pig|Priest|Psychology|Rabbit|Shield|Sigil Scripting|Spider|Spirit Fox|Staff|Survival Instincts|Sword|Unarmed|Vampirism|Warden|Weather Witching|Lycanthropy").Split('|'),StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string,Dictionary<string,Queue<Reward>>> history=new Dictionary<string,Dictionary<string,Queue<Reward>>>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string,List<Kill>> samples=new Dictionary<string,List<Kill>>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string,string> known=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        readonly List<Reward> pending=new List<Reward>();
        readonly Dictionary<string,Kill> engaged=new Dictionary<string,Kill>();
        string pendingStamp;
        bool ambiguous;
        public int Recorded,Finishes;
        public string Area="";
        public Kill LastKill,LastHit;
        public bool KnownEnemy(string name) {
            string found;
            return !String.IsNullOrEmpty(name) && known.TryGetValue(Normalize(name),out found) && String.Equals(found,name,StringComparison.OrdinalIgnoreCase);
        }
        public static bool Fragment(string shorter,string longer){
            return !String.IsNullOrEmpty(shorter) && !String.IsNullOrEmpty(longer) &&
                (longer.StartsWith(shorter+" ",StringComparison.OrdinalIgnoreCase) ||
                 longer.EndsWith(" "+shorter,StringComparison.OrdinalIgnoreCase));
        }
        public string ReadName(string[] lines){
            string best=null;
            for(int i=0;i<lines.Length;i++){
                if(i+1<lines.Length){
                    string joined=lines[i]+" "+lines[i+1];
                    if(KnownEnemy(joined))return joined;
                }
                string option=Identify(lines[i]);
                if(option!=null && (best==null || Fragment(best,option)))best=option;
            }
            return best;
        }
        public static string ChooseName(string a,string b,string prior,string hint){
            if(a==null || a==b)return b;
            if(b==null)return a;
            if(Fragment(a,b))return b;
            if(Fragment(b,a))return a;
            if(a==hint || b==hint)return hint;
            return b==prior?b:a;
        }
        public void Reset(string area) {
            Area=area??"";LastHit=null;LastKill=null;engaged.Clear();Break();
        }
        public void Break() {pending.Clear();pendingStamp=null;ambiguous=false;}
        internal bool OrdinaryAward(string body,string stamp,CombatClock clock,Character player,int run,out string name,out long xp) {
            var m=Ordinary.Match(body);
            name=null;xp=0;
            if(!m.Success || !long.TryParse(m.Groups[1].Value.Replace(",",""),out xp) || xp<=0 || xp>10000000000L){
                Break();return false;
            }
            name=m.Groups[2].Value;
            if(Eligible.Contains(name)){
                Collect(name,xp,false,stamp,run);
                if(clock!=null)clock.Award(name,xp,Skill.TimeCode(stamp));
            }else Break();
            int rank;
            if(m.Groups["rank"].Success && Int32.TryParse(m.Groups["rank"].Value.Replace(",",""),out rank))
                player.RecordLevel(name,false,rank,stamp);
            return true;
        }
        public void Collect(string skill,long xp,bool prodigy,string stamp,int run=0) {
            if(stamp!=pendingStamp){Break();pendingStamp=stamp;}
            if(pending.Count>=16 || pending.Any(g=>g.Skill==skill)){ambiguous=true;return;}
            pending.Add(new Reward(skill,xp,prodigy){Run=run});
        }
        public Kill Combat(string attack,string stamp) {
            var m=Hit.Match(attack);
            Kill hit=null;
            if(m.Success) {
                hit=new Kill{Enemy=m.Groups[1].Value,Id=m.Groups[2].Value,Area=Area,Stamp=stamp,At=Skill.TimeCode(stamp)};
                Kill prior;
                hit.FirstHit=engaged.TryGetValue(hit.Id,out prior) && prior.Enemy==hit.Enemy &&
                    hit.At>=prior.At && hit.At-prior.At<=60?prior.FirstHit:hit.At;
                string key=Normalize(hit.Enemy);
                if(key.Length>0 && !known.ContainsKey(key))known[key]=hit.Enemy;
                if(attack.EndsWith("(FATALITY!)",StringComparison.Ordinal)){
                    engaged.Remove(hit.Id);
                    Finishes++;
                    if(pendingStamp==stamp && pending.Count>0 && !ambiguous) {
                        hit.Gains.AddRange(pending);
                        Remember(hit.Enemy,hit);
                        if(Area.Length>0)Remember(hit.Enemy+"\t"+Area,hit);
                        Recorded++;
                    }
                    LastKill=hit;
                    if(LastHit!=null && LastHit.Id==hit.Id)LastHit=null;
                } else {
                    if(engaged.Count>=512)engaged.Clear();
                    engaged[hit.Id]=LastHit=hit;
                }
            }
            Break();
            return hit;
        }
        void Remember(string key,Kill k) {
            List<Kill> queue;
            if(!samples.TryGetValue(key,out queue))samples[key]=queue=new List<Kill>();
            if(queue.Count==Limit)queue.RemoveAt(0);
            queue.Add(k);
            Dictionary<string,Queue<Reward>> bySkill;
            if(!history.TryGetValue(key,out bySkill))history[key]=bySkill=new Dictionary<string,Queue<Reward>>(StringComparer.OrdinalIgnoreCase);
            foreach(var gain in k.Gains){
                Queue<Reward> list;
                if(!bySkill.TryGetValue(gain.Skill,out list))bySkill[gain.Skill]=list=new Queue<Reward>();
                if(list.Count>0 && gain.Prodigy!=list.Peek().Prodigy)list.Clear();
                if(list.Count==Limit)list.Dequeue();
                list.Enqueue(gain);
            }
        }
        public Prediction Estimate(string enemy,IEnumerable<string> eligible=null) {
            var result=new Prediction{Name=enemy};
            string key=enemy;
            if(Area.Length>0 && samples.ContainsKey(enemy+"\t"+Area)){key=enemy+"\t"+Area;result.Area=Area;}
            List<Kill> queue;
            if(!samples.TryGetValue(key,out queue))return result;
            result.Samples=queue.Count;
            var live=new HashSet<string>(eligible??Enumerable.Empty<string>(),StringComparer.OrdinalIgnoreCase);
            var recent=queue.SelectMany(k=>k.Gains).Select(g=>g.Skill);
            foreach(string skill in recent.Union(live,StringComparer.OrdinalIgnoreCase)){
                Queue<Reward> list;
                if(!history[key].TryGetValue(skill,out list))continue;
                var sorted=list.Select(x=>x.XP).OrderBy(x=>x).ToList();
                long median=(sorted[(sorted.Count-1)/2]+sorted[sorted.Count/2]+1)/2;
                result.Gains.Add(new Reward(skill,median,list.Peek().Prodigy){Samples=list.Count});
            }
            result.Gains=result.Gains.OrderByDescending(g=>live.Contains(g.Skill)).ThenByDescending(g=>g.XP).ToList();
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
            string key=Normalize(CleanName(raw));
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
        public static string CleanName(string raw){
            var s=Regex.Replace(raw,@"\b(?:level|lv|lvl)\.?\s*\d+\b|#\s*\d+|\b[\d,]+\s*/\s*[\d,]+\s*(?:hp)?\b"," ",RegexOptions.IgnoreCase);
            return Regex.Replace(s,@"\s+"," ").Trim(' ','|','[',']','(',')','·','★','*','•',':','!','<','>');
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
