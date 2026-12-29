using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        Contact GiftContact(GuideNpc npc){
            Contact person;
            return MyJourney!=null && MyJourney.People.TryGetValue(npc.Key,out person)?person:null;
        }
        List<GiftOption> GiftOptions(GuideNpc npc,GuideGift group=null,int item=0){
            return GiftPlanner.Build(npc,active==null?null:Plans,storage,active==null?null:new Market(Crafts),group,item);
        }
        static string GiftNumber(decimal amount){
            if(amount!=0 && Math.Abs(amount)<.0001m)return amount>0?"<0.0001":"−<0.0001";
            return amount.ToString("#,0.####",US);
        }
        static string GiftAmount(decimal amount,bool estimated){
            return (estimated?"≈":"")+(amount>0?"+":"")+GiftNumber(amount);
        }
        static string EachFavor(GiftOption gift){
            if(gift.Each.HasValue)return GiftAmount(gift.Each.Value,gift.Record==null)+" favor";
            return gift.Conflict?"Mixed preferences":gift.NegativeValue || !gift.Group.Wanted?"Avoid":"Unknown favor";
        }
        static string GiftStats(GiftOption gift,Contact npc){
            decimal? count=gift.Needed(npc);
            return Joined(gift.Record==null?gift.Each.HasValue?"Estimate":"":"Confirmed",
                gift.Owned>0?"×"+Num(gift.Owned)+(gift.StockTotal.HasValue?" → "+GiftAmount(gift.StockTotal.Value,gift.Record==null)+" total":""):"",
                gift.Efficiency.HasValue?GiftNumber(gift.Efficiency.Value)+" favor/c":"",
                count.HasValue?GiftNumber(count.Value)+" to "+npc.Next:"");
        }
        static string StockFavor(IEnumerable<GiftOption> gifts){
            decimal sum=0;
            bool estimate=false;int unknown=0,kinds=0;
            foreach(var g in gifts.Where(x=>x.Owned>0)){
                if(!g.Each.HasValue){if(g.Group.Wanted)unknown++;continue;}
                if(g.Each<=0)continue;
                kinds++;sum+=g.StockTotal.Value;
                if(g.Record==null)estimate=true;
            }
            return Joined(kinds==0?"No valued gifts on hand":"On hand   "+GiftAmount(sum,estimate)+" favor",
                unknown==0?"":Num(unknown)+" unknown excluded");
        }
        void GiftRow(GuideNpc npc,GiftOption gift,Contact contact,bool showGroup){
            string description=Joined(showGroup?gift.Group.Like+" · "+gift.Group.Name:"",GiftStats(gift,contact));
            var button=LootRow(gift.Item.Name,EachFavor(gift),description,()=>GiftDetail(npc,gift.Item.Id),gift.Item.Id);
            ItemMenu(button,gift.Item.Id);
        }
        void GiftItems(GuideNpc npc,GuideGift category=null,bool ownedOnly=false){
            string order=ownedOnly?"Most favor":"On hand first";
            Navigate("Gift ideas",()=>{
                var contact=GiftContact(npc);
                var gifts=GiftOptions(npc,category);
                var sorts=new[]{"On hand first","Most favor","Favor per council","Stack favor"};
                if(storage==null){
                    sorts=new[]{"Most favor","Favor per council"};
                    if(!sorts.Contains(order))order=sorts[0];
                }
                Pick(order,order,sorts,s=>order=s);
                if(storage!=null || ownedOnly)LootAction("On hand",ownedOnly,()=>{ownedOnly=!ownedOnly;tool.Index=0;DrawTool();});
                var list=gifts.Where(g=>(!ownedOnly || g.Owned>0) &&
                    (MatchesTool(g.Item.Name) || MatchesTool(g.Group.Name))).ToList();
                string rank=contact!=null && contact.RemainingFavor.HasValue?
                    GiftNumber(contact.RemainingFavor.Value)+" favor to "+contact.Next:
                    contact!=null && contact.Fraction==1?"Highest rank":"Next rank unknown";
                LootHeading(npc.Name,Joined(category==null?"":category.Name,rank));
                if(storage!=null)LootMessage((tool.Query==""?"":"Matches   ·   ")+StockFavor(list),gold);
                else LootMessage("Export storage in game to see totals on hand.");
                ToolList(GiftPlanner.Sort(list,order),g=>GiftRow(npc,g,contact,category==null),
                    ownedOnly?"No matching gifts on hand. Turn off On hand to see the catalog.":"No matching gifts.");
                Foot("≈ Estimate per item. Select a gift to confirm it. "+
                    (active!=null && Crafts.Personal?"Uses saved prices where available.":"Uses base prices.")+"  ·  "+Snapshot(true));
            },"Search gifts");
        }

        void GiftDetail(GuideNpc npc,int item){
            string quantity="1",amount="";
            Navigate("Gift favor",()=>{
                var gift=GiftOptions(npc,null,item).FirstOrDefault();
                if(gift==null){LootMessage("Gift unavailable.");return;}
                var contact=GiftContact(npc);
                LootHeading(gift.Item.Name,Joined(npc.Name,gift.Group.Like+" · "+gift.Group.Name),item);
                LootAction("Item details",false,()=>ItemDetails(item));
                if(active!=null)LootAction("Record price",false,()=>PricePage(item));
                var card=new StackPanel();
                card.Children.Add(LootLine(EachFavor(gift)+(gift.Each.HasValue?" each":""),16,
                    gift.Record==null?gold:green,true));
                if(gift.Record!=null)card.Children.Add(LootLine("Confirmed   ·   "+Num(gift.Record.Quantity)+
                    " given for "+GiftNumber(gift.Record.Total)+" favor",12,HintInk));
                else if(gift.Each.HasValue)
                    card.Children.Add(LootLine("Estimate using "+GiftNumber(gift.Basis)+
                        (gift.Override?" gift value":" base value")+" × "+GiftNumber(gift.Each.Value*100/gift.Basis)+"%",12,HintInk));
                if(gift.Efficiency.HasValue)card.Children.Add(LootLine(GiftNumber(gift.Efficiency.Value)+
                    " favor per council   ·   "+GiftNumber(gift.Cost)+"c each",12.5,Surface("SoftInk")));
                if(storage!=null)card.Children.Add(LootLine(Num(gift.Owned)+" on hand"+
                    (gift.StockTotal.HasValue?"   ·   "+GiftAmount(gift.StockTotal.Value,gift.Record==null)+" favor total":""),
                    12.5,Surface("SoftInk")));
                var needed=gift.Needed(contact);
                if(needed.HasValue){
                    card.Children.Add(LootLine(GiftNumber(needed.Value)+" needed for "+contact.Next+
                        (storage==null?"":needed<=gift.Owned?"   ·   Enough on hand":"   ·   "+GiftNumber(needed.Value-gift.Owned)+" short"),
                        13,needed<=gift.Owned?green:gold,true));
                }else if(contact!=null && contact.Fraction==1)card.Children.Add(LootLine("Highest rank reached",12,HintInk));
                else if(contact==null || !contact.RemainingFavor.HasValue)
                    card.Children.Add(LootLine("Next rank needs a current favor report.",12,HintInk));
                LootRows.Children.Add(Tile(card));
                if(gift.Conflict)Detail("This item matches both positive and negative preferences. Check it in game.",gold);
                if(gift.NegativeValue)Detail("This item has a negative gift value. It may cost you favor.",gold);
                if(active==null){Detail("Log in to save confirmed gifts for a character.");return;}
                Section(gift.Record==null?"Confirm a gift":"Replace confirmed value");
                Detail("Enter the favor change for the whole stack. Only use a logged change if you know this gift caused it.");
                var units=GiftInput("Items given",quantity,6);
                var total=GiftInput("Total favor",amount,14);
                units.TextChanged+=delegate{quantity=units.Text;};
                total.TextChanged+=delegate{amount=total.Text;};
                var buttons=new WrapPanel();
                Button recent=null;
                // Build the menu when opened so a gift just handed over is available.
                recent=Chip("Recent gains  ▾",false,()=>ShowGains(recent,npc,total));
                buttons.Children.Add(recent);
                buttons.Children.Add(Chip("Confirm",true,()=>{
                    var record=GiftRecord.Parse(npc.Key,item,quantity,amount);
                    if(record==null){Foot("Enter 1–999999 items and a signed favor total up to 999999 with at most 6 decimal places.");return;}
                    SetGiftRecord(npc.Key,item,record);
                }));
                if(gift.Record!=null)buttons.Children.Add(Chip("Forget",false,()=>SetGiftRecord(npc.Key,item,null)));
                LootRows.Children.Add(buttons);
                if(gift.Owned>0){Section("Where you have it");Detail(LocationHint(item));}
                Foot("Bonuses, gear rolls and gift limits can change the result.  ·  "+Snapshot(true));
            });
        }
        TextBox GiftInput(string label,string value,int length){
            var field=new TextBox{Text=value,MaxLength=length,Width=116,Padding=new Thickness(7,4,7,4)};
            AutomationProperties.SetName(field,label);
            var line=Pair(LootLine(label,13,Surface("TextInk")),field);
            line.Margin=new Thickness(0,1,0,4);
            LootRows.Children.Add(line);return field;
        }
        void ShowGains(Button anchor,GuideNpc npc,TextBox total){
            List<FavorChange> rows;
            if(active==null || !active.RecentFavor.TryGetValue(npc.Key,out rows) || rows.Count==0){
                Foot("No favor changes logged for "+npc.Name+". Enter the total from the game.");return;
            }
            var menu=new ContextMenu{PlacementTarget=anchor,Placement=PlacementMode.Bottom,MaxHeight=310,
                Background=Surface("CardBrush"),Foreground=Surface("TextInk"),BorderBrush=Surface("Separator")};
            foreach(var row in rows){
                string value=row.Amount.ToString("0.######",US);
                var entry=new MenuItem{Header=new DateTime(row.At*TimeSpan.TicksPerSecond).ToString("MMM d, HH:mm:ss",US)+
                    "   ·   "+value+" favor",Foreground=Surface("TextInk"),Background=Surface("CardBrush")};
                entry.Click+=delegate{total.Text=value;total.Focus();total.SelectAll();};
                menu.Items.Add(entry);
            }
            menu.IsOpen=true;
        }
        void SetGiftRecord(string npc,int item,GiftRecord record){
            var list=Plans.GiftRecords;
            var old=list.Where(r=>r.Npc==npc && r.Item==item).ToArray();
            list.RemoveAll(r=>r.Npc==npc && r.Item==item);
            if(record!=null)list.Add(record);
            Remember();
            if(saveError && !testing){
                if(record!=null)list.Remove(record);
                list.AddRange(old);Foot("Couldn't save gift data. Check the settings folder and try again.");return;
            }
            ToolBack();
        }
    }
}
