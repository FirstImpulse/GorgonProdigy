using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;

namespace GorgonProdigy {
    internal sealed class Material {
        internal int Id,Quantity;
        internal double Chance,Durability;
        internal string Group,Description;
        internal int[] Options;
        internal bool Tool {get{return Chance<=0 || Durability>0;}}
        internal int Needed(int runs){
            if(Durability>0)return Quantity*(int)Math.Ceiling(Durability*runs-1e-9);
            return Quantity*(Tool?1:runs);
        }
    }
    internal sealed class Recipe {
        internal int Id,Level,RandomCount;
        internal string Name,Skill,Description,Cost,Key,SkillKey,Search;
        internal int FirstXP;
        internal double? BaseCost;
        internal List<Material> Ingredients=new List<Material>(),Products=new List<Material>();
        internal bool Produces(int type){return Products.Any(x=>x.Id==type);}
        internal int Yield(int type){
            return RandomCount>0?0:Products.Where(x=>x.Id==type && x.Chance>=1).Sum(x=>x.Quantity);
        }
    }
    internal sealed class Supply {
        internal Material Part;
        internal int Id;
        internal long Need,Missing,Used,OnHand;
        internal IEnumerable<int> Options {get{return Id==0?Part.Options:new[]{Id};}}
        internal static List<Supply> List(Recipe recipe,int runs,Dictionary<int,int> choices,GearReport inventory){
            var result=new List<Supply>();
            for(int n=0;n<recipe.Ingredients.Count;n++){
                var part=recipe.Ingredients[n];
                int type;
                if(part.Id!=0)type=part.Id;
                else if(!choices.TryGetValue(n,out type))type=part.Options.Length==1?part.Options[0]:0;
                result.Add(new Supply{Part=part,Id=type,Need=part.Needed(runs)});
            }
            Allocate(result,inventory);
            return result;
        }
        // Do not copy a whole vault for each catalog entry. Only reserve stacks used here.
        internal static void Allocate(List<Supply> parts,GearReport inventory){
            var left=new Dictionary<int,long>();
            var pools=new Dictionary<int,Dictionary<Supply,long>>();
            foreach(var s in parts.OrderBy(x=>x.Id==0?x.Part.Options.Length:0)){
                s.Used=s.OnHand=0;s.Missing=s.Need;
                if(inventory==null)continue;
                foreach(int id in s.Options){
                    long have;
                    if(!left.TryGetValue(id,out have))have=inventory.Count(id);
                    s.OnHand+=have;
                    long n=Math.Min(have,s.Missing);
                    if(n<=0)continue;
                    left[id]=have-n;s.Missing-=n;s.Used+=n;
                    if(s.Id==0)Reserve(pools,id,s,n);
                }
                // If pools overlap, try moving an earlier reservation to a spare alternative.
                if(s.Id==0 && s.Missing>0 && pools.Count>0){
                    while(s.Missing>0){
                        long n=Move(s,s.Missing,inventory,left,pools,new HashSet<int>());
                        if(n==0)break;
                        s.Missing-=n;s.Used+=n;s.OnHand+=n;
                    }
                }
            }
        }
        static void Reserve(Dictionary<int,Dictionary<Supply,long>> pools,int id,Supply part,long n){
            Dictionary<Supply,long> taken;
            if(!pools.TryGetValue(id,out taken))pools[id]=taken=new Dictionary<Supply,long>();
            long old;taken.TryGetValue(part,out old);taken[part]=old+n;
        }
        static long Move(Supply part,long need,GearReport inventory,Dictionary<int,long> left,
            Dictionary<int,Dictionary<Supply,long>> pools,HashSet<int> seen){
            foreach(int id in part.Options){
                if(!seen.Add(id))continue;
                long have;
                if(!left.TryGetValue(id,out have))have=inventory.Count(id);
                if(have>0){
                    long n=Math.Min(need,have);left[id]=have-n;Reserve(pools,id,part,n);return n;
                }
                Dictionary<Supply,long> holders;
                if(!pools.TryGetValue(id,out holders))continue;
                foreach(var pair in holders){
                    if(pair.Value<=0 || pair.Key==part)continue;
                    long n=Move(pair.Key,Math.Min(need,pair.Value),inventory,left,pools,seen);
                    if(n>0){holders[pair.Key]-=n;Reserve(pools,id,part,n);return n;}
                }
            }
            return 0;
        }
    }
    internal sealed class FieldGuide {
        static readonly Lazy<FieldGuide> lazy=new Lazy<FieldGuide>(()=>new FieldGuide());
        internal static FieldGuide Data {get{return lazy.Value;}}
        internal readonly Dictionary<int,Recipe> Recipes=new Dictionary<int,Recipe>();
        internal readonly Dictionary<int,string[]> Sources=new Dictionary<int,string[]>();
        readonly Dictionary<int,List<Recipe>> byResult=new Dictionary<int,List<Recipe>>();
        internal IEnumerable<Recipe> Making(int type){
            List<Recipe> results;
            return byResult.TryGetValue(type,out results)?results.AsEnumerable():Enumerable.Empty<Recipe>();
        }
        void Product(int type,Recipe recipe){
            List<Recipe> results;
            if(!byResult.TryGetValue(type,out results))byResult[type]=results=new List<Recipe>();
            if(!results.Contains(recipe))results.Add(recipe);
        }
        static int[] Ids(string s){return s.Split(new[]{','},StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();}
        static IEnumerable<Material> Parts(string s){
            foreach(string entry in s.Split(new[]{'|'},StringSplitOptions.RemoveEmptyEntries)){
                string[] p=entry.Split('~');
                var x=new Material{Id=int.Parse(p[0]),Quantity=int.Parse(p[1]),Chance=double.Parse(p[2],CultureInfo.InvariantCulture)};
                if(p.Length>3){x.Durability=double.Parse(p[3],CultureInfo.InvariantCulture);x.Group=p[4];x.Description=p[5];}
                yield return x;
            }
        }
        FieldGuide(){
            var groups=new Dictionary<string,int[]>();
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("FieldData.gz"))
            using(var input=new StreamReader(new GZipStream(stream,CompressionMode.Decompress))){
                string line;
                while((line=input.ReadLine())!=null){
                    string[] p=line.Split('\t');
                    if(p[0]=="K"){groups[p[1]]=Ids(p[2]);continue;}
                    int id=int.Parse(p[1]);
                    if(p[0]=="S"){
                        Sources[id]=p[2].Split(new[]{'|'},StringSplitOptions.RemoveEmptyEntries);
                        foreach(int n in Ids(p[3]))if(Recipes.ContainsKey(n))Product(id,Recipes[n]);
                        continue;
                    }
                    var r=new Recipe{Id=id,Name=p[2],Skill=p[3],Level=int.Parse(p[4]),Description=p[5],Products=Parts(p[6]).ToList(),
                        Ingredients=Parts(p[7]).ToList(),Cost=p[8],RandomCount=int.Parse(p[9]),
                        Key=p[10],SkillKey=Sheet.ShowName(p[11]),FirstXP=int.Parse(p[12])};
                    Recipes.Add(id,r);
                    foreach(var x in r.Products)Product(x.Id,r);
                }
            }
            foreach(var x in Recipes.Values.SelectMany(r=>r.Ingredients))x.Options=x.Id==0?groups[x.Group]:new[]{x.Id};
            foreach(var r in Recipes.Values)CraftBook.Index(r);
        }
    }
    internal sealed class GearMetric {
        internal string Name,Unit;
        internal double Left,Right;
        internal bool LowerBetter;
        static readonly Regex value=new Regex(@"^(.*?) ([+-][0-9]+(?:\.[0-9]+)?)(%?)( when .*)?$");
        static void Add(Dictionary<string,GearMetric> map,string name,string unit,double n,bool right,bool lower=false){
            string key=name+unit;
            GearMetric row;
            if(!map.TryGetValue(key,out row))map[key]=row=new GearMetric{Name=name,Unit=unit,LowerBetter=lower};
            if(right)row.Right+=n;else row.Left+=n;
        }
        static void Read(Dictionary<string,GearMetric> map,SavedGear gear,bool right){
            var item=LootItem.Find(gear.TypeID);
            if(gear.Durability.HasValue)Add(map,"Durability","%",Math.Round(gear.Durability.Value*100),right);
            if(gear.CraftPoints.HasValue)Add(map,"Craft points","",gear.CraftPoints.Value,right);
            var texts=gear.TSysPowers.Select(x=>x.Effects);
            if(!String.IsNullOrEmpty(gear.TSysImbuePower))texts=texts.Concat(new[]{gear.Augment.Effects});
            if(item!=null)texts=texts.Concat(new[]{item.Effects});
            foreach(var line in texts.SelectMany(x=>x.Split('|'))){
                string label=line.Substring(line.IndexOf('~')+1);
                if(line.StartsWith("refresh~")){
                    int pos=label.IndexOf(' ');if(pos>0)label="Refresh "+label.Substring(pos+1)+" "+label.Substring(0,pos);
                }
                var m=value.Match(label);
                if(!m.Success)continue;
                string name=m.Groups[1].Value+m.Groups[4].Value;
                bool lower=Regex.IsMatch(name,"cost|vulnerability|reuse time|cooldown|reset time|damage taken",RegexOptions.IgnoreCase);
                Add(map,name,m.Groups[3].Value,double.Parse(m.Groups[2].Value,CultureInfo.InvariantCulture),right,lower);
            }
        }
        internal static IEnumerable<GearMetric> Compare(SavedGear left,SavedGear right){
            var map=new Dictionary<string,GearMetric>();Read(map,left,false);Read(map,right,true);
            if(!left.Durability.HasValue || !right.Durability.HasValue)map.Remove("Durability%");
            if(!left.CraftPoints.HasValue || !right.CraftPoints.HasValue)map.Remove("Craft points");
            return map.Values.OrderByDescending(m=>m.Left!=m.Right).ThenBy(m=>m.Name);
        }
    }
}
