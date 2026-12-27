using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        void PlanXP(string key){
            var skills=World.Rates.Select(x=>x.Skill).Distinct().Select(k=>World.BySkill[k]).OrderBy(x=>x.Name).ToList();
            var skill=skills.FirstOrDefault(x=>x.Key==key)??skills.First();
            var options=new[]{"Recommended","XP per craft","XP per council","Fewest crafts"};
            int sort=0,mode=0,manual=-1,goal=Crafts.PlanGoal;
            bool ready=false;
            Navigate("XP planner",()=>{
                string name=Sheet.ShowName(skill.Key);
                SheetSkill sheet=null;
                if(active!=null && active.Report!=null)active.Report.Skills.TryGetValue(name,out sheet);
                int bonus=sheet==null?0:sheet.BonusLevels;
                int level=active==null?-1:active.Levels(name).Regular;
                bool known=manual>=0 || level>=0;
                int start=manual>=0?manual:Math.Max(0,level-bonus);
                long next=0,progress=0;
                if(manual<0 && sheet!=null && sheet.Level==level && sheet.RegularTarget>0 && sheet.RegularXP>=0){
                    next=sheet.RegularTarget;progress=sheet.RegularXP;
                    if(active.Regular.Earned.ContainsKey(name))progress=active.NextLevel(name)??sheet.RegularXP;
                }
                int cap=Math.Min(125,skill.Levels.Length);
                int end=Math.Min(goal,cap);
                LootAction("Skill",mode==1,()=>{mode=mode==1?0:1;DrawTool();});
                LootAction("Levels",mode==2,()=>{mode=mode==2?0:2;DrawTool();});
                LootAction("Sort",mode==3,()=>{mode=mode==3?0:3;DrawTool();});
                LootAction("Ready",ready,()=>{ready=!ready;tool.Index=0;DrawTool();});
                tool.Dismiss=null;
                if(mode!=0)tool.Dismiss=()=>{mode=0;DrawTool();};
                if(mode==1){
                    Section("Choose a skill");
                    foreach(var s in skills)LootRows.Children.Add(Chip(s.Name,s==skill,()=>{
                        skill=s;Crafts.PlanSkill=s.Key;manual=-1;mode=0;tool.Index=0;Remember();DrawTool();
                    }));
                    return;
                }
                if(mode==2){
                    Section(skill.Name+"   ·   Earned levels");
                    int current=start,target=Math.Max(1,end);
                    ToolNumber("Starting level",start,0,125,n=>current=n,null,true);
                    ToolNumber("Target level",target,1,Math.Max(1,cap),n=>target=n,null,true);
                    LootRows.Children.Add(Chip("Apply",true,()=>{
                        if(!AcceptNumbers())return;
                        if(target<=current){Foot("Set a target higher than your starting level.");return;}
                        if(current!=start || !known)manual=current;
                        goal=target;Crafts.PlanGoal=target;mode=0;Remember();DrawTool();
                    }));
                    LootRows.Children.Add(Chip("Use character level",false,()=>{manual=-1;mode=0;DrawTool();}));
                    Detail("Enter earned levels before bonuses. A manual start assumes an empty XP bar. The game may require an unlock along the way.");
                    return;
                }
                if(mode==3){
                    for(int i=0;i<options.Length;i++){
                        int k=i;LootRows.Children.Add(Chip(options[k],sort==k,()=>{sort=k;mode=0;tool.Index=0;DrawTool();}));
                    }
                    PriceSwitch();Detail("Recommended puts available materials first, then ranks by XP per craft and lower input cost.");return;
                }
                LootHeading(skill.Name+"   ·   "+(known?"Level "+start:"Set starting level")+(end>start?" → "+end:""),
                    options[sort]+"   ·   "+(next>0?Num(progress)+" / "+Num(next)+" XP":known?"Starting at 0 XP":"Level 0 preview")+
                    (bonus>0?"   ·   +"+bonus+" bonus":""));
                if(!known || end<=start)Detail(!known?"Choose Levels for a personal estimate.":"Choose a higher target if the XP table allows it.",gold);
                if(ready && storage==null){Detail(StorageLabel);return;}
                var m=new Market(Crafts);
                var estimates=World.Rates.Where(x=>x.Skill==skill.Key).Select(x=>{
                    var r=FieldGuide.Data.Recipes[x.Id];
                    bool first=CraftBook.Count(active==null?null:active.Report,r)==0 && r.FirstXP>0;
                    long xp=x.Award(start,first);
                    var choices=CraftBook.Choices(r,SavedList(r));
                    var cost=m.Cost(r,choices);
                    bool available=storage!=null && Supply.List(r,1,choices,storage).All(p=>p.Missing==0);
                    bool eligible=name==r.SkillKey?start+bonus>=r.Level:r.Level==0 || CraftBook.Level(active,r)>=r.Level;
                    long? count=known && eligible?x.CraftsTo(skill.Levels,start,end,progress,next,first):null;
                    return new{Recipe=r,XP=xp,First=first,Cost=cost,Available=available,Eligible=eligible,Count=count,
                        Efficiency=cost>0 && r.Cost==""?xp/cost:null,Repeat=x.Award(start,false)};
                }).Where(x=>MatchesTool(x.Recipe.Name) && (!ready || x.Available));
                var ordered=estimates.OrderByDescending(x=>x.Eligible)
                    .ThenByDescending(x=>sort==0 && x.Available)
                    .ThenByDescending(x=>sort==2?x.Efficiency??-1:sort==3?-(double)(x.Count??long.MaxValue):x.XP)
                    .ThenBy(x=>x.Cost??double.MaxValue).ThenBy(x=>x.Recipe.Name);
                ToolList(ordered,x=>{
                    string runs=!x.Eligible?"Requires "+RecipeSkill(x.Recipe):!known || end<=start?"":x.Count.HasValue?
                        Num(x.Count.Value)+" crafts to "+end:"Cannot reach "+end+" alone";
                    var label=new[]{x.First?"First craft":null,x.Available?"Ready":null,runs};
                    string info=String.Join("   ·   ",label.Where(v=>!String.IsNullOrEmpty(v)));
                    string price=Cash(x.Cost)+(x.Efficiency.HasValue?"   ·   "+x.Efficiency.Value.ToString("0.##",US)+" XP/c":"");
                    var row=LootRow(x.Recipe.Name,Num(x.XP)+" XP",info+(info==""?"":"\n")+price+(x.First?"   ·   Repeat "+Num(x.Repeat)+" XP":""),
                        ()=>Materials(x.Recipe,0));
                    RecipeMenu(row,x.Recipe);
                });
                Foot("Estimates include first crafts and repeat XP drop-off. Unreported counts use repeat XP. Bonuses, unlocks and extra fees may change results. "+
                    (Crafts.Personal?"Personal prices.":"Base prices."));
            },"Find a recipe in this skill");
        }
        void PlanSettings(){
            Navigate("Make or buy",()=>{
                LootAction(Crafts.BreakDown?"Breakdown on":"Breakdown off",Crafts.BreakDown,()=>{
                    Crafts.BreakDown=!Crafts.BreakDown;CraftChanged();DrawTool();
                });
                LootAction("Reset choices",false,()=>{Crafts.Sources.Clear();CraftChanged();DrawTool();});
                var lists=ProjectLists();var plan=MaterialPlan.Build(lists,storage,Crafts);
                LootMessage("Break down missing ingredients into raw materials. Pick an item to change how you get it.");
                if(plan.Limited)Detail("Large project. Some ingredients remain unexpanded.",gold);
                var ids=plan.Steps.Select(x=>x.Item).Concat(plan.Parts.Select(x=>x.Id)).Where(id=>id>0 && MaterialPlan.Routes(id).Any()).Distinct();
                ToolList(ids.Where(id=>MatchesTool(ItemName(id))),id=>{
                    var pick=Crafts.Sources.FirstOrDefault(x=>x.Item==id);
                    var step=plan.Steps.FirstOrDefault(x=>x.Item==id);
                    string choice=pick==null?"Auto":pick.Recipe==0?"Buy":"Make";
                    LootRow(ItemName(id),choice,step==null?"No batch planned":step.Recipe.Name+"   ×"+Num(step.Runs),()=>ChooseRoute(id),id);
                },"No craftable ingredients in these lists. Choose specific materials for interchangeable groups.");
                Foot("Auto uses the lowest level guaranteed recipe and skips loops. Changes apply to this character’s saved lists and tracker.");
            },"Find a material");
        }
        void ChooseRoute(int id){
            Action<int> use=recipe=>{
                Crafts.Sources.RemoveAll(x=>x.Item==id);
                if(recipe>=0)Crafts.Sources.Add(new SourceChoice{Item=id,Recipe=recipe});
                Crafts.BreakDown=true;CraftChanged();ToolBack();
            };
            Navigate("Material source",()=>{
                LootHeading(ItemName(id),"Select a recipe to make it yourself.");
                LootAction("Auto",false,()=>use(-1));LootAction("Buy or gather",false,()=>use(0));
                var market=new Market(Crafts);
                ToolList(MaterialPlan.Routes(id),r=>LootRow(r.Name,"×"+r.Yield(id),RecipeSkill(r)+"   ·   "+Cash(market.Cost(r))+" per batch",()=>use(r.Id)));
                Foot("A route that would create a loop stays on the shopping list.");
            });
        }
        void SupplyStops(){
            Navigate("Where to gather",()=>{
                var plan=MaterialPlan.Build(ProjectLists(),storage,Crafts);
                var missing=plan.Parts.Where(x=>x.Missing>0 && MatchesTool(PartName(x))).ToList();
                if(storage==null)LootMessage("No storage snapshot. Showing full requirements.");
                var locations=new Dictionary<string,List<Supply>>();
                foreach(var s in missing){
                    string[] places;
                    if(!World.Places.TryGetValue(s.Id.ToString(),out places))places=new[]{"Other sources"};
                    foreach(string area in places){
                        if(!locations.ContainsKey(area))locations.Add(area,new List<Supply>());
                        locations[area].Add(s);
                    }
                }
                if(locations.Count==0)Detail("No matching shortages.");
                foreach(var g in locations.OrderByDescending(x=>x.Value.Count).ThenBy(x=>x.Key)){
                    if(!Fold(g.Key,g.Value.Count,locations.Count<=5))continue;
                    foreach(var s in g.Value)LootRow(PartName(s),"×"+Num(s.Missing),s.Id==0?"Pick a specific material on the saved list":"View sources",
                        ()=>{if(s.Id!=0)ItemDetails(s.Id);else Shopping();},s.Id);
                }
                Foot("Catalog NPC and quest locations. An item can have several sources. Count its shortage only once.");
            },"Search missing materials");
        }
    }
}
