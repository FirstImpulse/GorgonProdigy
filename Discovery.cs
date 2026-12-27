using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Web.Script.Serialization;

namespace GorgonProdigy {
    internal sealed class GuideGift {
        public string Name{get;set;} public string Like{get;set;} public string Favor{get;set;}
        public int[] Items{get;set;}
        internal bool Wanted {get{return Like=="Love" || Like=="Like";}}
    }
    internal sealed class GuideNpc {
        public string Key{get;set;} public string Name{get;set;} public string Area{get;set;} public string Notes{get;set;}
        public string[] Unlocks{get;set;}
        public string[] Roles{get;set;} public GuideGift[] Gifts{get;set;} public string[] Abilities{get;set;}
    }
    internal sealed class GuideQuest {
        public int Id{get;set;} public string Name{get;set;} public string Area{get;set;} public string Notes{get;set;}
        public string Npc{get;set;} public string Favor{get;set;} public bool Hidden{get;set;}
        public string Key{get;set;} public string[] Previous{get;set;} public string[] Next{get;set;} public string[] Requirements{get;set;}
        public string Delivery{get;set;} public string DropArea{get;set;} public string Trade{get;set;}
        public int[] Goods{get;set;} public int Pay{get;set;} public int Units{get;set;}
        internal bool Order {get{return Units>0;}}
        public string[] Steps{get;set;} public string[] Rewards{get;set;}
    }
    internal sealed class GuideSkill {
        public string Key{get;set;} public string Name{get;set;} public string Notes{get;set;}
        public string[] Hints{get;set;} public long[] Levels{get;set;}
    }
    internal sealed class Lesson {
        public int Level{get;set;}
        public int Id{get;set;} public int Item{get;set;} public int Quest{get;set;}
        public string Skill{get;set;} public string Name{get;set;} public string Area{get;set;}
        public string Npc{get;set;} public string Kind{get;set;}
    }
    internal sealed class Discovery {
        public GuideNpc[] People{get;set;}
        public GuideQuest[] Quests{get;set;}
        public GuideSkill[] Skills{get;set;}
        public Lesson[] Lessons{get;set;}
        public CraftRate[] Rates{get;set;}
        public Dictionary<string,string[]> Places{get;set;}
        public Dictionary<string,string> Titles{get;set;}
        public Dictionary<string,string> Areas{get;set;}
        public Dictionary<string,string[]> Roads{get;set;}
        public Dictionary<string,string> Damage{get;set;}
        public Dictionary<string,int> Slots{get;set;}
        public string[] Heals{get;set;}
        public string[] Books{get;set;}
        internal HashSet<string> Healing;
        internal Dictionary<int,GuideQuest> QuestIds;
        internal Dictionary<string,GuideQuest> ByQuest;
        internal Dictionary<string,GuideNpc> ByNpc;
        public Dictionary<string,string> Vaults{get;set;}
        internal static string Vault(string name){
            string label;return Data.Vaults.TryGetValue(name,out label)?label:name;
        }
        internal Dictionary<string,GuideSkill> BySkill;
        internal Dictionary<int,CraftRate> ByRecipe;
        internal ILookup<int,Lesson> Sources;
        internal ILookup<string,Lesson> Taught;
        static readonly Lazy<Discovery> data=new Lazy<Discovery>(Load);
        internal static Discovery Data {get{return data.Value;}}
        static Discovery Load(){
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Discovery.gz"))
            using(var reader=new StreamReader(new GZipStream(stream,CompressionMode.Decompress))){
                var d=new JavaScriptSerializer{MaxJsonLength=33554432}.Deserialize<Discovery>(reader.ReadToEnd());
                d.QuestIds=d.Quests.ToDictionary(q=>q.Id);
                d.Healing=new HashSet<string>(d.Heals,StringComparer.OrdinalIgnoreCase);
                d.ByQuest=d.Quests.ToDictionary(q=>q.Key);
                d.ByNpc=d.People.ToDictionary(n=>n.Key);
                d.BySkill=d.Skills.ToDictionary(x=>x.Key);
                d.ByRecipe=d.Rates.ToDictionary(x=>x.Id);
                d.Sources=d.Lessons.ToLookup(x=>x.Id);
                d.Taught=d.Lessons.Where(x=>x.Npc!="").ToLookup(x=>x.Npc);
                return d;
            }
        }
    }
    internal sealed class CraftRate {
        public int Id{get;set;} public int Repeat{get;set;} public int Start{get;set;}
        public int Every{get;set;} public double Fraction{get;set;} public string Skill{get;set;}
        internal long Award(int level,bool first){
            if(first && FieldGuide.Data.Recipes[Id].FirstXP>0)return FieldGuide.Data.Recipes[Id].FirstXP;
            int steps=Every>0 && level>Start?(level-Start+Every-1)/Every:0;
            return (long)Math.Round(Repeat*Math.Max(0,1-Fraction*steps),MidpointRounding.AwayFromZero);
        }
        // One projection per recipe. Jump to the next level boundary rather than
        // simulating every individual craft. Preserve XP beyond each boundary.
        internal long? CraftsTo(long[] table,int level,int goal,long progress,long next,bool first){
            if(level<0 || goal<=level || goal>table.Length)return null;
            long crafts=0;
            for(int n=level;n<goal;n++){
                long amount=n==level && next>0?next:table[n];
                if(amount<=0)return null;
                if(first && progress<amount){progress+=Award(n,true);first=false;crafts++;}
                if(progress<amount){
                    long per=Award(n,false);
                    if(per==0)return null;
                    long runs=1+(amount-progress-1)/per;
                    progress+=runs*per;crafts+=runs;
                }
                progress-=amount;
            }
            return crafts;
        }
    }
    public sealed class PriceEntry {
        public int Item;
        public double Amount;
        public DateTime At;
    }
    internal sealed class Market {
        readonly Dictionary<int,double> quotes=new Dictionary<int,double>();
        internal Market(CraftProfile profile,bool loot=false){
            if(loot?profile.LootPrices:profile.Personal)foreach(var p in profile.Prices)quotes[p.Item]=p.Amount;
        }
        internal double? Unit(int id){
            double price;
            if(quotes.TryGetValue(id,out price))return price;
            var item=LootItem.Find(id);
            return item==null?(double?)null:item.Value;
        }
        internal double? Cost(Recipe r,Dictionary<int,int> choices=null){
            if(quotes.Count==0 && (choices==null || choices.Count==0))return r.BaseCost;
            double cost=0;
            for(int i=0;i<r.Ingredients.Count;i++){
                var p=r.Ingredients[i];if(p.Chance<=0)continue;
                int chosen;
                double? value=choices!=null && choices.TryGetValue(i,out chosen)?Unit(chosen):p.Options.Select(Unit).Min();
                if(!value.HasValue)return null;
                cost+=value.Value*p.Quantity*p.Chance*(p.Durability>0?p.Durability:1);
            }
            return cost;
        }
        internal double? Sale(Recipe r){
            if(r.RandomCount>0 || r.Products.Count==0 || r.Products.Any(p=>p.Chance<1))return null;
            double? total=0;
            foreach(var p in r.Products)total+=p.Quantity*Unit(p.Id);
            return total;
        }
    }
    internal sealed class StockRow {
        internal int Id,Stacks;
        internal string Name,Places;
        internal long Quantity,Required;
        internal double? Total;
        internal static List<StockRow> From(GearReport vault,Market market,string place,List<Supply> parts){
            var result=new List<StockRow>();
            if(vault==null)return result;
            var needed=parts.Where(s=>s.Id!=0).GroupBy(s=>s.Id).ToDictionary(g=>g.Key,g=>g.Sum(s=>s.Need));
            var pools=new HashSet<int>(parts.Where(s=>s.Id==0).SelectMany(s=>s.Options));
            foreach(var pair in vault.Owned){
                int id=pair.Key;long count=pair.Value;
                Dictionary<string,long> locations;
                vault.Places.TryGetValue(id,out locations);
                if(place!="" && (locations==null || !locations.TryGetValue(place,out count)))continue;
                long required;needed.TryGetValue(id,out required);
                var item=LootItem.Find(id);
                int stacks;vault.Stacks.TryGetValue(id,out stacks);
                result.Add(new StockRow{Id=id,Name=item==null?"Item #"+id:item.Name,Quantity=count,Required=required>0?required:pools.Contains(id)?-1:0,
                    Stacks=stacks,Total=count*market.Unit(id),Places=locations==null?"":String.Join("  ·  ",locations.Where(x=>place=="" || x.Key==place).Select(x=>Discovery.Vault(x.Key)+" ×"+x.Value))});
            }
            return result;
        }
    }
}
