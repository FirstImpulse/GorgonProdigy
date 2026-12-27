using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace GorgonProdigy {
    public class SheetSkill {
        public string Name;
        public int Level,BonusLevels;
        public bool Capped;
        public long Current=-1,Target;
        internal long RegularXP=-1,RegularTarget;
    }
    public class Sheet {
        public string Area,Player,Server;
        public DateTime At;
        public Dictionary<string,SheetSkill> Skills=new Dictionary<string,SheetSkill>(StringComparer.OrdinalIgnoreCase);
        internal static string ShowName(string n) {
            if(n=="Werewolf")return "Lycanthropy";
            return Regex.Replace(n,@"(?<=[a-z])(?=[A-Z])"," ").Replace('_',' ');
        }
        static long Number(Dictionary<string,object> row,params string[] fields) {
            foreach(string name in fields) {
                object o; long v;
                if(row.TryGetValue(name,out o) && long.TryParse(Convert.ToString(o,CultureInfo.InvariantCulture),out v))return v;
            }
            return -1;
        }
        public static Sheet Parse(string json) {
            var root=new JavaScriptSerializer {MaxJsonLength=16777216}.Deserialize<Dictionary<string,object>>(json);
            if((string)root["Report"]!="CharacterSheet")return null;
            Sheet s=new Sheet {Player=(string)root["Character"],Server=(string)root["ServerName"]};
            if(String.IsNullOrWhiteSpace(s.Player))return null;
            if(!DateTime.TryParse((string)root["Timestamp"],CultureInfo.InvariantCulture,DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out s.At))return null;
            s.At=s.At.ToLocalTime();
            s.Area=root.ContainsKey("MostRecentArea")?ShowName(Regex.Replace((string)root["MostRecentArea"],"^Area","")):"";
            foreach(var x in (Dictionary<string,object>)root["Skills"]) {
                var row=new Dictionary<string,object>((Dictionary<string,object>)x.Value,StringComparer.OrdinalIgnoreCase);
                var sk=new SheetSkill {Name=ShowName(x.Key),Level=(int)Number(row,"Level"),BonusLevels=Math.Max(0,(int)Number(row,"BonusLevels"))};
                long target=sk.Name=="Endurance"?250000:250000000;
                sk.Capped=sk.Level-sk.BonusLevels>=100 && Number(row,"XpNeededForNextLevel")==-1;
                long explicitTarget=Number(row,"ProdigyXpNeededForNextLevel","ProdigyXpNeededForNextToken");
                long value=Number(row,"ProdigyXpTowardNextLevel","ProdigyXpTowardNextToken","CurrentProdigyXp","ProdigyXp");
                object nested;
                if(row.TryGetValue("Prodigy",out nested) && nested is Dictionary<string,object>) {
                    var prodigy=new Dictionary<string,object>((Dictionary<string,object>)nested,StringComparer.OrdinalIgnoreCase);
                    value=Number(prodigy,"XpTowardNextLevel","XpTowardNextToken","CurrentXp");
                    explicitTarget=Number(prodigy,"XpNeededForNextLevel","XpNeededForNextToken");
                }
                if(explicitTarget>0 && explicitTarget<=10000000000L)target=explicitTarget;
                // Normal capped skills export 0 / -1. Never take that for zero Prodigy XP.
                if(value<0 && sk.Level-sk.BonusLevels>=100 && Number(row,"XpNeededForNextLevel")==target)
                    value=Number(row,"XpTowardNextLevel");
                if(value>=0 && value<target){sk.Current=value;sk.Target=target;}
                long need=Number(row,"XpNeededForNextLevel"),earned=Number(row,"XpTowardNextLevel");
                if(need>0 && earned>=0 && earned<need && sk.Current<0){sk.RegularXP=earned;sk.RegularTarget=need;}
                s.Skills[sk.Name]=sk;
            }
            return s;
        }
    }

    public sealed partial class Reader {
        string checkedPlayer,lastAttempt;
        DateTime checkedDate,checkSheet;
        public string SheetIssue;
        // Read only the matching report, and retry if we caught the game mid-write.
        public void CheckSheet(bool force) {
            Character ch=Data.Player;
            if(ch==null)return;
            if(!force && DateTime.UtcNow<checkSheet && ch.Key==lastAttempt)return;
            lastAttempt=ch.Key;
            checkSheet=DateTime.UtcNow.AddSeconds(1.5);
            try {
                var parent=Directory.GetParent(Folder.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar));
                if(parent==null)return;
                string name="Character_"+ch.Name+"_"+ch.Server+".json";
                if(name.IndexOfAny(Path.GetInvalidFileNameChars())>=0)return;
                string file=Path.Combine(parent.FullName,"Reports",name);
                if(!File.Exists(file)){SheetIssue=null;return;}
                DateTime written=File.GetLastWriteTimeUtc(file);
                if(!force && written==checkedDate && ch.Key==checkedPlayer){SheetIssue=null;return;}
                Sheet sheet;
                using(var stream=Open(file))using(var sr=new StreamReader(stream))sheet=Sheet.Parse(sr.ReadToEnd());
                if(sheet==null || sheet.Player!=ch.Name || sheet.Server!=ch.Server){SheetIssue="Character sheet mismatch";return;}
                checkedPlayer=ch.Key;checkedDate=written;SheetIssue=null;
                ch.Report=sheet;
                // A valid level balance makes a skill pinnable before its first logged gain.
                foreach(var nameOnly in ch.Regular.Earned.Where(e=>e.Value.Total==0).Select(e=>e.Key).ToList())
                    ch.Regular.Earned.Remove(nameOnly);
                foreach(var x in sheet.Skills.Values) {
                    if(x.RegularTarget>0 && !ch.Regular.Earned.ContainsKey(x.Name))ch.Regular.Earned[x.Name]=new Earnings();
                    Skill sk;
                    if(!ch.Skills.TryGetValue(x.Name,out sk)) {
                        if(x.Current<0)continue;
                        ch.Skills[x.Name]=sk=new Skill(x.Name,ch.Key,Data.Options);
                    }
                    sk.ApplySheet(x,sheet.At);
                }
                Data.Version++;
            } catch {SheetIssue="Waiting for character sheet update";}
        }
    }
}
