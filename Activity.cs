using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace GorgonProdigy {
    internal sealed class HitRecord {
        internal long At;
        internal string Source,Ability,Type;
        internal int Health,Armor,Healing;
        internal bool Heal;
    }
    internal sealed class ActivityEntry {
        internal long Id,At,Amount,XP;
        internal int Code,Count=-1;
        internal string Kind,Area,Name="",Key="",Description="";
        internal List<HitRecord> Hits;
        internal DateTime Time {get{return new DateTime(At*TimeSpan.TicksPerSecond);}}
    }
    internal sealed class ActivityBook {
        internal readonly HashSet<string> ShopKeys=new HashSet<string>();
        internal readonly List<ActivityEntry> Rows=new List<ActivityEntry>();
        readonly Dictionary<string,List<ActivityEntry>> byKind=new Dictionary<string,List<ActivityEntry>>();
        internal IEnumerable<ActivityEntry> History(string kind,long after){
            List<ActivityEntry> rows;
            return byKind.TryGetValue(kind,out rows)?rows.AsEnumerable().Reverse().TakeWhile(e=>e.Id>after):Enumerable.Empty<ActivityEntry>();
        }
        internal readonly Dictionary<DateTime,long> DailyWisdom=new Dictionary<DateTime,long>();
        internal readonly Dictionary<int,ActivityEntry> LatestUse=new Dictionary<int,ActivityEntry>();
        readonly Queue<HitRecord> hits=new Queue<HitRecord>();
        internal int Revision,JournalRevision;
        internal long Last {get{return Rows.Count==0?0:Rows[Rows.Count-1].Id;}}
        internal Journey Partial;
        Sheet sheet;
        ActivityEntry craft;
        internal void ClearCombat(){hits.Clear();craft=null;}
        internal void Attach(Sheet report){
            sheet=report;Partial=null;
            foreach(var row in Rows.AsEnumerable().Reverse().Where(r=>r.Kind!="Stall").TakeWhile(r=>r.At>report.At.Ticks/TimeSpan.TicksPerSecond).Reverse())
                Project(row,false);
            Revision++;JournalRevision++;
        }
        internal IEnumerable<ActivityEntry> Since(long after){
            return Rows.AsEnumerable().Reverse().TakeWhile(r=>r.Id>after);
        }
        void Project(ActivityEntry e,bool live){
            if(sheet!=null && e.At<=sheet.At.Ticks/TimeSpan.TicksPerSecond)return;
            if(e.Kind=="Craft"){
                Recipe r;
                if(sheet!=null && e.Count>0 && FieldGuide.Data.Recipes.TryGetValue(e.Code,out r))
                    sheet.RecipeCompletions[r.Key]=Math.Max(CraftBook.Count(sheet,r),e.Count);
                return;
            }
            if(e.Kind!="Favor" && e.Kind!="Accepted" && e.Kind!="Completed")return;
            var j=sheet!=null?sheet.Journal:Partial??(Partial=new Journey());
            if(e.Kind=="Favor"){
                Contact n;
                if(!j.People.TryGetValue(e.Key,out n))j.People[e.Key]=n=new Contact{Key=e.Key,Level="",Favor=Double.NaN};
                j.HasPeople=true;
                var unlocked=n.Change(e.Amount);
                if(live && unlocked.Length>0)e.Description=String.Join(" • ",unlocked);
            }else{
                GuideQuest q=Journey.Quest(e.Key);
                if(q==null)return;
                if(q.Order)j.HasOrders=true;else j.HasQuests=true;
                var doing=q.Order?j.Orders:j.Active;
                var done=q.Order?j.Delivered:j.Completed;
                if(e.Kind=="Accepted")doing.Add(e.Key);
                else {doing.Remove(e.Key);done.Add(e.Key);}
            }
            JournalRevision++;
        }
        internal void Record(ActivityEntry e){
            Rows.Add(e);Revision++;
            List<ActivityEntry> section;
            if(!byKind.TryGetValue(e.Kind,out section))byKind[e.Kind]=section=new List<ActivityEntry>();
            section.Add(e);
            if(e.Kind=="Wisdom"){
                long prior;DailyWisdom.TryGetValue(e.Time.Date,out prior);
                DailyWisdom[e.Time.Date]=prior+e.Amount;
            }else if(e.Kind=="Craft"){craft=e;LatestUse[e.Code]=e;}
            Project(e,true);
        }
        internal void MatchXP(string skill,long amount,long when){
            if(craft==null || craft.At>when || when-craft.At>1 || craft.XP!=0)return;
            CraftRate rate;Recipe r;
            if(!FieldGuide.Data.Recipes.TryGetValue(craft.Code,out r))return;
            string key=Discovery.Data.ByRecipe.TryGetValue(craft.Code,out rate)?rate.Skill:r.SkillKey;
            if(!String.Equals(key,skill,StringComparison.OrdinalIgnoreCase) &&
               !String.Equals(Sheet.ShowName(key??""),skill,StringComparison.OrdinalIgnoreCase) &&
               !String.Equals(r.Skill,skill,StringComparison.OrdinalIgnoreCase))return;
            craft.XP=amount;Revision++;craft=null;
        }
        static readonly Regex hitNumbers=new Regex(@"([\d,]+) (health|armor)",RegexOptions.Compiled|RegexOptions.IgnoreCase);
        static readonly Regex healAmount=new Regex(@"\bHeal(?:ing|ed)?:\s*([\d,]+)",RegexOptions.Compiled|RegexOptions.IgnoreCase);
        internal ActivityEntry Incoming(string body,string recipient,long at){
            int goal=body.LastIndexOf(" on "+recipient,StringComparison.Ordinal);
            if(goal<10)return null;
            int end=goal+4+recipient.Length;
            if(end>=body.Length || (body[end]!='!' && body[end]!='.' && body[end]!=' '))return null;
            if(body[end]==' ' && (end+1==body.Length || body[end+1]!='(' && !body.Substring(end).StartsWith(" Dmg:",StringComparison.Ordinal)))return null;
            int start=body.IndexOf(": ",9,StringComparison.Ordinal);
            if(start<10 || start+2>=goal)return null;
            string ability=body.Substring(start+2,goal-start-2),detail=body.Substring(end);
            bool fatal=detail.EndsWith("(FATALITY!)",StringComparison.Ordinal);
            bool damage=detail.Contains("Dmg:");
            var heal=healAmount.Match(detail);
            if(!damage && !fatal && !heal.Success && !Discovery.Data.Healing.Contains(ability) &&
                ability.IndexOf("Heal",StringComparison.OrdinalIgnoreCase)<0)return null;
            var hit=new HitRecord{At=at,Source=Regex.Replace(body.Substring(9,start-9),@" #\d+$",""),Ability=ability,Heal=heal.Success||(!damage && !fatal)};
            if(hit.Heal)int.TryParse(heal.Groups[1].Value.Replace(",",""),out hit.Healing);
            else{
                foreach(Match m in hitNumbers.Matches(detail)){
                    int n;if(!Int32.TryParse(m.Groups[1].Value.Replace(",",""),out n))continue;
                    if(m.Groups[2].Value.StartsWith("h",StringComparison.OrdinalIgnoreCase))hit.Health=n;else hit.Armor=n;
                }
                if(!Discovery.Data.Damage.TryGetValue(ability,out hit.Type))hit.Type="Unspecified";
            }
            while(hits.Count>0 && (hits.Peek().At<at-30 || hits.Peek().At>at || hits.Count>=1024))hits.Dequeue();
            hits.Enqueue(hit);
            if(!fatal)return null;
            var e=new ActivityEntry{Kind="Death",Name=hit.Source,Description=ability,Hits=hits.ToList()};
            hits.Clear();return e;
        }
    }
    public sealed partial class Character {
        internal readonly ActivityBook Events=new ActivityBook();
    }
    public sealed partial class Ledger {
        static readonly Regex wisdom=new Regex(@"^\[Status\] You earned ([\d,]+) Combat Wisdom(?:: (?:Killed |Destroyed |Defeated )?(.+))?$",RegexOptions.Compiled);
        static readonly Regex councils=new Regex(@"^\[Status\] (?:(?<name>.+?) (?<verb>stole)|You (?<verb>recovered|earned|spent|received|paid|gained|lost)|You (?<verb>sold|bought|purchased) (?<name>.+?) for |(?:Your )?(?:player )?stall (?<verb>sold) (?<name>.+?) for )\s*(?<amount>[\d,]+) Councils?\b(?<tail>.*)$",RegexOptions.IgnoreCase|RegexOptions.Compiled);
        static readonly Regex reportedXP=new Regex(@"""XP""\s*:\s*(\d+)",RegexOptions.Compiled);
        readonly JavaScriptSerializer activityJson=new JavaScriptSerializer{MaxJsonLength=8192,RecursionLimit=8};
        internal Action<Character,ActivityEntry> ActivityAdded;
        internal Action<Character,string,string,long> ChatReceived;
        internal void AddEntry(ActivityEntry row,long id,long when){
            if(row==null || when<=0)return;
            row.Id=id;row.At=when;row.Area=Player.Hunt.Area;
            Player.Events.Record(row);
            if(ActivityAdded!=null)ActivityAdded(Player,row);
            Version++;CheckSessionStart(id);
        }
        static string Field(Dictionary<string,object> data,string key){
            object value;return data.TryGetValue(key,out value)?Convert.ToString(value,CultureInfo.InvariantCulture)??"":"";
        }
        // Shop reports overlap. Keep the largest occurrence count for an identical
        // minute, item and price. Omit the buyer and the book text from disk.
        static readonly Regex soldItem=new Regex(@"^[A-Za-z]{3} (?<time>[A-Za-z]{3} +\d+ \d\d:\d\d) - .+? bought (?<item>.+?)(?: x(?<qty>[\d,]+))? at a cost of [\d,]+ per [\d,]+ = (?<total>[\d,]+)\s*$",RegexOptions.Compiled);
        internal string ShopSummary(string body,string stamp){
            if(!Online || Player==null || !body.StartsWith("[JSON:Book] ",StringComparison.Ordinal) ||
                body.Length>524288 || !body.Contains("'s Shop Logs"))return null;
            try{
                var decoder=new JavaScriptSerializer{MaxJsonLength=524288,RecursionLimit=6};
                var book=decoder.Deserialize<Dictionary<string,object>>(body.Substring(12));
                if(book==null)return null;
                string title=Field(book,"Title"),content=Field(book,"Body");
                // The shop title can name the stall keeper. Require evidence of
                // the logged-in player managing that shop before importing it.
                if(!title.EndsWith("'s Shop Logs",StringComparison.OrdinalIgnoreCase))return null;
                if(!String.Equals(title,Player.Name+"'s Shop Logs",StringComparison.OrdinalIgnoreCase) &&
                    !Regex.IsMatch(content,@"^[A-Za-z]{3} [A-Za-z]{3} +\d+ \d\d:\d\d - "+Regex.Escape(Player.Name)+
                        @" (?:collected [\d,]+ Councils from customer purchases|made .+ visible in shop at a cost of )",
                        RegexOptions.IgnoreCase|RegexOptions.Multiline))return null;
                var now=new DateTime(Skill.TimeCode(stamp)*TimeSpan.TicksPerSecond);
                var summary=new System.Text.StringBuilder();
                foreach(var text in content.Split('\n')){
                    var m=soldItem.Match(text);if(!m.Success)continue;
                    DateTime sold;long amount;int qty=1;
                    if(!DateTime.TryParseExact(now.Year+" "+m.Groups["time"].Value,"yyyy MMM d HH:mm",CultureInfo.InvariantCulture,
                        DateTimeStyles.AllowWhiteSpaces,out sold))continue;
                    if(sold>now.AddDays(2))sold=sold.AddYears(-1);
                    if(!long.TryParse(m.Groups["total"].Value.Replace(",",""),out amount) || amount<=0 || amount>1000000000000)continue;
                    if(m.Groups["qty"].Success && (!int.TryParse(m.Groups["qty"].Value.Replace(",",""),out qty) || qty<=0))continue;
                    summary.Append('\n').Append(sold.Ticks/TimeSpan.TicksPerSecond).Append('\t').Append(qty).Append('\t').Append(amount).Append('\t')
                        .Append(m.Groups["item"].Value.Replace('\t',' '));
                }
                return summary.Length==0?null:"[Shop receipts]"+summary;
            }catch(ArgumentException){return null;}catch(InvalidOperationException){return null;}
        }
        void ShopReceipts(string body,long id){
            var counts=new Dictionary<string,int>();
            foreach(string line in body.Split('\n').Skip(1)){
                string[] cells=line.Split('\t');int qty;long at,total;
                if(cells.Length!=4 || !long.TryParse(cells[0],out at) || !int.TryParse(cells[1],out qty) || !long.TryParse(cells[2],out total))continue;
                int seen;counts.TryGetValue(line,out seen);counts[line]=++seen;
                if(!Player.Events.ShopKeys.Add(line+"\t"+seen))continue;
                Player.Events.Record(new ActivityEntry{Kind="Stall",At=at,Id=id,Name=cells[3],Amount=total,Count=qty,Area=""});
                Version++;
            }
        }
        bool ActivityLine(string body,long id,string stamp){
            if(body.StartsWith("[Shop receipts]",StringComparison.Ordinal)){ShopReceipts(body,id);return true;}
            if(body.StartsWith("[JSON:Book]",StringComparison.Ordinal)){
                string summary=ShopSummary(body,stamp);if(summary!=null)ShopReceipts(summary,id);return true;
            }
            if(body.StartsWith("[JSON:",StringComparison.Ordinal)){
                int first=body.IndexOf(']');
                if(first<7 || first>=body.Length-1)return false;
                string kind=body.Substring(6,first-6);
                if(kind!="RecipeUsage" && kind!="StartQuest" && kind!="CompleteQuest" && kind!="DeltaFavor")return false;
                Dictionary<string,object> row;
                try{row=activityJson.Deserialize<Dictionary<string,object>>(body.Substring(first+1));}catch{return true;}
                if(row==null)return true;
                int n,count;
                var e=new ActivityEntry();
                if(kind=="RecipeUsage"){
                    if(!Int32.TryParse(Field(row,"RecipeId"),out n) || n<=0)return true;
                    e.Kind="Craft";e.Code=n;e.Name=Field(row,"RecipeName");
                    if(int.TryParse(Field(row,"Completions"),out count) && count>=0)e.Count=count;
                }else if(kind=="DeltaFavor"){
                    e.Key=Field(row,"Npc");
                    if(e.Key=="" || !int.TryParse(Field(row,"Delta"),out n) || n==0)return true;
                    e.Kind="Favor";e.Amount=n;e.Name=new Contact{Key=e.Key}.Name;
                }else{
                    if(!Int32.TryParse(Field(row,"QuestId"),out n) || n<=0)return true;
                    GuideQuest q;
                    if(Discovery.Data.QuestIds.TryGetValue(n,out q)){e.Key=q.Key;e.Name=q.Name;}
                    else e.Name="Quest #"+n;
                    e.Kind=kind=="StartQuest"?"Accepted":"Completed";e.Code=n;
                }
                AddEntry(e,id,Skill.TimeCode(stamp));return true;
            }
            if(!body.StartsWith("[Status] ",StringComparison.Ordinal))return false;
            long amount;
            if(body.Contains(" Combat Wisdom")){
                var m=wisdom.Match(body);
                if(m.Success && long.TryParse(m.Groups[1].Value.Replace(",",""),out amount) && amount>0){
                    string name=m.Groups[2].Value.TrimEnd('.','!');
                    AddEntry(new ActivityEntry{Kind="Wisdom",Name=name==""?"Other awards":name,Amount=amount},id,Skill.TimeCode(stamp));
                    return true;
                }
            }
            if(body.IndexOf("council",StringComparison.OrdinalIgnoreCase)<0)return false;
            var match=councils.Match(body);
            if(!match.Success || !long.TryParse(match.Groups["amount"].Value.Replace(",",""),out amount) || amount<=0 || amount>1000000000000)return false;
            string verb=match.Groups["verb"].Value.ToLowerInvariant();
            bool debit=new[]{"spent","paid","stole","bought","purchased","lost"}.Contains(verb);
            string label=verb=="stole"?"Stolen":verb=="recovered"?"Recovered":verb=="sold"?
                (body.IndexOf("stall ",StringComparison.OrdinalIgnoreCase)>=0?"Stall":"Sale"):debit?"Spent":"Earned";
            AddEntry(new ActivityEntry{Kind="Money",Name=label,Description=match.Groups["name"].Value,Amount=debit?-amount:amount},id,Skill.TimeCode(stamp));
            return true;
        }
    }
}
