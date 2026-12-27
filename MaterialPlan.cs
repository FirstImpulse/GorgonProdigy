using System;
using System.Collections.Generic;
using System.Linq;

namespace GorgonProdigy {
    public sealed class SourceChoice {
        public int Item,Recipe;
    }
    internal sealed class MakeStep {
        internal int Item,Runs;
        internal Recipe Recipe;
    }
    internal sealed class MaterialPlan {
        internal List<Supply> Parts;
        internal List<MakeStep> Steps=new List<MakeStep>();
        internal bool Limited;
        internal static IEnumerable<Recipe> Routes(int id){
            return FieldGuide.Data.Making(id).Where(x=>x.Yield(id)>0 && x.Ingredients.Count>0 &&
                !x.Ingredients.Any(i=>i.Id==id)).OrderBy(x=>x.Level).ThenBy(x=>x.Id);
        }
        static bool Cycle(int item,int goal,Dictionary<int,MakeStep> steps,HashSet<int> seen){
            if(item==goal)return true;
            MakeStep next;
            if(!seen.Add(item) || !steps.TryGetValue(item,out next))return false;
            return next.Recipe.Ingredients.Any(p=>Cycle(p.Id,goal,steps,seen));
        }
        // Recompute all demands against one inventory so siblings can share
        // batches and reusable tools. Never assume success for a random output.
        internal static MaterialPlan Build(List<ShoppingList> lists,GearReport stock,CraftProfile profile){
            var plan=new MaterialPlan{Parts=CraftBook.Combined(lists,stock)};
            if(!profile.BreakDown)return plan;
            var made=new Dictionary<int,MakeStep>();
            for(int pass=0;pass<16;pass++){
                bool changed=false;
                foreach(var s in plan.Parts.Where(x=>x.Id>0 && x.Missing>0 && !x.Part.Tool)){
                    var pick=profile.Sources.FirstOrDefault(x=>x.Item==s.Id);
                    if(pick!=null && pick.Recipe==0)continue;
                    var r=Routes(s.Id).FirstOrDefault(x=>(pick==null || x.Id==pick.Recipe) &&
                        !x.Ingredients.Any(p=>Cycle(p.Id,s.Id,made,new HashSet<int>())));
                    if(r==null)continue;
                    int yield=r.Yield(s.Id);
                    long runs=(s.Missing+yield-1)/yield;
                    if(runs>99999 || made.Count>=256){plan.Limited=true;continue;}
                    MakeStep step;
                    if(made.TryGetValue(s.Id,out step) && step.Runs==runs)continue;
                    made[s.Id]=new MakeStep{Item=s.Id,Recipe=r,Runs=(int)runs};
                    changed=true;
                }
                if(!changed)break;
                var batches=made.Values.GroupBy(x=>x.Recipe.Id).Select(g=>new ShoppingList{Recipe=g.Key,Quantity=g.Max(x=>x.Runs)});
                plan.Parts=CraftBook.Combined(lists.Concat(batches),stock);
                if(pass==15)plan.Limited=true;
            }
            plan.Steps=made.Values.ToList();
            foreach(var s in plan.Parts.Where(x=>!x.Part.Tool && made.ContainsKey(x.Id))){
                var step=made[s.Id];
                s.Need-=Math.Min(s.Missing,(long)step.Runs*step.Recipe.Yield(s.Id));s.Missing=s.Need-s.Used;
            }
            plan.Parts.RemoveAll(x=>x.Need==0);
            return plan;
        }
    }
}
