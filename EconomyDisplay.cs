using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        void PriceSwitch(){
            LootAction(Crafts.Personal?"My prices":"Base prices",Crafts.Personal,()=>{
                Crafts.Personal=!Crafts.Personal;Remember();tool.Index=0;DrawTool(false);
            });
        }
        void PriceBook(){
            bool all=Crafts.Prices.Count==0;
            Navigate("Price book",()=>{
                PriceSwitch();
                LootAction(all?"Saved prices":"Find item",false,()=>{all=!all;tool.Index=0;DrawTool();});
                LootAction("Profit",false,Profits);
                LootAction(Crafts.LootPrices?"Loot: my prices":"Loot: base",Crafts.LootPrices,ToggleLootPrices);
                var quotes=Crafts.Prices.GroupBy(x=>x.Item).ToDictionary(g=>g.Key,g=>g.Last().Amount);
                LootMessage(Num(quotes.Count)+" saved prices   ·   "+(Crafts.Personal?"Missing prices use base values.":"Using catalog values."));
                ToolList(LootItem.All.Where(i=>(all || quotes.ContainsKey(i.Id)) && MatchesTool(i.Name))
                    .OrderByDescending(i=>String.Equals(i.Name,tool.Query,StringComparison.OrdinalIgnoreCase)).ThenBy(i=>i.Name),i=>{
                    double n;
                    LootRow(i.Name,quotes.TryGetValue(i.Id,out n)?CoinText(n)+"c":"", "Base "+CoinText(i.Value)+"c",()=>PricePage(i.Id),i.Id);
                },"Select Find item to record a price.");
                Foot("Choose an item to save its unit price. Toggle the price button to change values in crafting, inventory and profit estimates.");
            },"Item name");
        }
        void PricePage(int id){
            string input="";
            Navigate("Unit price",()=>{
                var item=LootItem.Find(id);
                var past=Crafts.Prices.Where(p=>p.Item==id).Reverse().ToList();
                LootHeading(ItemName(id),item==null?"":"Base value   ·   "+CoinText(item.Value)+"c");
                LootAction("Item details",false,()=>ItemDetails(id));
                PriceSwitch();
                var field=new TextBox{Text=input,MaxLength=12,Padding=new Thickness(7,5,7,5)};
                field.TextChanged+=delegate{input=field.Text;};
                Action save=()=>{
                    decimal n;
                    if(!decimal.TryParse(input,NumberStyles.AllowDecimalPoint,US,out n) || n<0 || n>999999999 || n!=Math.Round(n,2)){
                        Foot("Enter a price from 0 to 999999999 with up to two decimal places.");return;
                    }
                    Crafts.Quote(id,(double)n,DateTime.Now);ResetLootPrices();input="";Remember();DrawTool();
                };
                field.KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Enter){e.Handled=true;save();}};
                Detail("Councils per item");
                LootRows.Children.Add(Pair(field,Chip("Save price",true,save)));
                if(past.Count>0){
                    Section("Latest   ·   "+CoinText(past[0].Amount)+"c");
                    if(past.Count>1){
                        double delta=past[0].Amount-past[1].Amount;
                        Detail((delta>0?"+":"")+CoinText(delta)+"c since previous price",delta>=0?green:gold);
                    }
                    double high=past.Max(p=>p.Amount);
                    if(Fold("Price history",past.Count))foreach(var entry in past){
                        LootRows.Children.Add(Pair(CardLabel(entry.At.ToString("MMM d, yyyy  HH:mm",US),12,HintInk),
                            CardLabel(CoinText(entry.Amount)+"c",13,gold,true)));
                        LootRows.Children.Add(Gauge(high==0?0:entry.Amount/high,green));
                    }
                }
                Foot("Saving turns on personal prices for this character. The latest 50 entries per item stay on this PC.");
            });
        }
        static string Cash(double? n){return n.HasValue?CoinText(n.Value)+"c":"Unknown";}
        static string MarginLabel(double? cost,double? sale){
            if(!cost.HasValue || !sale.HasValue)return "Unknown";
            double profit=(sale-cost).Value;
            return (profit>0?"+":"")+CoinText(profit)+"c"+(sale>0?"   ·   "+(profit/sale.Value).ToString("P1",US):"");
        }
        void Profits(){
            bool positive=true,byMargin=false;
            Navigate("Crafting profit",()=>{
                PriceSwitch();
                LootAction("Profitable",positive,()=>{positive=!positive;tool.Index=0;DrawTool();});
                LootAction(byMargin?"By margin":"By profit",true,()=>{byMargin=!byMargin;tool.Index=0;DrawTool();});
                var prices=new Market(Crafts);
                var rows=FieldGuide.Data.Recipes.Values.Where(r=>r.Cost=="" && (MatchesTool(r.Name) || MatchesTool(r.Skill)))
                    .Select(r=>new{Recipe=r,Cost=prices.Cost(r,CraftBook.Choices(r,SavedList(r))),Sale=prices.Sale(r)})
                    .Where(x=>x.Cost.HasValue && x.Sale.HasValue && (!positive || x.Sale>x.Cost))
                    .OrderByDescending(x=>byMargin?(x.Sale>0?(x.Sale-x.Cost)/x.Sale:double.MinValue):x.Sale-x.Cost).ThenBy(x=>x.Recipe.Name);
                ToolList(rows,x=>{
                    var row=LootRow(x.Recipe.Name,"",RecipeSkill(x.Recipe)+"   ·   "+MarginLabel(x.Cost,x.Sale)+"\nMaterials "+Cash(x.Cost)+"   ·   Output "+Cash(x.Sale),
                        ()=>BreakEven(x.Recipe));
                    RecipeMenu(row,x.Recipe);
                });
                Foot("Estimated per craft before sales fees. Includes all fixed outputs. Recipes with random drops, extra fees or unknown values are excluded.");
            },"Recipe or crafting skill");
        }
        void BreakEven(Recipe r){
            Navigate("Cost comparison",()=>{
                PriceSwitch();LootAction("Materials",false,()=>Materials(r,0));
                var m=new Market(Crafts);
                var choices=CraftBook.Choices(r,SavedList(r));
                double? cost=m.Cost(r,choices),sale=m.Sale(r);
                LootHeading(r.Name,"Materials "+Cash(cost)+"   ·   Output "+Cash(sale));
                if(r.Cost!="")Detail("Additional fee   ·   "+r.Cost,gold);
                else Detail("Profit and margin   ·   "+MarginLabel(cost,sale),sale>cost?green:gold);
                if(Fold("Inputs",r.Ingredients.Count))foreach(var s in Supply.List(r,1,choices,null)){
                    int id=s.Id!=0?s.Id:s.Options.OrderBy(i=>m.Unit(i)??double.MaxValue).FirstOrDefault();
                    if(id==0){Detail(PartName(s)+"   ·   Unknown value");continue;}
                    LootRow(ItemName(id),Cash(m.Unit(id)),(s.Id==0?"Cheapest match   ·   ":"")+"×"+s.Part.Quantity+(s.Part.Tool?"   ·   Tool":""),()=>PricePage(id),id);
                }
                if(Fold("Outputs",r.Products.Count))foreach(var p in r.Products)
                    LootRow(ItemName(p.Id),Cash(m.Unit(p.Id)),"×"+p.Quantity+(p.Chance<1 || r.RandomCount>0?"   ·   Possible":""),()=>PricePage(p.Id),p.Id);
                Foot("Select an item to price it. Unit prices fall back to catalog values. Cost accounts for expected consumption and tool wear.");
            });
        }
        void Inventory(){
            string place="";int sort=0,filter=0,mode=0;
            var sorts=new[]{"Name","Quantity","Total value","Group by location"};
            var filters=new[]{"All items","Duplicate stacks","Project materials"};
            Navigate("Inventory",()=>{
                LootAction("Account",false,AccountPage);
                LootAction("Filter  ▾",mode==1 || filter>0 || place!="",()=>{mode=mode==1?0:1;DrawTool();});
                LootAction("Sort  ▾",mode==2,()=>{mode=mode==2?0:2;DrawTool();});
                LootAction("Refresh",false,ReadInventory);PriceSwitch();
                tool.Dismiss=null;
                if(storage==null){LootMessage(StorageLabel);return;}
                if(mode!=0){
                    tool.Dismiss=()=>{mode=0;DrawTool();};
                    string[] labels=mode==1?filters:sorts;
                    for(int n=0;n<labels.Length;n++){
                        int pick=n;
                        LootRows.Children.Add(Chip(labels[n],n==(mode==1?filter:sort),()=>{
                            if(mode==1)filter=pick;else sort=pick;mode=0;tool.Index=0;DrawTool();
                        }));
                    }
                    if(mode==1){
                        Section("Location");
                        foreach(var loc in new[]{""}.Concat(storage.Places.Values.SelectMany(x=>x.Keys).Distinct().OrderBy(x=>x)))
                            LootRows.Children.Add(Chip(loc==""?"All locations":Discovery.Vault(loc),place==loc,()=>{place=loc;mode=0;tool.Index=0;DrawTool();}));
                    }
                    return;
                }
                var plan=MaterialPlan.Build(ProjectLists(),CraftStock,Crafts);
                var rows=StockRow.From(storage,new Market(Crafts),place,plan.Parts)
                    .Where(x=>(filter==0 || (filter==1?x.Stacks>1:x.Required!=0)) && (MatchesTool(x.Name) || MatchesTool(x.Places)))
                    .OrderByDescending(x=>sort==1?x.Quantity:sort==2?x.Total??-1:0).ThenBy(x=>x.Name).ToList();
                LootHeading(Num(rows.Count)+" items   ·   "+CoinText(rows.Sum(x=>x.Total??0))+"c",
                    (place==""?"All locations":Discovery.Vault(place))+"   ·   "+filters[filter]+"   ·   "+sorts[sort]);
                Action<StockRow> render=x=>{
                    string need=x.Required==0?"":x.Required<0?"   ·   Possible material":"   ·   Project needs "+Num(x.Required);
                    string stacks=x.Stacks>1?"   ·   "+Num(x.Stacks)+" stacks total":"";
                    var row=LootRow(x.Name,"×"+Num(x.Quantity),Cash(x.Total)+stacks+need+"\n"+x.Places,()=>ItemDetails(x.Id),x.Id);
                    ItemMenu(row,x.Id);
                };
                if(sort==3 && rows.Count>0){
                    var ids=new HashSet<int>(rows.Select(r=>r.Id));
                    var locations=storage.Places.Where(p=>ids.Contains(p.Key)).SelectMany(p=>p.Value.Keys)
                        .Distinct().Where(loc=>place=="" || loc==place).OrderBy(loc=>loc);
                    var market=new Market(Crafts);
                    foreach(string loc in locations){
                        var group=StockRow.From(storage,market,loc,plan.Parts).Where(x=>ids.Contains(x.Id)).OrderBy(x=>x.Name).ToList();
                        if(group.Count==0)continue;
                        if(Fold(Discovery.Vault(loc)+"   ·   "+CoinText(group.Sum(x=>x.Total??0))+"c",group.Count,place!=""))
                            foreach(var item in group)render(item);
                    }
                }else ToolList(rows,render,"No matching items. Try All locations or save a crafting list.");
                Foot(StorageLabel+"   ·   Value covers displayed matches with prices. Duplicates count stacks across all locations.");
            },"Item or storage name");
        }
    }
}
