using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        const string CraftWindow="Crafting tracker";
        List<ShoppingList> ProjectLists(){
            return prefs.Field.Shopping.Where(l=>active!=null && l.Quantity>0 && l.Player==active.Key && FieldGuide.Data.Recipes.ContainsKey(l.Recipe)).ToList();
        }
        int projectRevision;
        void CraftChanged(){
            if(active!=null)ActivityOptions.AdvanceLists(active,prefs.Field,Crafts.Project);
            projectRevision++;
            FieldPanel p;
            if(panels.TryGetValue(CraftWindow,out p))p.Key=null;
            fieldSecond=-1;Remember();
        }
        static string PartName(Supply s){
            return s.Id>0?ItemName(s.Id):String.IsNullOrEmpty(s.Part.Description)?"Choose a material":s.Part.Description;
        }
        void CraftDetails(Recipe recipe,int runs,Dictionary<int,int> choices){
            var actions=new WrapPanel();
            actions.Children.Add(Chip("Ingredient tree",false,()=>{if(AcceptNumbers())IngredientTree(recipe,runs,choices);}));
            actions.Children.Add(Chip("How to learn",false,()=>{if(AcceptNumbers())Learn(recipe);}));
            LootRows.Children.Add(actions);
            int level=CraftBook.Level(active,recipe);
            if(recipe.Level>0 && level<recipe.Level)Detail(level<0?"Skill level unknown":"Need "+(recipe.Level-level)+" more levels in "+recipe.Skill,gold);
            int capacity=CraftBook.Capacity(recipe,choices,CraftStock);
            if(capacity>=0)Detail(runs>capacity?"Supplies cover "+Num(capacity)+" of "+Num(runs)+(runs==1?" craft.":" crafts."):
                "Supplies for "+Num(capacity)+(capacity==1?" craft.":" crafts."),gold);
            if(!Disclosure("XP and cost per craft",false))return;
            int made=CraftBook.Count(active==null?null:active.Report,recipe);
            var panel=new StackPanel();
            string history=made<0?"No craft count":made>0?HistoryText(made):"First craft"+(recipe.FirstXP>0?"  ·  "+Num(recipe.FirstXP)+" base XP":"");
            panel.Children.Add(LootLine(history+"   ·   "+Cash(new Market(Crafts).Cost(recipe,choices))+" per craft",12,HintInk));
            CraftRate rate;
            if(World.ByRecipe.TryGetValue(recipe.Id,out rate)){
                SheetSkill entry;
                string name=Sheet.ShowName(rate.Skill);
                int bonus=active!=null && active.Report!=null && active.Report.Skills.TryGetValue(name,out entry)?entry.BonusLevels:0;
                int rank=active==null?-1:active.Levels(name).Regular;
                long repeat=rate.Award(Math.Max(0,rank-bonus),false);
                string note=rank<0?" base XP":repeat<rate.Repeat?" XP (base "+Num(rate.Repeat)+")":" XP";
                panel.Children.Add(LootLine("Repeat   ·   "+Num(repeat)+note+"   ·   "+World.BySkill[rate.Skill].Name,12,HintInk));
                if(made!=0 && recipe.FirstXP>0)panel.Children.Add(LootLine("First craft value   ·   "+Num(recipe.FirstXP)+" XP",12,HintInk));
            }
            LootRows.Children.Add(Tile(panel));
        }
        // Expand only the selected paths. A branch describes one way to craft the
        // full quantity, independently of the other branches and vault allocations.
        void IngredientTree(Recipe recipe,int runs,Dictionary<int,int> choices){
            var expanded=new HashSet<string>();
            var selected=new Dictionary<string,int>();
            Navigate("Ingredient tree",()=>{
                LootHeading(recipe.Name,Num(runs)+(runs==1?" craft":" crafts"));
                TreeParts(recipe,runs,choices,"",new HashSet<int>(),expanded,selected);
                Foot("Expand a material to see ways to make the full amount. Random outputs have no guaranteed batch size. Choose a specific material on the list for pooled ingredients.");
            });
        }
        void TreeParts(Recipe r,int runs,Dictionary<int,int> choices,string path,HashSet<int> ancestors,
            HashSet<string> expanded,Dictionary<string,int> selected){
            ancestors.Add(r.Id);
            var parts=Supply.List(r,runs,choices,CraftStock);
            if(parts.Count==0)Detail("No material requirements listed.");
            for(int i=0;i<parts.Count;i++){
                var s=parts[i];string branch=path+"/"+i;
                int id=s.Id;
                if(id==0)selected.TryGetValue(branch,out id);
                var options=FieldGuide.Data.Making(id).OrderByDescending(x=>x.Yield(id)>0).ThenBy(x=>x.Level).ToList();
                bool open=expanded.Contains(branch);
                var line=new DockPanel{Margin=new Thickness(Math.Min(5,ancestors.Count-1)*13,2,0,1)};
                if(options.Count!=0){
                    var toggle=Chip(open?"−":"+",open,()=>{if(!expanded.Remove(branch))expanded.Add(branch);DrawTool(false);});
                    toggle.Width=29;toggle.ToolTip=(open?"Collapse ":"Expand ")+ItemName(id);
                    line.Children.Add(toggle);
                }
                var name=id==0?PartName(s):ItemName(id);
                var item=new Button{Content=Pair(LootLine(name,13,Surface("TextInk"),true),CardLabel("×"+Num(s.Need),13,gold)),
                    Style=(Style)win.FindResource("MenuChoice"),Background=Surface("CardBrush"),Padding=new Thickness(8,6,8,6)};
                if(id!=0)ItemTip(item,id,name);
                item.Click+=delegate{
                    if(id!=0)ItemDetails(id);
                    else ChooseMaterial(s.Part,x=>{selected[branch]=x;ToolBack();});
                };
                line.Children.Add(item);LootRows.Children.Add(line);
                if(!open)continue;
                foreach(var sub in options){
                    int batch=sub.Yield(id);
                    long count=batch>0?(s.Need+batch-1)/batch:0;
                    string key=branch+"-"+sub.Id;
                    bool cycle=ancestors.Contains(sub.Id),deep=ancestors.Count>=10,large=count>99999;
                    bool canExpand=!cycle && !deep && !large && count>0;
                    bool show=canExpand && (options.Count==1 || expanded.Contains(key));
                    string text=cycle?"Already in this branch":deep?"Open separately":large?"Over 99,999 crafts":count==0?"Variable yield":Num(count)+(count==1?" craft":" crafts");
                    var pick=Chip("",show,()=>{
                        if(!canExpand || options.Count==1){Materials(sub,id);return;}
                        if(!expanded.Remove(key))expanded.Add(key);DrawTool(false);
                    });
                    pick.Content=LootLine((options.Count>1 && canExpand?(show?"−  ":"+  "):"")+sub.Name+"   ·   "+RecipeSkill(sub)+"   ·   "+text,12.5,gold);
                    pick.Margin=new Thickness(Math.Min(5,ancestors.Count)*13,1,0,1);LootRows.Children.Add(pick);
                    if(show)TreeParts(sub,(int)count,CraftBook.Choices(sub,SavedList(sub)),key,ancestors,expanded,selected);
                }
            }
            ancestors.Remove(r.Id);
        }
        void CombinedShopping(){
            bool missingOnly=false;string message="";
            Navigate("Combined list",()=>{
                var lists=ProjectLists();
                if(lists.Count==0){LootMessage("Save a recipe to start a list.");return;}
                var plan=MaterialPlan.Build(lists,CraftStock,Crafts);
                var parts=plan.Parts;
                LootAction("Make or buy",Crafts.BreakDown,PlanSettings);
                LootAction("Locations",false,SupplyStops);
                bool tracked=Crafts.Project==-1 && FieldEnabled(CraftWindow);
                LootAction(tracked?"Hide tracker":"Track all",tracked,()=>{
                    Crafts.Project=-1;prefs.Field.Window(CraftWindow).Visible=!tracked;CraftChanged();DrawTool(false);
                });
                LootAction("Missing",missingOnly,()=>{missingOnly=!missingOnly;tool.Index=0;DrawTool();});
                LootAction("Refresh",false,ReadInventory);
                LootHeading(Num(lists.Count)+(lists.Count==1?" saved recipe":" saved recipes"),CraftStockNote);
                if(storage!=null)LootRows.Children.Add(CraftProgress(parts));
                if(plan.Limited)Detail("Some requirements remain unexpanded.",gold);
                if(Fold("Craft these first",plan.Steps.Count,false))foreach(var step in plan.Steps.AsEnumerable().Reverse())
                    LootRow(step.Recipe.Name,"×"+Num(step.Runs),"Make "+ItemName(step.Item),()=>Materials(step.Recipe,step.Item));
                if(storage!=null && parts.Any(s=>s.Missing>0)){
                    LootRows.Children.Add(Chip("Add missing to wishlist",true,()=>{
                        var missing=parts.Where(x=>x.Missing>0).ToList();
                        if(missing.Any(x=>x.Id==0)){message="Choose a specific material for each missing group and save that list first.";DrawTool();return;}
                        foreach(var g in missing.GroupBy(x=>x.Id))Wish(g.Key,g.Sum(x=>x.Missing));
                        message="Wishlist updated.";DrawTool();
                    }));
                }
                if(message!="")Detail(message,gold);
                ToolList(parts.Where(s=>!missingOnly || s.Missing>0).OrderByDescending(s=>s.Missing).ThenBy(PartName),s=>{
                    LootRow(PartName(s),storage==null?"×"+Num(s.Need):s.Missing==0?"Ready":"Need "+Num(s.Missing),
                        (storage==null?"Unknown":Num(s.Used))+" / "+Num(s.Need)+(s.Part.Tool?"   ·   Tool":""),
                        ()=>{if(s.Id!=0)ItemDetails(s.Id);else Shopping();},s.Id);
                },"No missing materials.");
                Foot("Each stack is counted once. Reusable tools are shared. Set choices and quantities on individual lists.");
            });
        }
        StackPanel CraftProgress(List<Supply> parts){
            long need=parts.Sum(s=>s.Need),used=parts.Sum(s=>s.Used);
            double fraction=need==0?1:(double)used/need;
            var bar=new StackPanel();
            bar.Children.Add(Pair(CardLabel(Num(used)+" / "+Num(need)+" materials",12,HintInk),
                CardLabel((int)Math.Floor(fraction*100)+"%",13,used==need?green:gold,true)));
            bar.Children.Add(Gauge(fraction,green));return bar;
        }
        void DrawCraft(FieldPanel p){
            var lists=ProjectLists().Where(l=>Crafts.Project==-1 || l.Recipe==Crafts.Project).ToList();
            if(lists.Count==0){
                bool finished=ActivityOptions.Finished.Any(l=>Crafts.Project==-1 || Crafts.Project==l.Recipe);
                p.Body.Children.Add(PanelButton(finished?"✓  Project complete":"Choose a shopping list","›",finished?(Action)CraftHistory:Shopping));return;
            }
            var parts=MaterialPlan.Build(lists,CraftStock,Crafts).Parts;
            string title=Crafts.Project==-1?"Combined list   ·   "+lists.Count:FieldGuide.Data.Recipes[lists[0].Recipe].Name+"   ×"+Num(lists[0].Quantity);
            p.Body.Children.Add(LootLine(title,14,Surface("TextInk"),true));
            if(storage!=null)p.Body.Children.Add(CraftProgress(parts));
            var rows=new StackPanel();
            foreach(var s in parts.OrderByDescending(x=>x.Missing)){
                var row=Pair(LootLine(PartName(s),12.5,Surface("TextInk")),
                    CardLabel((storage==null?"?":Num(s.Used))+" / "+Num(s.Need),12.5,storage==null?HintInk:s.Missing>0?gold:green,true));
                if(s.Id!=0)ItemTip(row,s.Id,ItemName(s.Id));
                row.Margin=new Thickness(0,2,0,2);rows.Children.Add(row);
            }
            p.Body.Children.Add(new ScrollViewer{Content=rows,MaxHeight=208,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
            p.Body.Children.Add(LootLine(storage==null?"Export storage to see progress.":CraftStockNote,11.5,HintInk));
        }
        void ProjectSettings(){
            if(active==null){LootMessage("Log in to track a project.");return;}
            var lists=ProjectLists();
            var pick=lists.FirstOrDefault(l=>l.Recipe==Crafts.Project);
            if(Crafts.Project==-1 && lists.Count>0)LootRow("Combined list",Num(lists.Count),"",CombinedShopping);
            else if(pick!=null){
                var r=FieldGuide.Data.Recipes[pick.Recipe];
                LootRow(r.Name,"×"+Num(pick.Quantity),"",()=>Materials(r,0));
            }else Detail("Choose a recipe and press Track to keep its shopping list on screen.");
            LootAction("Recipes",false,RecipeSearch);
            if(lists.Count>0)LootAction("Lists",false,Shopping);
        }
        Sheet craftSheet;
        void TickCraft(long now){
            bool show=active!=null && FieldEnabled(CraftWindow);
            bool viewing=page==10 && tool!=null && active!=null;
            bool reading=viewing && (tool.Title=="Recipes" || tool.Title=="Materials" || tool.Title=="Shopping lists" ||
                tool.Title=="Combined list" || tool.Title=="Use an ingredient" || tool.Title=="Inventory" ||
                tool.Title=="Make or buy" || tool.Title=="Where to gather" || tool.Title=="XP planner");
            if(viewing && (reading || tool.Title=="My collection") && craftSheet!=active.Report){
                craftSheet=active.Report;
                if(tool.Dismiss==null && !F<ScrollViewer>("ToolScroll").IsKeyboardFocusWithin)DrawTool(false);
            }
            if((show || reading || WatchAdventureInventory(now)) && now>=nextStorageCheck && !readingStorage){
                nextStorageCheck=now+5;ReadInventory(true);
            }
            DisplayField(CraftWindow,show,show?active.Key+"|"+Crafts.Project+"|"+storageRevision+"|"+(active.Report==null?0:active.Report.At.Ticks)+"|"+projectRevision+"|"+(now/60):"",DrawCraft);
        }
    }
}
