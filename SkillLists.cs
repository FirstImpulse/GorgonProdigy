using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace GorgonProdigy {
    public enum SkillOrder {Default,Name,Latest,Rate,Gained,Progress,Level,Rank,Eta}

    [Flags]
    public enum SkillCategory {
        All=0,Combat=1,Weapons=2,Magic=4,Forms=8,Support=16,Crafting=32,Gathering=64,
        Knowledge=128,Exploration=256,Social=512,Other=1024
    }

    // The v494 data supplies identifiers and names. Categories are tracker tags.
    internal static class SkillCategories {
        static readonly Dictionary<string,SkillCategory> ByName=new Dictionary<string,SkillCategory>(StringComparer.OrdinalIgnoreCase);
        internal static readonly SkillCategory[] Options=(SkillCategory[])Enum.GetValues(typeof(SkillCategory));
        internal static readonly int Count;
        static SkillCategories(){
            using(var reader=new StreamReader(typeof(SkillCategories).Assembly.GetManifestResourceStream("SkillCategories.tsv"))){
                string line;
                while((line=reader.ReadLine())!=null){
                    var fields=line.Split('\t');
                    var tags=(SkillCategory)Enum.Parse(typeof(SkillCategory),fields[2]);
                    ByName[fields[0]]=ByName[fields[1]]=ByName[Sheet.ShowName(fields[0])]=tags;
                    Count++;
                }
            }
        }
        internal static SkillCategory Of(string name){
            SkillCategory tags;
            return ByName.TryGetValue(name,out tags)?tags:SkillCategory.Other;
        }
        internal static bool Matches(string name,SkillCategory selected){
            return selected==SkillCategory.All || (Of(name)&selected)!=0;
        }
        internal static string Label(SkillCategory category){
            switch(category){
                case SkillCategory.All:return "All categories";
                case SkillCategory.Forms:return "Animal forms";
                case SkillCategory.Social:return "Social & arts";
                default:return category.ToString();
            }
        }
        internal static string Describe(SkillCategory mask){
            return String.Join(", ",Options.Where(key=>(key&mask)!=0).Select(Label));
        }
    }

    // Sorting and switches are saved independently on each tab. Searches last
    // only until the tracker closes or the active character changes.
    public sealed class SkillView {
        public SkillOrder Order;
        public SkillCategory Categories;
        public bool Ascending,LoginOnly,ActiveOnly,SpecialOnly;
        [XmlIgnore] public string Query="";
        internal bool Filtered {get{return Categories!=SkillCategory.All || LoginOnly || ActiveOnly || SpecialOnly || Query.Trim().Length>0;}}
        internal bool Changed {get{return Filtered || Order!=SkillOrder.Default;}}
        internal bool TimeSensitive {get{return ActiveOnly || Order==SkillOrder.Rate || Order==SkillOrder.Eta;}}
        internal void Sort(SkillOrder key){
            Ascending=key!=SkillOrder.Default && (Order==key?!Ascending:key==SkillOrder.Name || key==SkillOrder.Eta);
            Order=key;
        }
        internal void Reset(){
            Sort(SkillOrder.Default);ClearFilters();
        }
        internal void ClearFilters(){
            Categories=SkillCategory.All;
            Query="";LoginOnly=ActiveOnly=SpecialOnly=false;
        }
        internal static bool Match(string name,string query){
            return name.IndexOf(query.Trim(),StringComparison.OrdinalIgnoreCase)>=0;
        }
        internal List<string> Apply(IEnumerable<string> input,Ledger data,bool regular,DateTime now,int minutes){
            var ch=data.Player;
            IEnumerable<string> rows=input;
            if(Categories!=SkillCategory.All)rows=rows.Where(name=>SkillCategories.Matches(name,Categories));
            if(Query.Trim().Length>0)rows=rows.Where(name=>Match(name,Query));
            if(LoginOnly)rows=rows.Where(name=>Gained(ch,name,data.Session,regular)>0);
            if(SpecialOnly)rows=rows.Where(name=>regular?ch.NextLevel(name).HasValue:ch.Skills[name].Pref.GoalTokens>0);
            var rates=new Dictionary<string,double>(StringComparer.OrdinalIgnoreCase);
            if(ActiveOnly || Order==SkillOrder.Rate){
                long second=now.Ticks/TimeSpan.TicksPerSecond;
                foreach(string name in rows)rates[name]=regular?ch.Regular.Earned[name].Rate(data,second,minutes):
                    ch.Skills[name].Measure(data,now,minutes).PerHour;
                if(ActiveOnly)rows=rows.Where(name=>rates[name]>0);
            }
            if(Order==SkillOrder.Default)return rows.ToList();
            if(Order==SkillOrder.Name)return (Ascending?rows.OrderBy(x=>x,StringComparer.OrdinalIgnoreCase):
                rows.OrderByDescending(x=>x,StringComparer.OrdinalIgnoreCase)).ToList();
            // Missing levels, next-level balances and ETAs stay at the bottom in either direction.
            var keyed=rows.Select(name=>{
                double value;
                switch(Order){
                    case SkillOrder.Latest: value=regular?ch.Regular.Earned[name].LastId:ch.Skills[name].LastId;break;
                    case SkillOrder.Rate: value=rates[name];break;
                    case SkillOrder.Gained: value=Gained(ch,name,data.Session,regular);break;
                    case SkillOrder.Progress:
                        if(regular){
                            var progress=ch.NextLevel(name);
                            value=progress.HasValue?progress.Value/(double)ch.Report.Skills[name].RegularTarget:double.NaN;
                        }else value=ch.Skills[name].NeedsBalance?double.NaN:ch.Skills[name].Current/(double)ch.Skills[name].Target;
                        break;
                    case SkillOrder.Level: value=ch.Levels(name).Regular;break;
                    case SkillOrder.Rank: value=ch.Levels(name).Prodigy;break;
                    case SkillOrder.Eta: value=ch.Skills[name].Measure(data,now,minutes).EtaSeconds;break;
                    default: value=0;break;
                }
                bool missing=Double.IsNaN(value) || value<0 || (Order==SkillOrder.Latest && value==0);
                return new {Name=name,Value=missing?0:Ascending?value:-value,Missing=missing};
            });
            return keyed.OrderBy(x=>x.Missing).ThenBy(x=>x.Value).ThenBy(x=>x.Name,StringComparer.OrdinalIgnoreCase)
                .Select(x=>x.Name).ToList();
        }
        static long Gained(Character ch,string name,int session,bool regular){
            if(regular){
                var gain=ch.Regular.Earned[name];
                return gain.Session==session?gain.Login:0;
            }
            var skill=ch.Skills[name];
            return skill.Session==session?skill.LoginXP:0;
        }
    }

    public sealed partial class Character {
        internal long? NextLevel(string name){
            SheetSkill sheet;
            if(Report==null || !Report.Skills.TryGetValue(name,out sheet) || sheet.RegularXP<0 || sheet.RegularTarget<=0)return null;
            int level=Levels(name).Regular;
            if(level>=0 && sheet.Level!=level)return null;
            long xp=sheet.RegularXP+Regular.Earned[name].Since(Report.At.Ticks/TimeSpan.TicksPerSecond);
            return xp<sheet.RegularTarget?(long?)xp:null;
        }
    }
}
