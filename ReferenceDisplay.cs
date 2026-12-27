using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        void ItemSearch(){
            bool owned=false;
            Navigate("Item search",()=>{
                LootAction("Recipes",false,RecipeSearch);LootAction("In storage",owned,()=>{owned=!owned;tool.Index=0;DrawTool();});
                LootAction("Refresh",false,ReadInventory);
                if(owned)LootMessage(StorageLabel);
                var matches=LootItem.All.Where(x=>(!owned || storage!=null && storage.Count(x.Id)>0) &&
                    (MatchesTool(x.Name) || MatchesTool(x.Id.ToString()) || MatchesTool(x.Kind) || MatchesTool(x.Needs)))
                    .OrderByDescending(x=>x.Name.StartsWith(tool.Query,StringComparison.OrdinalIgnoreCase)).ThenBy(x=>x.Name);
                ToolList(matches,x=>ItemResult(x,()=>ItemDetails(x.Id)));
                Foot("Hover for item details. Select an item to see sources and recipes.\nSome portions copyright 2026 Elder Game, LLC.");
            },"Item, ID, category or required skill");
        }
        void ItemResult(LootItem x,Action action){
            long owned=storage==null?0:storage.Count(x.Id);
            LootRow(x.Name,owned>0?Num(owned)+" held":"#"+x.Id,String.Join("  ·  ",new[]{x.Kind,x.Needs}.Where(s=>s!="")),action,x.Id);
        }
        void ItemDetails(int id){
            var item=LootItem.Find(id);
            Navigate("Item details",()=>{
                if(active!=null){
                    LootAction("Plan / wishlist",true,()=>PlanItem(id));
                    LootAction("Alert",false,()=>NewRule(7,id));
                    LootAction("Refresh",false,ReadInventory);
                }
                LootHeading(ItemName(id),item==null?"#"+id:item.Kind+(item.Needs==""?"":"   ·   "+item.Needs));
                ItemTip((FrameworkElement)LootSummary.Children[0],id,ItemName(id));
                Detail(StorageLabel);
                if(storage!=null){
                    Dictionary<string,long> places;
                    if(storage.Places.TryGetValue(id,out places))
                        Detail(Num(storage.Count(id))+" held    "+String.Join("  ·  ",places.Select(p=>p.Key+" ×"+Num(p.Value))),green);
                    else Detail("None in this export.");
                }
                var recipes=FieldGuide.Data.Making(id).ToList();
                if(recipes.Count>0){
                    Section("Crafting  ·  "+recipes.Count);
                    foreach(var r in recipes.Take(5))RecipeRow(r,id);
                    if(recipes.Count>5)LootRow("All recipes",recipes.Count.ToString(),"",()=>RecipeSearch(id));
                }
                var uses=FieldGuide.Data.Recipes.Values.Where(r=>r.Ingredients.Any(p=>p.Options.Contains(id))).OrderBy(r=>r.Name).ToList();
                if(uses.Count>0)LootRow("Used in crafting",uses.Count+" recipes","",()=>Navigate("Uses for "+ItemName(id),()=>{
                    ToolList(uses.Where(r=>MatchesTool(r.Name) || MatchesTool(r.Skill)),r=>RecipeRow(r,0));
                },"Recipe or crafting skill"));
                if(active!=null){
                    var history=active.Loot.Entries.Where(x=>x.Type==id).GroupBy(x=>new{x.Mob,x.Area,x.Verified}).OrderByDescending(g=>g.Count());
                    if(history.Any())Section("Your pickups");
                    foreach(var group in history.Take(10)){
                        var key=group.Key;
                        if(key.Verified)LootRow(key.Mob,"×"+Num(group.Sum(x=>(long)x.Quantity)),key.Area,()=>Beast(key.Mob));
                        else Detail((key.Mob??"Other source")+"  ·  "+key.Area+"  ·  ×"+Num(group.Sum(x=>(long)x.Quantity)));
                    }
                }
                string[] sources;
                if(FieldGuide.Data.Sources.TryGetValue(id,out sources)){Section("Catalog sources");Detail(String.Join("\n",sources));}
                if(item!=null){Section("Item card");LootRows.Children.Add(ItemCard(id,item.Name,"",Math.Min(488,prefs.Width-56)));}
                Foot("Project Gorgon data v494   ·   Some portions copyright 2026 Elder Game, LLC.");
            });
        }
        static string RecipeSkill(Recipe r){return r.Skill+(r.Level>0?"  "+r.Level:"");}
        void RecipeRow(Recipe r,int id){
            string yields=String.Join(", ",r.Products.Select(p=>ItemName(p.Id)+" ×"+p.Quantity+(p.Chance<1?" ("+(100*p.Chance).ToString("0.##",US)+"%)":"")));
            LootRow(r.Name,RecipeSkill(r),(r.RandomCount>0?"Random selection  ·  ":"")+yields,()=>Materials(r,id));
        }
        void RecipeSearch(){RecipeSearch(0);}
        void RecipeSearch(int id){
            Navigate("Recipes",()=>{
                LootAction("Shopping lists",true,Shopping);
                var rows=id>0?FieldGuide.Data.Making(id):FieldGuide.Data.Recipes.Values.AsEnumerable();
                ToolList(rows.Where(r=>MatchesTool(r.Name) || MatchesTool(r.Skill) || r.Products.Any(p=>MatchesTool(ItemName(p.Id))))
                    .OrderBy(r=>r.Name),r=>RecipeRow(r,id));
                Foot("Choose a recipe to check materials against your latest storage export.");
            },"Recipe, product or crafting skill");
        }
        ShoppingList SavedList(Recipe r){
            return active==null?null:prefs.Field.Shopping.FirstOrDefault(l=>l.Player==active.Key && l.Recipe==r.Id);
        }
        void Shopping(){
            Navigate("Shopping lists",()=>{
                LootAction("Browse recipes",true,RecipeSearch);LootAction("Refresh",false,ReadInventory);
                if(!HasPlayer())return;
                LootMessage(StorageLabel);
                var lists=prefs.Field.Shopping.Where(l=>l.Player==active.Key && FieldGuide.Data.Recipes.ContainsKey(l.Recipe));
                ToolList(lists,l=>{
                    var recipe=FieldGuide.Data.Recipes[l.Recipe];
                    LootRow(recipe.Name,Num(l.Quantity)+" crafts",RecipeSkill(recipe),()=>Materials(recipe,0));
                },"Choose a recipe, set a quantity and save the list here.");
            });
        }
        void Materials(Recipe recipe,int product){
            var existing=SavedList(recipe);
            int output=product!=0?product:recipe.Products.Count==0?0:recipe.Products[0].Id;
            int batch=recipe.Yield(output);
            int runs=existing==null?1:Settings.Clip(existing.Quantity,1,99999);
            var choices=new Dictionary<int,int>();
            if(existing!=null)for(int i=0;i<Math.Min(existing.Choices.Count,recipe.Ingredients.Count);i++)
                if(existing.Choices[i]>0)choices[i]=existing.Choices[i];
            string message="";
            Navigate("Materials",()=>{
                LootAction("Refresh",false,ReadInventory);
                if(active!=null){
                    LootAction(existing==null?"Save list":"Update list",true,()=>{
                        if(!AcceptNumbers())return;
                        if(existing==null){existing=new ShoppingList{Player=active.Key,Recipe=recipe.Id};prefs.Field.Shopping.Add(existing);}
                        existing.Quantity=runs;
                        existing.Choices=recipe.Ingredients.Select((p,i)=>choices.ContainsKey(i)?choices[i]:0).ToList();
                        Remember();message="Shopping list saved.";DrawTool();
                    });
                    if(existing!=null)LootAction("Remove list",false,()=>{
                        prefs.Field.Shopping.Remove(existing);existing=null;Remember();message="List removed.";DrawTool();
                    });
                }
                LootHeading(recipe.Name,RecipeSkill(recipe)+(recipe.Cost==""?"":"   ·   "+recipe.Cost+" per craft"));
                var supply=Supply.List(recipe,runs,choices,storage);
                ToolNumber(batch>0?"Desired "+ItemName(output):"Crafts",runs*Math.Max(1,batch),1,99999*Math.Max(1,batch),
                    n=>{runs=(int)Math.Ceiling(n/(double)Math.Max(1,batch));message="";},"Set",true);
                Detail(Num(runs)+(runs==1?" craft":" crafts")+"    ·    "+String.Join(", ",recipe.Products.Select(p=>ItemName(p.Id)+" ×"+Num((long)p.Quantity*runs)+
                    (p.Chance<1 || recipe.RandomCount>0?" possible":""))),gold);
                Detail(StorageLabel);
                if(active!=null && supply.Any(x=>x.Missing>0)){
                    LootRows.Children.Add(Chip(storage==null?"Add full list to wishlist":"Add missing to wishlist",true,()=>{
                        if(!AcceptNumbers())return;
                        var missing=Supply.List(recipe,runs,choices,storage).Where(x=>x.Missing>0).ToList();
                        if(missing.Any(x=>x.Id<=0)){message="Choose a specific item for each missing group first.";DrawTool();return;}
                        foreach(var g in missing.GroupBy(x=>x.Id))Wish(g.Key,g.Sum(x=>(long)x.Missing));
                        message=missing.Count==0?"All materials available.":"Wishlist updated. Existing progress was kept.";DrawTool();
                    }));
                }
                if(message!="")Detail(message,gold);
                Section("Materials");
                foreach(var part in supply){
                    int i=supply.IndexOf(part);
                    string name=part.Id==0?part.Part.Description:ItemName(part.Id);
                    string extra=part.Part.Id==0?"Choose  ·  ":"";
                    if(part.Part.Tool)extra+=part.Part.Durability>0?"Tool wear  ·  ":"Reusable  ·  ";
                    else if(part.Part.Chance<1)extra+="Up to  ·  ";
                    LootRow(name,storage==null?"Needed ?":part.Missing==0?"Ready":"Need "+Num(part.Missing),
                        extra+"Required "+Num(part.Need)+"  ·  Available "+(storage==null?"?":Num(part.OnHand)),
                        ()=>{if(part.Part.Id!=0)ItemDetails(part.Id);else ChooseMaterial(part.Part,id=>{
                            if(id==0)choices.Remove(i);else choices[i]=id;message="";ToolBack();
                        });},part.Id);
                }
                if(recipe.Description!="")Detail(recipe.Description);
                Foot("Available counts reserve earlier ingredients. Chance-based costs use the maximum. Check tool wear and special requirements in game.");
            });
        }
        void ChooseMaterial(Material part,Action<int> pick){
            Navigate("Choose material",()=>{
                LootMessage(part.Description+"  ·  "+(part.Options.Length==0?"No exact catalog match. Verify your selection in game.":"Choose one type or pool alternatives."));
                if(part.Options.Length>0)LootAction("Pool all",true,()=>pick(0));
                IEnumerable<LootItem> candidates=part.Options.Length==0?LootItem.All:part.Options.Select(LootItem.Find).Where(x=>x!=null);
                ToolList(candidates.Where(x=>MatchesTool(x.Name)).OrderByDescending(x=>storage==null?0:storage.Count(x.Id)).ThenBy(x=>x.Name),
                    x=>ItemResult(x,()=>pick(x.Id)));
            },"Find an ingredient");
        }
        static string GearSummary(SavedGear gear){
            return gear.Place+"  ·  "+gear.Slot+"  ·  Lv "+gear.Level+
                (gear.Durability.HasValue?"  ·  "+(gear.Durability.Value*100).ToString("0.#",US)+"% durability":"");
        }
        void Equipment(){Equipment(null);}
        void Equipment(SavedGear left){
            bool similar=left!=null && !String.IsNullOrEmpty(left.Slot),damaged=false;
            Navigate(left==null?"Equipment":"Pick second piece",()=>{
                if(left!=null){
                    LootHeading(left.Name,GearSummary(left));
                    LootAction("Same slot",similar,()=>{similar=!similar;tool.Index=0;DrawTool();});
                }else LootAction("Refresh",false,ReadInventory);
                LootAction("Damaged",damaged,()=>{damaged=!damaged;tool.Index=0;DrawTool();});
                LootMessage(StorageLabel);
                if(storage==null)return;
                var pieces=storage.Items.Where(x=>x!=left && (!similar || x.Slot==left.Slot) &&
                    (!damaged || x.Durability<1) && (MatchesTool(x.Name) || MatchesTool(x.Place) || MatchesTool(x.Slot) ||
                    MatchesTool(x.Requirements(LootItem.Find(x.TypeID))) || x.TSysPowers.Concat(new[]{x.Augment})
                    .Any(p=>p!=null && (MatchesTool(p.Skill) || MatchesTool(p.Effects) || MatchesTool(p.Power)))));
                ToolList(pieces.OrderBy(x=>damaged?x.Durability:0).ThenBy(x=>x.Name),
                    x=>LootRow(x.Name,x.Rarity??"",GearSummary(x),()=>{if(left==null)Equipment(x);else CompareGear(left,x);},x.TypeID,"",x));
                Foot(left==null?"Pick a piece, then choose another to compare. Hover for exact exported powers.":"Turn off Same slot to compare across equipment slots.");
            },"Name, vault, skill or ability");
        }
        void CompareGear(SavedGear left,SavedGear right){
            Navigate("Compare gear",()=>{
                LootAction("Swap sides",false,()=>{var temp=left;left=right;right=temp;DrawTool();});
                var sides=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
                foreach(var gear in new[]{left,right}){
                    var card=new StackPanel{Margin=new Thickness(4)};
                    card.Children.Add(ItemArt(LootItem.Find(gear.TypeID),36));
                    card.Children.Add(LootLine(gear.Name,13,gold,true));
                    card.Children.Add(LootLine(GearSummary(gear),12,HintInk));
                    ItemTip(card,gear.TypeID,gear.Name,"",gear);sides.Children.Add(card);
                }
                LootRows.Children.Add(sides);Section("Stat changes   ·   left to right");
                foreach(var m in GearMetric.Compare(left,right)){
                    var line=new DockPanel{Margin=new Thickness(1,3,1,3)};
                    double d=m.Right-m.Left;
                    var change=LootLine(m.Left.ToString("0.##",US)+m.Unit+"   →   "+m.Right.ToString("0.##",US)+m.Unit+
                        (d==0?"":"   "+d.ToString("+0.##;-0.##",US)+m.Unit),12.5,d==0?HintInk:(d>0)!=m.LowerBetter?green:loss,true);
                    DockPanel.SetDock(change,Dock.Right);line.Children.Add(change);
                    line.Children.Add(LootLine(m.Name+"  ",12,Surface("TextInk")));LootRows.Children.Add(line);
                }
                foreach(bool augment in new[]{false,true}){
                    Section(augment?"Augments":"Enchantments");
                    var powers=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
                    foreach(var gear in new[]{left,right}){
                        var column=new StackPanel{Margin=new Thickness(2)};
                        foreach(var p in augment?new[]{gear.Augment}.Where(x=>x!=null):gear.Enchantments)column.Children.Add(PowerBox(p,augment));
                        if(column.Children.Count==0)column.Children.Add(LootLine("None",12,HintInk));
                        powers.Children.Add(column);
                    }
                    LootRows.Children.Add(powers);
                }
                Foot("Simple numeric stats only. Green favors higher bonuses and lower costs. Check conditional powers on the cards.");
            });
        }
    }
}
