using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace GorgonProdigy {
    // Each observation is explicitly assigned by the player. Keep the raw total
    // and stack size so a repeating fraction does not add an extra gift at a rank boundary.
    public sealed class GiftRecord {
        public string Npc;
        public int Item,Quantity;
        public decimal Total;
        internal bool Valid {get{
            return !String.IsNullOrWhiteSpace(Npc) && Item>0 && Quantity>0 && Quantity<=999999 &&
                Total>=-999999 && Total<=999999 && Total==Math.Round(Total,6);
        }}
        internal static GiftRecord Parse(string npc,int item,string quantity,string amount){
            var r=new GiftRecord{Npc=npc,Item=item};
            return int.TryParse(quantity.Trim(),NumberStyles.None,CultureInfo.InvariantCulture,out r.Quantity) &&
                decimal.TryParse(amount.Trim(),NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,
                    CultureInfo.InvariantCulture,out r.Total) && r.Valid?r:null;
        }
    }
    internal sealed class GiftOption {
        internal LootItem Item;
        internal GuideGift Group;
        internal bool Conflict,Override,NegativeValue;
        internal GiftRecord Record;
        internal long Owned;
        internal decimal Basis,Cost;
        internal decimal? Estimate;
        internal decimal? Each {get{return Record!=null?Record.Total/Record.Quantity:Estimate;}}
        internal decimal? Efficiency {get{return Cost<=0?null:Each/Cost;}}
        internal decimal? StockTotal {get{
            return Record==null?Estimate*Owned:Record.Total*Owned/Record.Quantity;
        }}
        internal decimal? Needed(Contact contact){
            decimal? gap=contact==null?null:contact.RemainingFavor;
            if(!gap.HasValue || !(Each>0))return null;
            return Math.Ceiling(Record==null?gap.Value/Estimate.Value:gap.Value*Record.Quantity/Record.Total);
        }
    }
    internal static class GiftPlanner {
        // A planning heuristic, not a server formula. Velkort's reported potion
        // and trophy results give the two reference rates (wiki, Favor).
        static decimal Rate(GuideNpc npc,GuideGift group){
            if(npc.Key=="NPC_Velkort" && group.Name=="Unusual Animal Trophies")return .04m;
            return group.Weight*.033m;
        }
        internal static List<GiftOption> Build(GuideNpc npc,AdventurePrefs prefs,GearReport storage,
            Market prices,GuideGift category=null,int itemId=0){
            var map=new Dictionary<int,GiftOption>();
            var selected=category==null?null:new HashSet<int>(category.Items);
            foreach(var group in npc.Gifts){
                foreach(int id in group.Items){
                    if((itemId!=0 && itemId!=id) || (selected!=null && !selected.Contains(id)))continue;
                    GiftOption row;
                    if(!map.TryGetValue(id,out row)){
                        var item=LootItem.Find(id);if(item==null)continue;
                        double cost=prices==null?item.Value:prices.Unit(id)??0;
                        row=new GiftOption{Item=item,Group=group,Owned=storage==null?0:storage.Count(id),
                            Cost=cost>0 && cost<=999999999?(decimal)cost:0};
                        map.Add(id,row);
                    }
                    // Multiple positive matches are alternatives, never additive.
                    if(group.Wanted!=row.Group.Wanted)row.Conflict=true;
                    decimal special;
                    if(group.Wanted && group.Values!=null && group.Values.TryGetValue(id.ToString(CultureInfo.InvariantCulture),out special)
                        && special<0)row.NegativeValue=true;
                    if(group.Weight>row.Group.Weight)row.Group=group;
                }
            }
            if(prefs!=null)foreach(var r in prefs.GiftRecords){
                GiftOption match;
                if(r.Npc==npc.Key && r.Valid && map.TryGetValue(r.Item,out match))match.Record=r;
            }
            var result=new List<GiftOption>();
            foreach(var row in map.Values){
                var group=row.Group;
                if(category==null && itemId==0 && (!group.Wanted || row.Conflict || row.NegativeValue) && row.Record==null)continue;
                decimal value;
                if(group.Values!=null && group.Values.TryGetValue(row.Item.Id.ToString(CultureInfo.InvariantCulture),out value)){
                    row.Basis=value;row.Override=true;
                }else row.Basis=(decimal)row.Item.Value;
                if(!row.Conflict && !row.NegativeValue && group.Wanted && row.Basis>0 && group.Weight>0)
                    row.Estimate=row.Basis*Rate(npc,group);
                result.Add(row);
            }
            return result;
        }
        internal static IEnumerable<GiftOption> Sort(IEnumerable<GiftOption> items,string order){
            IOrderedEnumerable<GiftOption> rows;
            if(order=="Most favor")rows=items.OrderByDescending(r=>r.Each);
            else if(order=="Favor per council")rows=items.OrderByDescending(r=>r.Efficiency).ThenByDescending(r=>r.Each);
            else if(order=="Stack favor")rows=items.OrderByDescending(r=>r.StockTotal);
            else rows=items.OrderByDescending(r=>r.Owned>0).ThenByDescending(r=>r.Group.Like=="Love").ThenByDescending(r=>r.Owned);
            return rows.ThenBy(r=>r.Item.Name,StringComparer.OrdinalIgnoreCase).ThenBy(r=>r.Item.Id);
        }
    }

    internal sealed class FavorChange {
        internal string Npc;
        internal long At;
        internal decimal Amount;
        internal bool Detailed,Paired;
    }
    public sealed partial class Character {
        internal readonly Dictionary<string,List<FavorChange>> RecentFavor=new Dictionary<string,List<FavorChange>>();
        internal void AddFavorChange(FavorChange row){
            List<FavorChange> rows;
            if(!RecentFavor.TryGetValue(row.Npc,out rows))RecentFavor[row.Npc]=rows=new List<FavorChange>();
            // Status and JSON may represent the same gain. Keep the precise
            // decimal and pair at most one status per JSON, even in a burst.
            var other=rows.LastOrDefault(r=>!r.Paired && r.At==row.At && r.Detailed!=row.Detailed &&
                Math.Abs(r.Amount-row.Amount)<=.050001m);
            if(other!=null){
                if(row.Detailed)other.Amount=row.Amount;
                other.Paired=true;other.Detailed=true;return;
            }
            rows.Insert(0,row);if(rows.Count>8)rows.RemoveAt(rows.Count-1);
        }
    }
    public sealed partial class Ledger {
        sealed class JsonFavor {
            public string Npc{get;set;}
            public decimal Delta{get;set;}
        }
        static readonly Regex FavorStatus=new Regex(@"^\[Status\] You gained ([0-9,]+(?:\.[0-9]+)?) favor with (.+)$");
        void ReadFavor(string body,string stamp,bool detailed){
            long at=Skill.TimeCode(stamp);
            if(at==0 || body.Length>1024)return;
            string npc;decimal amount;
            if(detailed){
                JsonFavor fact;
                try{fact=receipts.Deserialize<JsonFavor>(body.Substring("[JSON:DeltaFavor] ".Length));}
                catch(Exception){return;}
                if(fact==null || String.IsNullOrEmpty(fact.Npc) || !Discovery.Data.ByNpc.ContainsKey(fact.Npc))return;
                npc=fact.Npc;amount=fact.Delta;
            }else{
                var match=FavorStatus.Match(body);
                if(!match.Success || !decimal.TryParse(match.Groups[1].Value,NumberStyles.Number,
                    CultureInfo.InvariantCulture,out amount))return;
                string name=match.Groups[2].Value.TrimEnd('.');
                var people=Discovery.Data.People.Where(n=>n.Name.TrimEnd('.')==name).Take(2).ToArray();
                if(people.Length!=1)return;
                npc=people[0].Key;
            }
            if(amount==0 || amount>999999 || amount< -999999)return;
            Player.AddFavorChange(new FavorChange{At=at,Npc=npc,Amount=amount,Detailed=detailed});
        }
    }
}
