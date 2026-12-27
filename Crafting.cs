using System;
using System.Collections.Generic;
using System.Linq;

namespace GorgonProdigy {
    public sealed class CraftFilter {
        public string Skill="";
        public int Min,Max=125,Materials,History,Sort;
        public bool Within,Stars,SkillStars;
        internal void Normalize(){
            Skill=Skill??"";Min=Settings.Clip(Min,0,125);Max=Settings.Clip(Max,Min,125);
            Materials=Settings.Clip(Materials,0,3);History=Settings.Clip(History,0,3);Sort=Settings.Clip(Sort,0,5);
        }
        internal CraftFilter Copy(){return (CraftFilter)MemberwiseClone();}
        internal bool Active {get{return Skill!="" || Max<125 || Min>0 || Within || Stars || SkillStars || Materials!=0 || History!=0;}}
    }
    public sealed class CraftProfile {
        public string Player;
        public CraftFilter Filter=new CraftFilter();
        public List<int> Stars=new List<int>(),Recent=new List<int>();
        public List<string> Skills=new List<string>();
        public int Project;
        public bool Personal,BreakDown,LootPrices,UseReserved;
        public List<PriceEntry> Prices=new List<PriceEntry>();
        public List<SourceChoice> Sources=new List<SourceChoice>();
        public string PlanSkill="Cooking";
        public int PlanGoal=100,PlanStart=-1;
        internal void Quote(int item,double amount,DateTime at){
            if(item<=0 || amount<0 || amount>999999999 || double.IsNaN(amount))return;
            Prices.Add(new PriceEntry{Item=item,Amount=amount,At=at});
            var oldest=Prices.Where(x=>x.Item==item).Reverse().Skip(50).ToList();
            foreach(var x in oldest)Prices.Remove(x);
            Personal=true;
        }
        internal void Normalize(){
            if(Filter==null)Filter=new CraftFilter();
            if(Prices==null)Prices=new List<PriceEntry>();
            Prices.RemoveAll(x=>x==null || x.Item<=0 || x.Amount<0 || x.Amount>999999999 || double.IsNaN(x.Amount));
            if(Sources==null)Sources=new List<SourceChoice>();
            Sources.RemoveAll(x=>x==null || x.Item<=0);
            PlanSkill=PlanSkill??"Cooking";PlanGoal=Settings.Clip(PlanGoal,1,125);PlanStart=Settings.Clip(PlanStart,-1,125);
            Filter.Normalize();
            if(Stars==null)Stars=new List<int>();
            if(Skills==null)Skills=new List<string>();
            if(Recent==null)Recent=new List<int>();
            Recent=Recent.Distinct().Where(i=>i!=0).Take(24).ToList();
        }
        // Catalog IDs overlap. Negative entries represent recipes.
        internal void Visit(int id){
            Recent.Remove(id);Recent.Insert(0,id);
            if(Recent.Count>24)Recent.RemoveRange(24,Recent.Count-24);
        }
    }
    internal sealed class CraftResult {
        internal Recipe Recipe;
        internal int Level,Made;
        internal long Missing,Owned;
        internal int MissingKinds;
        internal Dictionary<int,int> Choices;
        internal bool Within {get{return Recipe.Level==0 || Level>=Recipe.Level;}}
    }
    internal sealed class CraftBook {
        internal static void Index(Recipe recipe){
            var terms=new HashSet<string>{recipe.Name,recipe.Skill};
            foreach(var product in recipe.Products){
                var item=LootItem.Find(product.Id);if(item!=null)terms.Add(item.Name);
            }
            double cost=0;bool complete=true;
            foreach(var part in recipe.Ingredients){
                if(part.Description!="")terms.Add(part.Description);
                double cheapest=double.PositiveInfinity;
                foreach(int id in part.Options){
                    var item=LootItem.Find(id);
                    if(item==null)continue;
                    terms.Add(item.Name);
                    cheapest=Math.Min(cheapest,item.Value);
                }
                if(part.Chance<=0)continue;
                if(double.IsInfinity(cheapest))complete=false;
                else cost+=cheapest*part.Quantity*part.Chance*(part.Durability>0?part.Durability:1);
            }
            if(complete)recipe.BaseCost=cost;
            recipe.Search=String.Join("\n",terms);
        }
        internal static int Count(Sheet report,Recipe recipe){
            int n;
            return report!=null && report.RecipeCompletions.TryGetValue(recipe.Key,out n)?n:-1;
        }
        internal static int Level(Character owner,Recipe recipe){
            if(owner==null)return -1;
            int level=owner.Levels(recipe.SkillKey).Regular;
            return level<0 && recipe.Skill!=recipe.SkillKey?owner.Levels(recipe.Skill).Regular:level;
        }
        internal static Dictionary<int,int> Choices(Recipe r,ShoppingList saved){
            var choices=new Dictionary<int,int>();
            if(saved!=null)for(int i=0;i<Math.Min(r.Ingredients.Count,saved.Choices.Count);i++){
                var part=r.Ingredients[i];int id=saved.Choices[i];
                if(id>0 && part.Id==0 && (part.Options.Length==0?LootItem.Find(id)!=null:part.Options.Contains(id)))choices[i]=id;
            }
            return choices;
        }
        internal static int Capacity(Recipe recipe,Dictionary<int,int> choices,GearReport storage){
            if(storage==null)return -1;
            int low=0,high=1;
            while(high<=99999 && Supply.List(recipe,high,choices,storage).All(x=>x.Missing==0)){
                low=high;high=Math.Min(100000,high*2);
            }
            while(low+1<high){
                int n=(low+high)/2;
                if(Supply.List(recipe,n,choices,storage).All(x=>x.Missing==0))low=n;else high=n;
            }
            return low;
        }
        internal static List<Supply> Combined(IEnumerable<ShoppingList> lists,GearReport storage){
            var items=new Dictionary<string,Supply>();
            foreach(var list in lists){
                Recipe r;if(!FieldGuide.Data.Recipes.TryGetValue(list.Recipe,out r))continue;
                foreach(var s in Supply.List(r,Settings.Clip(list.Quantity,1,99999),Choices(r,list),null)){
                    bool reusable=s.Part.Chance<=0 && s.Part.Durability<=0;
                    string key=(reusable?"tool":"part")+(s.Id==0?"group"+s.Part.Group:s.Id.ToString());
                    Supply existing;
                    if(!items.TryGetValue(key,out existing))items[key]=s;
                    else existing.Need=reusable?Math.Max(existing.Need,s.Need):existing.Need+s.Need;
                }
            }
            var parts=items.Values.ToList();
            Supply.Allocate(parts,storage);return parts;
        }
        readonly GearReport storage;
        readonly List<CraftResult> entries=new List<CraftResult>();
        internal CraftBook(IEnumerable<Recipe> recipes,GearReport snapshot,Character owner,IEnumerable<ShoppingList> projects=null){
            storage=snapshot;
            var choices=new Dictionary<int,int>();
            var saved=(projects??Enumerable.Empty<ShoppingList>()).ToLookup(x=>x.Recipe);
            foreach(var r in recipes){
                var row=new CraftResult{Recipe=r,Level=Level(owner,r),Made=Count(owner==null?null:owner.Report,r)};
                var project=saved[r.Id].FirstOrDefault();
                row.Choices=project==null?choices:Choices(r,project);
                if(storage!=null)foreach(var s in Supply.List(r,1,row.Choices,storage)){
                    row.Missing+=s.Missing;row.Owned+=s.Used;if(s.Missing>0)row.MissingKinds++;
                }
                entries.Add(row);
            }
        }
        internal List<CraftResult> Find(string query,CraftProfile profile,CraftFilter filter){
            var matches=entries.Where(x=>{
                var r=x.Recipe;
                if(filter.Skill!="" && filter.Skill!=r.Skill || r.Level<filter.Min || r.Level>filter.Max || filter.Within && !x.Within)return false;
                if(filter.Stars && !profile.Stars.Contains(r.Id) || filter.SkillStars && !profile.Skills.Contains(r.Skill))return false;
                if(filter.Materials!=0 && (storage==null || (filter.Materials==1)!=(x.Missing==0) || filter.Materials==3 && x.MissingKinds!=1))return false;
                if(filter.History==1 && x.Made<=0 || filter.History==2 && x.Made!=0 || filter.History==3 && x.Made>=0)return false;
                return query=="" || r.Search.IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0;
            });
            IOrderedEnumerable<CraftResult> sorted;
            switch(filter.Sort){
                case 1:sorted=matches.OrderBy(x=>x.Recipe.Level);break;
                case 2:sorted=matches.OrderBy(x=>x.Missing);break;
                case 3:sorted=matches.OrderByDescending(x=>x.Owned);break;
                case 4:var market=new Market(profile);sorted=matches.OrderBy(x=>market.Cost(x.Recipe,x.Choices)??double.MaxValue);break;
                case 5:sorted=matches.OrderBy(x=>x.Recipe.Skill).ThenBy(x=>x.Recipe.Level);break;
                default:sorted=matches.OrderByDescending(x=>String.Equals(query,x.Recipe.Name,StringComparison.OrdinalIgnoreCase));break;
            }
            return sorted.ThenBy(x=>x.Recipe.Name).ThenBy(x=>x.Recipe.Id).ToList();
        }
    }
}
