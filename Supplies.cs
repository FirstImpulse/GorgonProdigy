using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        GearReport reservedFrom,freeStock;
        Journey reservedOrders;
        string StockAge {get{
            if(storage==null)return "No storage report";
            var age=DateTime.Now-storage.At;
            return (age.TotalMinutes<0?"Check report time":age.TotalHours>=1?"Old storage report":
                age.TotalMinutes<1?"Storage just updated":"Storage "+(int)age.TotalMinutes+" min ago")+
                "  ·  "+storage.At.ToString("MMM d, HH:mm",US);
        }}
        string LocationHint(int id){
            Dictionary<string,long> places;
            return storage!=null && storage.Places.TryGetValue(id,out places)?
                String.Join("   ·   ",places.Select(p=>p.Key+" ×"+Num(p.Value))):"View locations and sources";
        }
        GearReport CraftStock {get{
            if(storage==null || MyJourney==null || MyJourney.Orders.Count==0 || Crafts.UseReserved)return storage;
            if(reservedFrom!=storage || reservedOrders!=MyJourney){
                reservedFrom=storage;reservedOrders=MyJourney;
                freeStock=Delivery.Available(storage,Deliveries());
            }
            return freeStock;
        }}
        string CraftStockNote {get{
            if(storage==null || MyJourney==null || MyJourney.Orders.Count==0)return StorageLabel;
            return StorageLabel+(Crafts.UseReserved?"  ·  Includes order goods":"  ·  Order goods reserved");
        }}
        void ReservationControls(){
            if(MyJourney==null || MyJourney.Orders.Count==0 || storage==null)return;
            var reserved=Deliveries().SelectMany(x=>x.Reserved).GroupBy(p=>p.Key).ToDictionary(g=>g.Key,g=>g.Sum(p=>p.Value));
            if(reserved.Count==0)return;
            bool enabled=!Crafts.UseReserved;
            LootAction(enabled?"Orders reserved":"Using order goods",enabled,()=>{
                Crafts.UseReserved=enabled;CraftChanged();DrawTool(false);
            });
            if(!enabled)Detail("Orders and recipes can use the same stock. Switch on reservations to prevent double counting.",gold);
            if(!Fold("Reserved for active orders",reserved.Count,false))return;
            foreach(var pair in reserved.OrderBy(p=>ItemName(p.Key)))
                LootRow(ItemName(pair.Key),Num(pair.Value)+" held",LocationHint(pair.Key),()=>ItemDetails(pair.Key),pair.Key);
        }
        List<Supply> ShoppingShortages(){
            var projects=ProjectLists();
            var parts=MaterialPlan.Build(projects,CraftStock,Crafts).Parts.Where(x=>x.Missing>0).ToList();
            // A saved recipe can cover a delivery. Count its ingredients once
            // and allocate only guaranteed output across matching orders.
            if(MyJourney!=null)foreach(var group in Deliveries().Where(x=>Plans.Shopping.Contains(x.Quest.Key) && x.Missing>0 && x.Item>0).GroupBy(x=>x.Item)){
                long planned=projects.Sum(l=>(long)l.Quantity*FieldGuide.Data.Recipes[l.Recipe].Yield(group.Key));
                long shortfall=group.Sum(d=>(long)d.Missing)-planned;
                if(shortfall>0)parts.Add(new Supply{Id=group.Key,Need=shortfall,Missing=shortfall});
            }
            return parts.Where(x=>x.Id==0).Concat(parts.Where(x=>x.Id>0).GroupBy(x=>x.Id)
                .Select(g=>new Supply{Id=g.Key,Missing=g.Sum(x=>x.Missing)})).ToList();
        }
        Dictionary<int,Dictionary<string,string>> sourceCache;
        Character sourceOwner;
        int sourceRevision;
        Dictionary<int,Dictionary<string,string>> PickupPlaces(){
            int revision=active==null?0:active.Loot.Entries.Count;
            if(sourceOwner!=active || sourceCache==null || sourceRevision!=revision){
                sourceRevision=revision;sourceOwner=active;
                sourceCache=VerifiedRows.Where(x=>x.Pickup && !String.IsNullOrEmpty(x.Area)).GroupBy(x=>x.Type)
                    .ToDictionary(g=>g.Key,g=>g.GroupBy(x=>x.Area).ToDictionary(a=>a.Key,a=>String.Join(", ",a.Select(x=>x.Mob).Distinct().Take(3))));
            }
            return sourceCache;
        }
        Dictionary<string,string> SupplyPlaces(int id){
            var result=new Dictionary<string,string>();
            string[] places;Dictionary<string,string> mobs;
            if(World.Places.TryGetValue(id.ToString(),out places))foreach(string place in places)result[place]="NPC or quest";
            if(PickupPlaces().TryGetValue(id,out mobs))foreach(var p in mobs)
                result[p.Key]=(result.ContainsKey(p.Key)?"NPC or quest   ·   ":"")+"Drops from "+p.Value;
            if(result.Count==0)result["Other sources"]=id==0?"Pick a material on the saved list":"View catalog sources";
            return result;
        }
    }
}
