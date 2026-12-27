using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace GorgonProdigy {
    public sealed class Errand {
        public string Kind,Key,Label;
        public bool Done,Reopened;
    }
    public sealed class AdventurePrefs {
        public string Player;
        public ActivityPrefs Activity=new ActivityPrefs();
        public List<Errand> Tasks=new List<Errand>();
        public List<string> Favorites=new List<string>(),Shopping=new List<string>();
        public bool VendorAlerts,HangoutAlerts,LoginReminder,HideDone;
        public int Rows=6;
        public string LastHangout="";
        public long LastLogin;
        internal void Normalize(){
            if(Activity==null)Activity=new ActivityPrefs();Activity.Normalize();
            if(Tasks==null)Tasks=new List<Errand>();
            Tasks.RemoveAll(t=>t==null || String.IsNullOrEmpty(t.Kind) || String.IsNullOrEmpty(t.Key) || String.IsNullOrEmpty(t.Label));
            if(Shopping==null)Shopping=new List<string>();
            if(Favorites==null)Favorites=new List<string>();
            Rows=Settings.Clip(Rows,2,12);
        }
        internal bool Pinned(string kind,string key){return Tasks.Any(t=>t.Kind==kind && t.Key==key);}
        internal void Toggle(string kind,string key,string label){
            if(Tasks.RemoveAll(t=>t.Kind==kind && t.Key==key)==0)
                Tasks.Add(new Errand{Kind=kind,Key=key,Label=label});
        }
    }
    // Only explicit logout intervals count. A manual session reset is not a logout.
    internal sealed class OfflineClock {
        readonly List<Tuple<long,long>> intervals=new List<Tuple<long,long>>();
        internal long Since;
        internal void Logout(long at){if(at>0 && Since==0)Since=at;}
        internal void Login(long at){
            if(Since>0 && at>Since)intervals.Add(Tuple.Create(Since,at));
            Since=0;
        }
        internal long Remaining(Sheet sheet,long now){
            long left=sheet.Journal.Seconds;
            if(left<0)return -1;
            long from=sheet.At.Ticks/TimeSpan.TicksPerSecond;
            foreach(var span in intervals)left-=Math.Max(0,Math.Min(span.Item2,now)-Math.Max(from,span.Item1));
            if(Since>0)left-=Math.Max(0,now-Math.Max(from,Since));
            return Math.Max(0,left);
        }
    }
    internal sealed class Contact {
        internal string Key,Level;
        internal double Favor;
        internal int Gifts=-1;
        internal long Spent=-1,Remaining=-1;
        internal DateTime Reset;
        internal GuideNpc Person {get{GuideNpc p;Discovery.Data.ByNpc.TryGetValue(Key,out p);return p;}}
        internal string Name {get{return Person==null?Sheet.ShowName(Key.Replace("NPC_","")):Person.Name;}}
        internal string Area {get{return Person==null?"":Person.Area;}}
        // Total favor boundaries. A missing rank or an unusual range has no inferred percentage.
        internal static readonly string[] Ranks={"Despised","Hated","Disliked","Tolerated","Neutral","Comfortable",
            "Friends","CloseFriends","BestFriends","LikeFamily","SoulMates"};
        static readonly int[] levels={-2400,-600,-300,-100,0,100,300,600,1200,2000,3000};
        internal string[] Change(double delta){
            if(Double.IsNaN(Favor))return new string[0];
            int before=Rank;
            Favor+=delta;
            if(before<0)return new string[0];
            Level=Ranks[Math.Max(0,Array.FindLastIndex(levels,x=>Favor>=x))];
            if(Rank<=before || Person==null)return new string[0];
            return Person.Unlocks.Where(x=>{
                int i=Array.IndexOf(Ranks,x.Split('·')[0].Replace(" ",""));
                return i>before && i<=Rank;
            }).ToArray();
        }
        internal int Rank {get{return Array.IndexOf(Ranks,Level);}}
        internal double Fraction {get{
            int i=Rank;
            if(i<0 || Double.IsNaN(Favor) || Favor<levels[i])return -1;
            if(i==levels.Length-1)return 1;
            return Favor>=levels[i+1]?-1:(Favor-levels[i])/(levels[i+1]-levels[i]);
        }}
        internal string Next {get{return Rank<0 || Rank>=Ranks.Length-1?"":Sheet.ShowName(Ranks[Rank+1]);}}
        internal int Gap {get{return Next==""?0:(int)Math.Ceiling(levels[Rank+1]-Favor);}}
        internal List<int> GiftIdeas(GearReport stock){
            if(stock==null || Person==null)return new List<int>();
            var avoid=new HashSet<int>(Person.Gifts.Where(g=>!g.Wanted).SelectMany(g=>g.Items));
            return Person.Gifts.Where(g=>g.Wanted).OrderByDescending(g=>g.Like=="Love")
                .SelectMany(g=>g.Items.Where(i=>stock.Count(i)>0 && !avoid.Contains(i)).OrderByDescending(i=>stock.Count(i))).Distinct().ToList();
        }
    }
    internal sealed class Journey {
        internal HashSet<string> Active=new HashSet<string>(),Completed=new HashSet<string>(),
            Orders=new HashSet<string>(),Delivered=new HashSet<string>(),Titles=new HashSet<string>();
        internal Dictionary<string,Contact> People=new Dictionary<string,Contact>();
        internal string Host="",Activity="",Area="";
        internal long Seconds=-1;
        internal bool HasQuests,HasOrders,HasPeople,HasTitles;
        internal bool HasHangout {get{return Seconds>=0 && (Host!="" || Activity!="");}}
        internal string Status(GuideQuest quest){
            if((quest.Order?Orders:Active).Contains(quest.Key))return "Active";
            if((quest.Order?Delivered:Completed).Contains(quest.Key))return "Completed";
            return "Unreported";
        }
        internal static GuideQuest Quest(string key){
            GuideQuest q;Discovery.Data.ByQuest.TryGetValue(key,out q);return q;
        }
        static string Text(Dictionary<string,object> row,string key){
            object o;return row.TryGetValue(key,out o)?Convert.ToString(o,CultureInfo.InvariantCulture)??"":"";
        }
        static long Integer(Dictionary<string,object> row,string key){
            long n;return long.TryParse(Text(row,key),out n) && n>=0?n:-1;
        }
        static bool ReadKeys(Dictionary<string,object> row,string key,HashSet<string> target){
            object entries;
            if(!row.TryGetValue(key,out entries) || !(entries is IList))return false;
            foreach(var item in (IList)entries)if(item is string || item is int || item is long){
                var id=item.ToString();if(id.Length>0)target.Add(id);
            }
            return true;
        }
        internal static Journey Read(Dictionary<string,object> root){
            var j=new Journey{Host=Text(root,"HangoutNpc"),Activity=Text(root,"HangoutDescription"),
                Seconds=Integer(root,"HangoutSecondsRemaining"),Area=Text(root,"MostRecentArea")};
            j.HasQuests=ReadKeys(root,"ActiveQuests",j.Active) | ReadKeys(root,"CompletedQuests",j.Completed);
            j.HasOrders=ReadKeys(root,"ActiveWorkOrders",j.Orders) | ReadKeys(root,"CompletedWorkOrders",j.Delivered);
            j.HasTitles=ReadKeys(root,"TitleIds",j.Titles);
            object contacts;
            if(root.TryGetValue("NPCs",out contacts) && contacts is Dictionary<string,object>){
                j.HasPeople=true;
                foreach(var pair in (Dictionary<string,object>)contacts){
                    var row=pair.Value as Dictionary<string,object>;if(row==null)continue;
                    var npc=new Contact{Key=pair.Key,Level=Text(row,"FavorLevel"),Spent=Integer(row,"CouncilsSpent"),Remaining=Integer(row,"CouncilsRemaining"),
                        Gifts=(int)Math.Min(int.MaxValue,Integer(row,"GiftsThisWeek"))};
                    long budget=Integer(row,"CouncilBudget");
                    if(npc.Remaining<0 && budget>=0 && npc.Spent>=0)npc.Remaining=Math.Max(0,budget-npc.Spent);
                    if(!double.TryParse(Text(row,"Favor"),NumberStyles.Float,CultureInfo.InvariantCulture,out npc.Favor)
                        || Double.IsInfinity(npc.Favor))npc.Favor=Double.NaN;
                    DateTime.TryParse(Text(row,"VendorResetTime"),CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out npc.Reset);
                    j.People[pair.Key]=npc;
                }
            }
            return j;
        }
    }
    internal sealed class Delivery {
        internal GuideQuest Quest;
        internal long Owned,Carried;
        internal readonly Dictionary<int,long> Reserved=new Dictionary<int,long>();
        internal bool InBag {get{return Carried>=Quest.Units;}}
        internal static GearReport Available(GearReport stock,IEnumerable<Delivery> orders){
            if(stock==null)return null;
            var result=new GearReport{At=stock.At};
            foreach(var p in stock.Owned)result.Owned[p.Key]=p.Value;
            foreach(var d in orders)foreach(var p in d.Reserved)
                result.Owned[p.Key]=Math.Max(0,result.Count(p.Key)-p.Value);
            return result;
        }
        internal int Missing {get{return (int)Math.Max(0,Quest.Units-Math.Max(0,Owned));}}
        internal bool Ready {get{return Owned>=Quest.Units;}}
        internal int Item {get{return Quest.Goods.Length==1?Quest.Goods[0]:0;}}
        internal static IEnumerable<Delivery> For(IEnumerable<GuideQuest> orders,GearReport stock){
            // Allocate overlapping requests once, even when filtering to one zone.
            var left=stock==null?null:new Dictionary<int,long>(stock.Owned);
            var carried=new Dictionary<int,long>();
            if(stock!=null)foreach(var entry in stock.Places){
                long n;if(entry.Value.TryGetValue("Inventory",out n))carried[entry.Key]=n;
            }
            foreach(var q in orders.Where(x=>x!=null && x.Order).OrderBy(x=>x.Goods.Length).ThenBy(x=>x.Id)){
                var d=new Delivery{Quest=q};
                if(left==null || q.Goods.Length==0)d.Owned=-1;
                else foreach(int id in q.Goods.OrderByDescending(i=>carried.ContainsKey(i)?carried[i]:0)){
                    long available;if(!left.TryGetValue(id,out available))continue;
                    long take=Math.Min(available,d.Missing);if(take<=0)continue;
                    long bag;carried.TryGetValue(id,out bag);
                    long used=Math.Min(take,bag);carried[id]=bag-used;d.Carried+=used;
                    d.Owned+=take;d.Reserved[id]=take;left[id]-=take;
                    if(d.Ready)break;
                }
                yield return d;
            }
        }
        internal int Batches(Recipe recipe,bool full){
            int yield=recipe.Yield(Item);
            return yield<=0?0:((full?Quest.Units:Missing)+yield-1)/yield;
        }
        internal double? Cost(Recipe recipe,Market market,ShoppingList list){
            return recipe.Cost!="" || Batches(recipe,true)==0?null:market.Cost(recipe,CraftBook.Choices(recipe,list))*Batches(recipe,true);
        }
        internal static void AddProject(List<ShoppingList> lists,string player,Recipe recipe,int runs){
            if(runs<=0)return;
            var list=lists.FirstOrDefault(x=>x.Player==player && x.Recipe==recipe.Id);
            if(list==null){list=new ShoppingList{Player=player,Recipe=recipe.Id};lists.Add(list);}
            list.Quantity=Math.Max(list.Quantity,runs);
        }
    }
}
