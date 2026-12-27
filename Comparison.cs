using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        CraftProfile marketOwner;
        Market lootMarket;
        Market LootMarket {get{
            if(active==null)return null;
            if(marketOwner==null || marketOwner.Player!=active.Key){marketOwner=Crafts;lootMarket=null;}
            if(!marketOwner.LootPrices)return null;
            return lootMarket??(lootMarket=new Market(marketOwner,true));
        }}
        string LootPriceNote {get{return LootMarket==null?"Base prices.":"My prices with base fallback.";}}
        void ResetLootPrices(){
            marketOwner=null;lootMarket=null;valueDay=DateTime.MinValue;
            farmRevision=fieldSecond=-1;pickups.Clear();
            foreach(var panel in panels.Values)panel.Key=null;
        }
        void ToggleLootPrices(){
            Crafts.LootPrices=!Crafts.LootPrices;
            ResetLootPrices();Remember();
            if(page==9)DrawLoot(false);else DrawTool(false);
        }
        static string StreakText(LootStats s){
            return (s.Overdue?"▲ Above average   ·   ":"")+"Dry "+Num(s.Dry)+"   ·   Longest "+Num(s.Longest)+
                (s.AverageGap>0?"   ·   Avg gap "+s.AverageGap.ToString("0.#",US)+" kills":"   ·   Need two drops for a gap");
        }
        void ComparePlaces(){
            string left=null,right=null;
            int choosingSide=0;
            Navigate("Compare places",()=>{
                if(!HasPlayer())return;
                var rows=VerifiedRows.Where(x=>!String.IsNullOrEmpty(x.Area)).ToLookup(x=>x.Area);
                var names=rows.OrderByDescending(g=>g.Max(x=>x.At)).Select(g=>g.Key).ToList();
                if(names.Count<2){LootMessage("Log kills in two different areas to compare them here.");return;}
                if(!names.Contains(left))left=names.Contains(active.Hunt.Area)?active.Hunt.Area:names[0];
                if(!names.Contains(right) || right==left)right=names.First(x=>x!=left);
                if(choosingSide!=0){
                    Action cancel=()=>{choosingSide=0;tool.Dismiss=null;DrawTool();};
                    tool.Dismiss=cancel;LootAction("Cancel",false,cancel);Section("Choose an area");
                    foreach(string name in names.Where(n=>n!=(choosingSide==1?right:left)).OrderBy(x=>x))
                        LootRow(name,"",Num(rows[name].Count(x=>!x.Pickup))+" recorded fights",()=>{
                            if(choosingSide==1)left=name;else right=name;cancel();
                        });
                    return;
                }
                LootAction(Crafts.LootPrices?"My prices":"Base prices",Crafts.LootPrices,ToggleLootPrices);
                LootAction("Refresh",false,()=>DrawTool(false));
                var header=new UniformGrid{Columns=2};
                foreach(int index in new[]{1,2}){
                    string title=index==1?left:right;
                    var b=Chip("",true,()=>{choosingSide=index;DrawTool();});
                    b.Content=LootLine(title+"   ▾",14,index==1?green:gold,true);
                    header.Children.Add(b);
                }
                LootSummary.Children.Add(header);
                var a=new LootStats(rows[left],0,LootMarket);var bStats=new LootStats(rows[right],0,LootMarket);
                PlaceMetric("Matched XP / h",a.XPPerHour,bStats.XPPerHour,a.Seconds,bStats.Seconds);
                PlaceMetric("Councils / h",a.PerHour,bStats.PerHour,a.Seconds,bStats.Seconds);
                PlaceMetric("Kills / h",a.Kills*3600d/Math.Max(1,a.Seconds),bStats.Kills*3600d/Math.Max(1,bStats.Seconds),a.Seconds,bStats.Seconds);
                PlaceMetric("Items / h",a.Units*3600d/Math.Max(1,a.Seconds),bStats.Units*3600d/Math.Max(1,bStats.Seconds),a.Seconds,bStats.Seconds);
                PlaceMetric("Kills recorded",a.Kills,bStats.Kills,1,1);
                PlaceMetric("Items collected",a.Units,bStats.Units,1,1);
                var top=new UniformGrid{Columns=2};
                foreach(string area in new[]{left,right}){
                    var list=new StackPanel{Margin=new Thickness(3,3,3,0)};
                    list.Children.Add(LootLine(LootStats.Evidence(area==left?a.Kills:bStats.Kills),12,HintInk));
                    foreach(var g in rows[area].Where(x=>x.Pickup).GroupBy(x=>x.Type).OrderByDescending(g=>g.Sum(x=>(long)x.Quantity)).Take(4)){
                        int type=g.Key;
                        var item=Chip("",false,()=>ItemDetails(type));
                        item.Content=LootLine(Num(g.Sum(x=>(long)x.Quantity))+" × "+g.Last().Name,12,Surface("TextInk"));
                        list.Children.Add(item);
                    }
                    top.Children.Add(list);
                }
                LootRows.Children.Add(top);
                Foot(LootPriceNote+" All recorded mob loot. Rates skip gaps over five minutes. A dash means no measured time.");
            });
        }
        void PlaceMetric(string label,double a,double b,long first,long second){
            var content=new StackPanel();
            var heading=CardLabel(label,12,HintInk,true);heading.TextAlignment=TextAlignment.Center;
            content.Children.Add(heading);
            var grid=new UniformGrid{Columns=2};double max=Math.Max(1,Math.Max(a,b));
            foreach(bool left in new[]{true,false}){
                double n=left?a:b;long duration=left?first:second;
                var cell=new StackPanel{Margin=new Thickness(4,1,4,10)};
                var color=left?green:gold;
                var text=CardLabel(PaceLabel(n,duration),16,color,true);text.TextAlignment=TextAlignment.Center;
                cell.Children.Add(text);cell.Children.Add(Gauge(duration>0?n/max:0,color));grid.Children.Add(cell);
            }
            content.Children.Add(grid);LootRows.Children.Add(content);
        }
    }
}
