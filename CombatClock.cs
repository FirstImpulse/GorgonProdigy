using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;

namespace GorgonProdigy {
    // The game can reuse an English label for unrelated skills (e.g. Front Kick).
    // Only the internal identifier is reliable in that case.
    internal sealed class CombatAbility {
        public string Skill,Name;
        static readonly Dictionary<string,CombatAbility> ids=new Dictionary<string,CombatAbility>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string,CombatAbility> names=new Dictionary<string,CombatAbility>(StringComparer.OrdinalIgnoreCase);
        static readonly HashSet<string> skills=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        static CombatAbility(){
            using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream("CombatSkills.tsv"))
            using(var text=new StreamReader(input)){
                string line;
                while((line=text.ReadLine())!=null){
                    var fields=line.Split('\t');
                    var item=new CombatAbility{Skill=fields[0],Name=fields[2]};
                    ids.Add(fields[1],item);skills.Add(item.Skill);
                    CombatAbility prior;
                    if(!names.TryGetValue(item.Name,out prior))names[item.Name]=item;
                    else if(prior==null || prior.Skill!=item.Skill)names[item.Name]=null;
                }
            }
        }
        public static CombatAbility FromId(string id){CombatAbility result;ids.TryGetValue(id,out result);return result;}
        public static bool HasSkill(string skill){return skills.Contains(skill);}
        public static CombatAbility FromAction(string text){
            if(String.IsNullOrEmpty(text) || text.Length>600)return null;
            int end=text.IndexOf(" on ",StringComparison.Ordinal);
            while(end>0 && end<=64){
                CombatAbility ability;
                if(names.TryGetValue(text.Substring(0,end),out ability) && ability!=null)return ability;
                end=text.IndexOf(" on ",end+4,StringComparison.Ordinal);
            }
            return null;
        }
    }

    internal sealed class CombatActivity {
        public string Skill,Ability;
        public long Used,Started,XP;
        public bool FromClient;
        public int Remaining(long now){return (int)Math.Max(0,Math.Min(60,Used+60-now));}
    }
    internal sealed class CombatClock {
        readonly Dictionary<string,CombatActivity> timers=new Dictionary<string,CombatActivity>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string,Queue<Gain>> amounts=new Dictionary<string,Queue<Gain>>(StringComparer.OrdinalIgnoreCase);
        public int Revision {get;private set;}
        internal IEnumerable<string> Eligible(long now){
            return timers.Values.Where(t=>t.Used<=now && t.Used+60>now).Select(t=>t.Skill);
        }
        public void Clear(){timers.Clear();amounts.Clear();Revision++;}
        public void Action(string attack,string stamp){
            var ability=CombatAbility.FromAction(attack);
            if(ability!=null)Use(ability,Skill.TimeCode(stamp),false);
        }
        public void Use(CombatAbility ability,long when,bool client){
            if(ability==null || when<=0)return;
            CombatActivity row;
            if(!timers.TryGetValue(ability.Skill,out row))
                timers[ability.Skill]=row=new CombatActivity{Skill=ability.Skill,Started=when};
            // Impact lines often arrive a second after the underlying cast.
            // An area attack with multiple victims still represents a single use.
            if(row.Ability==ability.Name && client!=row.FromClient){
                long delay=client?row.Used-when:when-row.Used;
                if(delay>=0 && delay<=3){
                    if(!client)return;
                    row.Used=when;row.FromClient=true;row.Started=Math.Min(row.Started,when);Revision++;return;
                }
            }
            if(when<row.Used)return;
            if(when>=row.Used+60)row.Started=when;
            row.Used=when;row.Ability=ability.Name;row.FromClient=client;
            Revision++;
        }
        public void Award(string skill,long xp,long when){
            if(xp<=0 || when<=0 || (!CombatAbility.HasSkill(skill) && !Hunt.ProdigySkills.Contains(skill)))return;
            Queue<Gain> gains;
            if(!amounts.TryGetValue(skill,out gains))amounts[skill]=gains=new Queue<Gain>();
            while(gains.Count!=0 && gains.Peek().When<=when-60)gains.Dequeue();
            gains.Enqueue(new Gain(0,xp,false,when));
            Revision++;
        }
        public List<CombatActivity> Active(long now,bool showGains=false,Func<string,bool> expired=null){
            var rows=timers.Values.Where(t=>t.Used<=now && (now<t.Used+60 || (now<t.Used+68 && expired!=null && expired(t.Skill))))
                .OrderBy(t=>t.Started).ThenBy(t=>t.Skill).ToList();
            // Without combat records we can still display the last minute of XP.
            // Never infer an ability use or extend an expired timer from a gain.
            if(showGains){
                foreach(var pair in amounts.OrderBy(p=>p.Key)){
                    CombatActivity timer;
                    long after=now-60;
                    if(timers.TryGetValue(pair.Key,out timer)){
                        if(timer.Used+60>now || rows.Contains(timer))continue;
                        after=Math.Max(after,timer.Used+59);
                    }
                    if(pair.Value.Any(g=>g.When>after && g.When<=now))
                        rows.Add(new CombatActivity{Skill=pair.Key});
                }
            }
            foreach(var row in rows){
                row.XP=0;
                Queue<Gain> gains;
                if(!amounts.TryGetValue(row.Skill,out gains))continue;
                while(gains.Count!=0 && gains.Peek().When<=now-60)gains.Dequeue();
                foreach(var gain in gains)if(gain.When<=now)row.XP+=gain.XP;
            }
            return rows;
        }
    }

    // Some self-centred casts do not produce a named combat hit. A positive
    // "looksOkayToUse" alone is insufficient: it can also mean moving into range.
    internal sealed class CombatUseReader {
        static readonly Regex Attempt=new Regex(@"^\[(\d\d):(\d\d):(\d\d)\] UseAbility\(Ability\(([^,]+),\d+\)\): (?:unusableCode = (\w+),|looksOkayToUse = (True|False)\s*$)",RegexOptions.Compiled);
        const int Limit=2097152;
        long offset=-1,tryAgain,attemptAt;
        int session=-1;
        string candidate;
        public void Accept(string line,Ledger ledger,DateTime utc){
            if(!ledger.Online || ledger.Player==null)return;
            var m=Attempt.Match(line);
            if(!m.Success)return;
            var g=m.Groups;
            int seconds=int.Parse(g[1].Value)*3600+int.Parse(g[2].Value)*60+int.Parse(g[3].Value);
            if(seconds>=86400)return;
            int age=((int)utc.TimeOfDay.TotalSeconds+86400-seconds)%86400;
            if(age>=60)return;
            long stamp=utc.AddSeconds(-age).ToLocalTime().Ticks/TimeSpan.TicksPerSecond;
            if(stamp<ledger.LoginSecond)return;
            string id=g[4].Value;
            if(g[5].Success){
                candidate=g[5].Value=="Usable"?id:null;attemptAt=stamp;return;
            }
            if(id==candidate && g[6].Value=="True" && stamp>=attemptAt && stamp-attemptAt<=2)
                ledger.Clock.Use(CombatAbility.FromId(id),attemptAt,true);
            candidate=null;
        }
        internal string Status="Waiting";
        public void Poll(Ledger ledger,string folder,DateTime utc){
            if(!ledger.Online || !ledger.Options.ShowCombatClock){
                Status=ledger.Online?"Timer off":"Offline";offset=-1;candidate=null;return;
            }
            if(session!=ledger.Session){session=ledger.Session;offset=-1;candidate=null;tryAgain=0;}
            if(utc.Ticks<tryAgain)return;
            try{
                var parent=Directory.GetParent(folder.TrimEnd('\\','/'));
                if(parent==null)return;
                string path=Path.Combine(parent.FullName,"Player.log");
                using(var input=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
                    Status="Reading";long end=input.Length;
                    if(end==offset)return;
                    bool fresh=offset<0 || offset>end || end-offset>Limit;
                    if(fresh){
                        candidate=null;
                        offset=Math.Max(0,end-Limit);
                        // Unity timestamps have no date. Never resurrect a previous day's session.
                        if((utc-File.GetLastWriteTimeUtc(path)).TotalHours>=12){Status="Old file";offset=end;return;}
                    }
                    input.Position=offset;
                    var bytes=new byte[(int)(end-offset)];
                    int n=input.Read(bytes,0,bytes.Length),start=0;
                    bool skip=fresh && offset>0;
                    for(int i=0;i<n;i++){
                        if(bytes[i]!=10)continue;
                        int len=i-start;
                        if(!skip && len>40 && len<1024 && bytes[start]=='[' && bytes[start+11]=='U')
                            Accept(Encoding.UTF8.GetString(bytes,start,len),ledger,utc);
                        start=i+1;skip=false;
                    }
                    offset+=start;
                }
            }catch(IOException){Status="Unavailable";tryAgain=utc.AddSeconds(2).Ticks;}
             catch(UnauthorizedAccessException){Status="Access denied";tryAgain=utc.AddSeconds(5).Ticks;}
             catch(System.Security.SecurityException){Status="Access denied";tryAgain=utc.AddSeconds(5).Ticks;}
        }
    }
}
