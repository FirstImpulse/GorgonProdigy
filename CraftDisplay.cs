using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        CraftProfile Crafts {get{return prefs.Field.Profile(active==null?"":active.Key);}}
        static readonly string[] craftSort={"Name","Required level","Fewest missing","Most owned","Crafting cost","Skill name"};
        static readonly string[] craftHistory={"Any history","Crafted","Never crafted","Unreported"};
        static readonly string[] craftStock={"Any materials","Ready","Missing","One away"};
        static string HistoryText(int n){return n<0?"Unreported":n==0?"First craft":"Crafted ×"+Num(n);}
        string CostText(Recipe recipe){return Cash(new Market(Crafts).Cost(recipe,CraftBook.Choices(recipe,SavedList(recipe))));}
        void RecordCraft(int id){Crafts.Visit(id);Remember();}
        Button CraftStar<T>(List<T> stars,T value,string name){
            bool on=stars.Contains(value);
            var b=Chip(on?"★":"☆",on,()=>{
                if(!AcceptNumbers())return;
                if(!stars.Remove(value))stars.Add(value);
                Remember();DrawTool(false);
            });
            b.FontSize=18;b.Width=32;b.Padding=new Thickness(0);b.ToolTip=(on?"Unstar ":"Star ")+name;
            AutomationProperties.SetName(b,(string)b.ToolTip);return b;
        }
        void StarRow(FrameworkElement content,Button star,Action open,string title,int product=0){
            var row=new DockPanel{Margin=new Thickness(0,0,1,4)};
            star.Margin=new Thickness(0,0,3,0);row.Children.Add(star);
            var b=new Button{Style=(Style)win.FindResource("MenuChoice"),Background=Surface("CardBrush"),Content=content,
                Padding=new Thickness(9,6,8,7),Tag=title};
            AutomationProperties.SetName(b,title);
            b.Click+=delegate{open();};
            if(product>0)ItemTip(b,product,ItemName(product));else b.ToolTip=title;
            row.Children.Add(b);LootRows.Children.Add(row);
        }
        void CraftRow(CraftResult x,int product,int sort){
            var r=x.Recipe;
            var body=new StackPanel();
            body.Children.Add(LootLine(r.Name,14,Surface("TextInk"),true));
            string detail=RecipeSkill(r);
            if(sort==4)detail+="   ·   "+CostText(r);
            else if(sort==3 && storage!=null)detail+="   ·   "+Num(x.Owned)+" owned";
            else if(x.Made>=0)detail+="   ·   "+HistoryText(x.Made);
            else if(active!=null && active.Report!=null && active.Report.RecipeCompletions.Count>0)detail+="   ·   Unreported";
            body.Children.Add(LootLine(detail,12,HintInk));
            string status=storage==null?"Materials unknown":x.Missing==0?"Materials ready":x.MissingKinds==1?"One ingredient short   ·   ×"+Num(x.Missing):"Missing "+Num(x.Missing)+" items";
            if(!x.Within)status+=(x.Level<0?"   ·   Level unknown":"   ·   Need "+(r.Level-x.Level)+" more level"+(r.Level-x.Level==1?"":"s"));
            body.Children.Add(LootLine(status,12,storage==null?HintInk:x.Missing==0 && x.Within?green:gold,true));
            int icon=product!=0?product:r.Products.Count==0?0:r.Products[0].Id;
            var line=new DockPanel();
            if(icon>0 && LootItem.Find(icon)!=null)line.Children.Add(ItemArt(LootItem.Find(icon),34));
            line.Children.Add(body);
            StarRow(line,CraftStar(Crafts.Stars,r.Id,r.Name),()=>Materials(r,product),r.Name,icon);
            RecipeMenu(((DockPanel)LootRows.Children[LootRows.Children.Count-1]).Children.OfType<Button>().Last(),r);
        }
        void RecipeSearch(){Browse(null);}
        void RecipeSearch(int id){Browse(new CraftFilter(),id);}
        void Browse(CraftFilter preset,int product=0,int ingredient=0){
            var profile=Crafts;
            var filter=preset??profile.Filter;
            var source=product==0?FieldGuide.Data.Recipes.Values.AsEnumerable():FieldGuide.Data.Making(product);
            if(ingredient!=0)source=source.Where(r=>r.Ingredients.Any(p=>p.Options.Contains(ingredient)));
            CraftBook book=null;GearReport last=null;Sheet sheet=null;int revision=-1;
            CraftFilter draft=null;
            int panel=0;
            Action<CraftFilter> apply=f=>{
                filter=f;panel=0;tool.Index=0;
                if(preset==null){profile.Filter=f;Remember();}
                DrawTool();
            };
            Navigate("Recipes",()=>{
                tool.Dismiss=null;
                if(panel!=0){
                    tool.Dismiss=()=>{panel=0;DrawTool();};
                    Btn("Back").ToolTip="Back to results";
                }
                LootAction("Filter"+(filter.Active?" •":"")+"  ▾",panel==1 || filter.Active,()=>{
                    draft=filter.Copy();panel=panel==1?0:1;DrawTool();
                });
                LootAction("Sort  ▾",panel==2,()=>{panel=panel==2?0:2;DrawTool();});
                if(panel==1){CraftFilters(draft,apply);return;}
                if(panel==2){
                    Section("Sort by");
                    for(int i=0;i<craftSort.Length;i++){
                        int pick=i;LootRows.Children.Add(Chip(craftSort[i],filter.Sort==i,()=>{var f=filter.Copy();f.Sort=pick;apply(f);}));
                    }
                    PriceSwitch();Detail("Cost uses expected consumption. Personal prices fall back to base values. Extra fees are excluded.");
                    return;
                }
                var report=active==null?null:active.Report;
                if(book==null || last!=storage || sheet!=report || revision!=projectRevision){
                    book=new CraftBook(source,CraftStock,active,ProjectLists());last=storage;sheet=report;revision=projectRevision;
                }
                var rows=book.Find(tool.Query,profile,filter);
                var labels=new List<string>();
                if(ingredient!=0)labels.Add("Uses "+ItemName(ingredient));
                if(product!=0)labels.Add("Makes "+ItemName(product));
                if(filter.Skill!="")labels.Add(filter.Skill);
                if(filter.Min!=0 || filter.Max!=125)labels.Add("Lv "+filter.Min+"–"+filter.Max);
                if(filter.Within)labels.Add("My level");
                if(filter.Materials>0)labels.Add(craftStock[filter.Materials]);
                if(filter.History>0)labels.Add(craftHistory[filter.History]);
                if(filter.Stars)labels.Add("★ Recipes");
                if(filter.SkillStars)labels.Add("★ Skills");
                var count=CardLabel(Num(rows.Count)+(rows.Count==1?" recipe":" recipes"),12.5,gold,true);
                count.Margin=new Thickness(5,0,0,0);count.VerticalAlignment=VerticalAlignment.Center;LootActions.Children.Add(count);
                labels.Add("By "+craftSort[filter.Sort].ToLowerInvariant());
                LootMessage(String.Join("   ·   ",labels));
                if(filter.Materials!=0 && storage==null)Detail(StorageLabel,gold);
                else ToolList(rows,x=>CraftRow(x,product,filter.Sort),filter.Active?"No matching recipes. Try clearing the filters.":"No matches. Try another name or ingredient.");
                if(rows.Count==0 && filter.Active)LootRows.Children.Add(Chip("Clear filters",false,()=>apply(new CraftFilter{Sort=filter.Sort})));
                if(rows.Count==0 || storage==null)LootRows.Children.Add(Chip("Refresh storage",false,ReadInventory));
                Foot(filter.Sort==4?(Crafts.Personal?"Personal prices":"Base prices")+" per craft. Fees excluded.":storage==null && filter.Materials!=0?"":CraftStockNote);
            },"Recipe, product, skill or ingredient");
        }
        void CraftFilters(CraftFilter draft,Action<CraftFilter> apply){
            var bar=new WrapPanel();
            bar.Children.Add(Chip("Apply",true,()=>{
                if(!AcceptNumbers())return;
                if(draft.Min>draft.Max){Foot("Minimum level must be at or below maximum level.");return;}
                apply(draft);
            }));
            bar.Children.Add(Chip("Clear filters",false,()=>apply(new CraftFilter{Sort=draft.Sort})));
            LootSummary.Children.Add(bar);
            Section("Crafting skill");
            LootRows.Children.Add(Chip((draft.Skill==""?"All skills":draft.Skill)+"   ›",draft.Skill!="",()=>{
                if(AcceptNumbers())PickSkill(draft);
            }));
            ToolNumber("Minimum level",draft.Min,0,125,n=>draft.Min=n,"Set",true);
            ToolNumber("Maximum level",draft.Max,0,125,n=>draft.Max=n,"Set",true);
            Action<string,bool,Action<bool>> check=(name,on,set)=>{
                var c=new CheckBox{Content=name,IsChecked=on,Foreground=Surface("TextInk"),Margin=new Thickness(1,4,0,5)};
                c.Click+=delegate{set(c.IsChecked==true);};LootRows.Children.Add(c);
            };
            check("Within my skill level",draft.Within,b=>draft.Within=b);
            check("Starred recipes",draft.Stars,b=>draft.Stars=b);
            check("Starred skills",draft.SkillStars,b=>draft.SkillStars=b);
            Action<string[],int,Action<int>> options=(names,current,set)=>{
                var panel=new WrapPanel{Margin=new Thickness(0,4,0,1)};
                for(int n=0;n<names.Length;n++){
                    int i=n;panel.Children.Add(Chip(names[i],i==current,()=>{if(AcceptNumbers()){set(i);DrawTool(false);}}));
                }
                LootRows.Children.Add(panel);
            };
            options(craftStock,draft.Materials,i=>draft.Materials=i);
            options(craftHistory,draft.History,i=>draft.History=i);
            Foot("Ready checks ingredients for one craft. Your skill level, tools, fees and other requirements can still limit crafting.");
        }
        void PickSkill(CraftFilter draft){
            Navigate("Crafting skill",()=>{
                LootAction("All skills",draft.Skill=="",()=>{draft.Skill="";ToolBack();});
                ToolList(FieldGuide.Data.Recipes.Values.GroupBy(r=>r.Skill).Where(g=>MatchesTool(g.Key))
                    .OrderByDescending(g=>Crafts.Skills.Contains(g.Key)).ThenBy(g=>g.Key),g=>{
                    StarRow(Pair(LootLine(g.Key,13,Surface("TextInk"),true),CardLabel(Num(g.Count()),12,gold)),
                        CraftStar(Crafts.Skills,g.Key,g.Key),()=>{draft.Skill=g.Key;ToolBack();},g.Key);
                });
            },"Find a skill");
        }
        void IngredientSearch(){
            var ids=FieldGuide.Data.Recipes.Values.SelectMany(r=>r.Ingredients).SelectMany(p=>p.Options).Distinct()
                .Select(LootItem.Find).Where(i=>i!=null).ToList();
            bool held=false;
            Navigate("Use an ingredient",()=>{
                LootAction("In storage",held,()=>{held=!held;tool.Index=0;DrawTool();});
                LootAction("Refresh",false,ReadInventory);
                if(held)LootMessage(StorageLabel);
                ToolList(ids.Where(i=>MatchesTool(i.Name) && (!held || storage!=null && storage.Count(i.Id)>0))
                    .OrderByDescending(i=>i.Name.StartsWith(tool.Query,StringComparison.OrdinalIgnoreCase)).ThenBy(i=>i.Name),
                    i=>ItemResult(i,()=>{RecordCraft(i.Id);Browse(new CraftFilter(),0,i.Id);}));
                Foot("Choose an ingredient to find recipes that use it, including alternatives.");
            },"Find an ingredient");
        }
        void RecentCrafts(){
            Navigate("Recently viewed",()=>{
                if(Crafts.Recent.Count==0){LootMessage("Open an item or recipe to find it here later.");return;}
                foreach(int id in Crafts.Recent.ToList()){
                    Recipe recipe;
                    if(id<0 && FieldGuide.Data.Recipes.TryGetValue(-id,out recipe))RecipeRow(recipe,0);
                    else if(id>0 && LootItem.Find(id)!=null)ItemResult(LootItem.Find(id),()=>ItemDetails(id));
                }
            });
        }
        void Collection(){
            bool starred=false;
            Navigate("My collection",()=>{
                LootAction("History",false,CraftHistory);
                var sheet=active==null?null:active.Report;
                LootAction("★ Skills",starred,()=>{starred=!starred;tool.Index=0;DrawTool();});
                LootAction("★ Recipes",false,()=>Browse(new CraftFilter{Stars=true}));
                LootAction("First crafts",false,()=>Browse(new CraftFilter{History=2}));
                if(sheet==null || sheet.RecipeCompletions.Count==0)LootMessage("Craft history needs a character sheet with recipe counts.");
                else LootMessage("Progress counts only recipes listed on your sheet. Choose a skill to browse it.");
                ToolList(FieldGuide.Data.Recipes.Values.GroupBy(r=>r.Skill)
                    .Where(g=>MatchesTool(g.Key) && (!starred || Crafts.Skills.Contains(g.Key)))
                    .OrderByDescending(g=>Crafts.Skills.Contains(g.Key)).ThenBy(g=>g.Key),g=>{
                    int made=g.Count(r=>CraftBook.Count(sheet,r)>0),first=g.Count(r=>CraftBook.Count(sheet,r)==0);
                    int known=first+made;
                    var body=new StackPanel();
                    body.Children.Add(Pair(LootLine(g.Key,14,Surface("TextInk"),true),
                        CardLabel(known==0?"—":(100*made/known)+"%",13,gold,true)));
                    body.Children.Add(Gauge(known==0?0:(double)made/known,green));
                    body.Children.Add(LootLine(known==0?Num(g.Count())+" unreported":made+" / "+known+" crafted   ·   "+first+" new   ·   "+(g.Count()-known)+" unreported",12,HintInk));
                    StarRow(body,CraftStar(Crafts.Skills,g.Key,g.Key),()=>Browse(new CraftFilter{Skill=g.Key}),g.Key);
                },starred?"Star a skill in the full list first.":"No skill matches that name.");
                Foot("First crafts have a reported count of zero. Unreported recipes have no count on this sheet.");
            },"Find a crafting skill");
        }
    }
}
