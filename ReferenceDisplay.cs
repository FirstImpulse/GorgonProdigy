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
            var row=LootRow(x.Name,owned>0?Num(owned)+" held":"#"+x.Id,String.Join("  ·  ",new[]{x.Kind,x.Needs}.Where(s=>s!="")),action,x.Id);
            ItemMenu(row,x.Id);
        }
        void ItemDetails(int id){
            RecordCraft(id);
            var item=LootItem.Find(id);
            int pickupCount=10;
            Navigate("Item details",()=>{
                if(active!=null){
                    LootAction("Plan / wishlist",true,()=>PlanItem(id));
                }
                LootAction("Price",false,()=>PricePage(id));
                MoreActions(Option("Who likes this?",()=>GiftFans(id)),active==null?null:Option("Create pickup alert",()=>NewRule(7,id)),
                    active==null?null:Option("Refresh storage",ReadInventory));
                LootHeading(ItemName(id),item==null?"#"+id:item.Kind+(item.Needs==""?"":"   ·   "+item.Needs),id);
                ItemTip((FrameworkElement)LootSummary.Children[0],id,ItemName(id));
                Detail(StorageLabel);
                if(storage!=null){
                    Dictionary<string,long> places;
                    if(storage.Places.TryGetValue(id,out places))
                        Detail(Num(storage.Count(id))+" held    "+String.Join("  ·  ",places.Select(p=>p.Key+" ×"+Num(p.Value))),green);
                    else Detail("None in this export.");
                }
                var recipes=FieldGuide.Data.Making(id).ToList();
                if(Fold("Crafting",recipes.Count)){
                    foreach(var r in recipes.Take(5))RecipeRow(r,id);
                    if(recipes.Count>5)LootRow("All recipes",recipes.Count.ToString(),"",()=>RecipeSearch(id));
                }
                var uses=FieldGuide.Data.Recipes.Values.Where(r=>r.Ingredients.Any(p=>p.Options.Contains(id))).OrderBy(r=>r.Name).ToList();
                if(uses.Count>0)LootRow("Used in crafting",uses.Count+" recipes","",()=>Browse(new CraftFilter(),0,id));
                if(active!=null){
                    var history=active.Loot.Entries.Where(x=>x.Type==id).GroupBy(x=>new{x.Mob,x.Area,x.Verified}).OrderByDescending(g=>g.Count()).ToList();
                    if(Fold("Your pickups",history.Count)){
                        foreach(var group in history.Take(pickupCount)){
                            var key=group.Key;
                            if(key.Verified)LootRow(key.Mob,"×"+Num(group.Sum(x=>(long)x.Quantity)),key.Area,()=>Beast(key.Mob));
                            else Detail((key.Mob??"Other source")+"  ·  "+key.Area+"  ·  ×"+Num(group.Sum(x=>(long)x.Quantity)));
                        }
                        if(history.Count>pickupCount)LootRows.Children.Add(Chip("Show more sources",false,()=>{pickupCount+=10;DrawTool(false);}));
                    }
                }
                string[] sources;
                if(FieldGuide.Data.Sources.TryGetValue(id,out sources) && Fold("Catalog sources",sources.Length))Detail(String.Join("\n",sources));
                if(item!=null && Disclosure("Item card",false))LootRows.Children.Add(ItemCard(id,item.Name,"",Math.Min(488,ContentWidth-56)));
                Foot("Project Gorgon data v494   ·   Some portions copyright 2026 Elder Game, LLC.");
            });
        }
        static string RecipeSkill(Recipe r){return r.Skill+(r.Level>0?"  "+r.Level:"");}
        void RecipeRow(Recipe r,int id){
            string yields=String.Join(", ",r.Products.Select(p=>ItemName(p.Id)+" ×"+p.Quantity+(p.Chance<1?" ("+(100*p.Chance).ToString("0.##",US)+"%)":"")));
            RecipeMenu(LootRow(r.Name,RecipeSkill(r),(r.RandomCount>0?"Random selection  ·  ":"")+yields,()=>Materials(r,id)),r);
        }
        ShoppingList SavedList(Recipe r){
            return active==null?null:prefs.Field.Shopping.FirstOrDefault(l=>l.Player==active.Key && l.Recipe==r.Id);
        }
        void Shopping(){
            Navigate("Shopping lists",()=>{
                LootAction("History",false,CraftHistory);
                LootAction("Find a recipe",false,RecipeSearch);LootAction("Refresh",false,ReadInventory);
                if(!HasPlayer())return;
                LootMessage(StorageLabel);
                ReservationControls();
                OrderShopping();
                var lists=ProjectLists();
                if(lists.Count>0){
                    LootAction("Combine all",true,CombinedShopping);
                    LootAction("Make or buy",Crafts.BreakDown,PlanSettings);
                }
                if(lists.Count>0 || Plans.Shopping.Count>0)LootAction("Where to gather",false,SupplyStops);
                ToolList(lists,l=>{
                    var recipe=FieldGuide.Data.Recipes[l.Recipe];
                    LootRow(recipe.Name,Num(l.Quantity)+(l.Quantity==1?" craft":" crafts"),RecipeSkill(recipe)+(Crafts.Project==recipe.Id?"   ·   Tracked":""),()=>Materials(recipe,0));
                },Plans.Shopping.Count==0?"Choose a recipe, set a quantity and save the list here.":"No saved crafting projects.");
            });
        }
        void Materials(Recipe recipe,int product){
            RecordCraft(-recipe.Id);
            int output=product!=0?product:recipe.Products.Count==0?0:recipe.Products[0].Id;
            int batch=recipe.Yield(output);
            var existing=SavedList(recipe);
            int runs=existing==null?1:Settings.Clip(existing.Quantity,1,99999);
            var choices=CraftBook.Choices(recipe,existing);
            string message="";
            Navigate("Materials",()=>{
                existing=SavedList(recipe);
                LootActions.Children.Add(CraftStar(Crafts.Stars,recipe.Id,recipe.Name));
                Action remove=null;
                if(active!=null){
                    Action save=()=>{
                        if(existing==null){existing=new ShoppingList{Player=active.Key,Recipe=recipe.Id};prefs.Field.Shopping.Add(existing);}
                        existing.Quantity=runs;
                        existing.Choices=recipe.Ingredients.Select((p,i)=>choices.ContainsKey(i)?choices[i]:0).ToList();
                        CraftChanged();
                    };
                    LootAction(existing==null?"Save list":"Update list",true,()=>{
                        if(!AcceptNumbers())return;
                        save();message="Shopping list saved.";DrawTool();
                    });
                    bool tracked=Crafts.Project==recipe.Id && FieldEnabled(CraftWindow);
                    LootAction(tracked?"Hide tracker":"Track",tracked,()=>{
                        if(!AcceptNumbers())return;
                        if(!tracked){save();Crafts.Project=recipe.Id;}
                        prefs.Field.Window(CraftWindow).Visible=!tracked;CraftChanged();
                        message=tracked?"Tracker hidden.":"List saved. Drag the tracker by its title.";DrawTool();
                    });
                    if(existing!=null)remove=()=>{
                        RemoveRecipe(existing);existing=null;
                        CraftChanged();message="";DrawTool();
                    };
                }
                CraftRate rate;World.ByRecipe.TryGetValue(recipe.Id,out rate);
                MoreActions(Option("Compare costs",()=>{if(AcceptNumbers())BreakEven(recipe);}),
                    rate==null?null:Option("Plan XP",()=>{if(AcceptNumbers())PlanXP(rate.Skill);}),
                    active==null?null:Option("Shopping lists",()=>{if(AcceptNumbers())Shopping();}),
                    active==null?null:Option("Refresh storage",()=>{if(AcceptNumbers())ReadInventory();}),
                    remove==null?null:Option("Remove saved list",remove));
                LootHeading(recipe.Name,RecipeSkill(recipe)+(recipe.Cost==""?"":"   ·   "+recipe.Cost+" per craft"),output);
                var supply=Supply.List(recipe,runs,choices,CraftStock);
                ToolNumber(batch>0?"Quantity to make":"Crafts",runs*Math.Max(1,batch),1,99999*Math.Max(1,batch),
                    n=>{runs=(int)Math.Ceiling(n/(double)Math.Max(1,batch));message="";},"Set",true);
                Detail(Num(runs)+(runs==1?" craft":" crafts")+"    ·    "+String.Join(", ",recipe.Products.Select(p=>ItemName(p.Id)+" ×"+Num((long)p.Quantity*runs)+
                    (p.Chance<1 || recipe.RandomCount>0?" possible":""))),gold);
                CraftDetails(recipe,runs,choices);
                if(active!=null && supply.Any(x=>x.Missing>0)){
                    LootRows.Children.Add(Chip(storage==null?"Add full list to wishlist":"Add missing to wishlist",true,()=>{
                        if(!AcceptNumbers())return;
                        var missing=Supply.List(recipe,runs,choices,CraftStock).Where(x=>x.Missing>0).ToList();
                        if(missing.Any(x=>x.Id<=0)){message="Choose a specific item for each missing group first.";DrawTool();return;}
                        foreach(var g in missing.GroupBy(x=>x.Id))Wish(g.Key,g.Sum(x=>(long)x.Missing));
                        message=missing.Count==0?"All materials available.":"Wishlist updated. Existing progress was kept.";DrawTool();
                    }));
                }
                if(message!="")Detail(message,gold);
                Section(storage==null?"Materials":"Materials   ·   "+supply.Count(s=>s.Missing==0)+" of "+supply.Count+" ready");
                foreach(var part in supply){
                    int i=supply.IndexOf(part);
                    string name=part.Id==0?part.Part.Description:ItemName(part.Id);
                    string extra=part.Part.Id==0?"Choose  ·  ":"";
                    if(part.Part.Tool)extra+=part.Part.Durability>0?"Tool wear  ·  ":"Reusable  ·  ";
                    else if(part.Part.Chance<1)extra+="Up to  ·  ";
                    var itemRow=LootRow(name,storage==null?"Needed ?":part.Missing==0?"Ready":"Need "+Num(part.Missing),
                        extra+"Required "+Num(part.Need)+"  ·  Available "+(storage==null?"?":Num(part.OnHand)),
                        ()=>{if(part.Part.Id!=0)ItemDetails(part.Id);else ChooseMaterial(part.Part,id=>{
                            if(id==0)choices.Remove(i);else choices[i]=id;message="";ToolBack();
                        });},part.Id);
                    if(part.Id>0)ItemMenu(itemRow,part.Id);
                }
                if(recipe.Description!="")Detail(recipe.Description);
                Detail("Available counts reserve earlier ingredients. Chance-based costs use the maximum. Check tool wear and special requirements in game.");
                Foot(CraftStockNote);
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
