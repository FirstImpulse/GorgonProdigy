using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Web.Script.Serialization;

namespace GorgonProdigy {
    internal sealed class LootItem {
        internal readonly int Id,Icon,Stack;
        internal readonly double Value;
        internal readonly string Name,Kind,Needs,Effects,Description,Crafting,Notes;
        internal readonly bool Variable,DefaultRequirements;
        internal readonly string Slot;
        internal readonly int CraftPoints,Level;
        LootItem(string[] f){
            Id=int.Parse(f[0]);Name=f[1];Value=double.Parse(f[2],System.Globalization.CultureInfo.InvariantCulture);Icon=int.Parse(f[3]);Stack=int.Parse(f[4]);
            Kind=f[5];Needs=f[6];Effects=f[7];Description=f[8];Crafting=f[9];Notes=f[10];Variable=f[11]=="1";
            Slot=f[12];CraftPoints=int.Parse(f[13]);Level=int.Parse(f[14]);DefaultRequirements=f[15]=="1";
        }
        static readonly Lazy<Dictionary<int,LootItem>> catalog=new Lazy<Dictionary<int,LootItem>>(()=>{
            var map=new Dictionary<int,LootItem>();
            using(var file=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("LootItems.tsv"))){
                string line;
                while((line=file.ReadLine())!=null){
                    var x=new LootItem(line.Split('\t'));map.Add(x.Id,x);
                }
            }
            return map;
        });
        internal static IEnumerable<LootItem> All {get{return catalog.Value.Values;}}
        internal static LootItem Find(int id){
            LootItem x;return catalog.Value.TryGetValue(id,out x)?x:null;
        }
    }
    public sealed class LootGoal {
        public string Player,Name;
        public int Type,Amount;
        public long After;
        public bool Notify;
    }
    public sealed partial class Character {
        internal readonly LootBook Loot=new LootBook();
    }
    // One record for a player's finishing blow, one per collected stack. A shared
    // kill enters the ledger only when a receipt identifies its corpse.
    internal sealed class LootEvent {
        internal long Id,At,Session,Start,Source,XP,Seconds;
        internal long Fight;
        internal Reward[] Grants;
        internal string Area,Mob,Name="",Flags="";
        internal int Type,Quantity;
        internal bool Pickup {get{return Type>0;}}
        internal bool Verified {get{return Source!=0;}}
        internal double Worth(Market market){
            if(market==null)return Value;
            if(!Pickup || Flags.IndexOf("NO-RESELL",StringComparison.OrdinalIgnoreCase)>=0)return 0;
            return (market.Unit(Type)??0)*Quantity;
        }
        internal double Value {
            get {
                if(!Pickup || Flags.IndexOf("NO-RESELL",StringComparison.OrdinalIgnoreCase)>=0)return 0;
                var item=LootItem.Find(Type);
                return item==null?0:item.Value*Quantity;
            }
        }
        internal DateTime Date {get{return new DateTime(At*TimeSpan.TicksPerSecond);}}
    }
    internal struct EnemySight {
        internal string Name,Area;
        internal long First,Last;
    }
    internal sealed class LootBook {
        // Hits establish a sighting only. They never create a kill, stack or dry streak.
        internal readonly Dictionary<string,EnemySight> Sightings=new Dictionary<string,EnemySight>();
        internal int SightRevision;
        internal void Observe(string name,string area,long first,long last){
            if(first<=0 || last<first || last>DateTime.MaxValue.Ticks/TimeSpan.TicksPerSecond)return;
            if(String.IsNullOrEmpty(area))area="Unknown area";
            string key=name+"\t"+area;
            EnemySight old;
            if(Sightings.TryGetValue(key,out old)){
                if(first>=old.First && last<=old.Last)return;
                first=Math.Min(first,old.First);last=Math.Max(last,old.Last);
            }
            Sightings[key]=new EnemySight{Name=name,Area=area,First=first,Last=last};SightRevision++;
        }
        internal readonly List<LootEvent> Entries=new List<LootEvent>();
        internal long Last {get{return Entries.Count==0?0:Entries[Entries.Count-1].Id;}}
        internal long Count(LootGoal goal){
            long total=0;
            for(int i=Entries.Count-1;i>=0 && Entries[i].Id>goal.After;i--)
                if(Entries[i].Verified && Entries[i].Type==goal.Type)total+=Entries[i].Quantity;
            return total;
        }
        internal IEnumerable<LootEvent> Select(long session,string area,DateTime? date,bool verified){
            return Entries.Where(x=>x.Verified==verified && (session==0 || x.Session==session) &&
                (area==null || x.Area==area) && (!date.HasValue || x.Date.Date==date.Value));
        }
    }
    internal sealed class LootStats {
        internal readonly int Kills,Looted,Found,Dry,Longest;
        internal readonly long Units,Seconds,XP;
        internal readonly double Coins;
        internal double PerKill {get{return Kills==0?0:(double)Coins/Kills;}}
        internal double PerHour {get{return Seconds==0?0:Coins*3600.0/Seconds;}}
        internal double XPPerHour {get{return Seconds==0?0:XP*3600.0/Seconds;}}
        internal readonly double AverageGap;
        internal bool Overdue {get{return AverageGap>0 && Dry>AverageGap;}}
        internal static string Evidence(int sample){return sample<20?"Small sample":sample<100?"Moderate sample":"Large sample";}
        internal LootStats(IEnumerable<LootEvent> rows,int type=0,Market prices=null){
            long lastPickup=0;
            var kills=new HashSet<long>();var looted=new HashSet<long>();var found=new HashSet<long>();
            foreach(var x in rows){
                if(x.Verified)kills.Add(x.Source);
                if(!x.Pickup){XP+=x.XP;Seconds+=x.Seconds;continue;}
                if(x.Verified)looted.Add(x.Source);
                if(type!=0 && x.Type!=type)continue;
                if(x.Verified)found.Add(x.Source);
                lastPickup=Math.Max(lastPickup,x.Id);
                Units+=x.Quantity;Coins+=x.Worth(prices);
            }
            Kills=kills.Count;Looted=looted.Count;Found=found.Count;
            if(type!=0){
                int streak=0,first=-1,last=0,index=0;
                foreach(long id in kills.OrderBy(k=>k)){
                    if(found.Contains(id)){if(first<0)first=index;last=index;}
                    index++;
                    if(id>lastPickup)Dry++;
                    streak=found.Contains(id)?0:streak+1;
                    Longest=Math.Max(Longest,streak);
                }
                if(found.Count>=2)AverageGap=(last-first)/(double)(found.Count-1);
            }
        }
    }
    public sealed partial class Ledger {
        sealed class Receipt {
            public string Name {get;set;}
            public int TypeId {get;set;}
            public int Stack {get;set;}
            public string[] Flags {get;set;}
            public string FromName {get;set;}
            public long FromEntityId {get;set;}
        }
        readonly JavaScriptSerializer receipts=new JavaScriptSerializer{RecursionLimit=8,MaxJsonLength=8192};
        readonly Dictionary<string,LootEvent> corpses=new Dictionary<string,LootEvent>();
        internal event Action<Character,LootEvent> PickedUp;
        internal int LootRevision;
        long lastFight;
        void ClearCorpses(){corpses.Clear();lastFight=0;}
        LootEvent Entry(long id,long at,string mob){
            return new LootEvent{Id=id,At=at,Session=currentSession.AfterId,Start=currentSession.Start,
                Area=String.IsNullOrEmpty(Player.Hunt.Area)?"Unknown area":Player.Hunt.Area,Mob=mob};
        }
        void AppendLoot(LootEvent row){
            Player.Loot.Entries.Add(row);LootRevision++;
            foreach(var view in Player.Views)view.Sessions[0].Activity(row.At);
            CheckSessionStart(row.Id);
        }
        void Fatality(string attack,long id,string stamp,Kill own){
            var hit=Hunt.Hit.Match(attack);
            if(!hit.Success)return;
            var row=Entry(id,Skill.TimeCode(stamp),hit.Groups[1].Value);
            if(row.At<=0)return;
            row.Source=id;
            if(corpses.Count>=2048){
                foreach(var key in corpses.Where(p=>row.At-p.Value.At>600).Select(p=>p.Key).ToList())corpses.Remove(key);
                if(corpses.Count>=4096)corpses.Clear();
            }
            corpses[hit.Groups[2].Value]=row;
            if(own==null)return;
            row.XP=own.Gains.Sum(g=>g.XP);
            row.Fight=Math.Max(0,own.At-own.FirstHit);
            if(own.Gains.Count>0)row.Grants=own.Gains.ToArray();
            // Inter-kill time includes movement. Exclude idle gaps and zone changes.
            row.Seconds=lastFight>0 && row.At>=lastFight && row.At-lastFight<=300?
                row.At-lastFight:Math.Max(0,row.At-own.FirstHit);
            lastFight=row.At;
            AppendLoot(row);
        }
        void ReceiveLoot(string body,long id,string stamp){
            if(body.Length>8192 || body.IndexOf("\"FromName\"",StringComparison.Ordinal)<0)return;
            Receipt r;
            try{r=receipts.Deserialize<Receipt>(body.Substring(15));}
            catch(ArgumentException){return;}
            catch(InvalidOperationException){return;}
            catch(FormatException){return;}
            catch(OverflowException){return;}
            if(r==null || r.Stack<1 || r.TypeId<1 || String.IsNullOrWhiteSpace(r.Name) ||
                String.IsNullOrWhiteSpace(r.FromName) || r.Name.Length>256 || r.FromName.Length>256)return;
            var row=Entry(id,Skill.TimeCode(stamp),r.FromName.Trim());
            if(row.At<=0)return;
            LootEvent mob;
            if(r.FromEntityId>0 && corpses.TryGetValue(r.FromEntityId.ToString(),out mob) &&
                row.At>=mob.At && row.At-mob.At<=600 && String.Equals(mob.Mob,row.Mob,StringComparison.OrdinalIgnoreCase)){
                row.Source=mob.Id;row.Mob=mob.Mob;
            }
            row.Type=r.TypeId;row.Name=r.Name;row.Quantity=r.Stack;
            row.Flags=String.Join(", ",r.Flags??new string[0]);
            AppendLoot(row);
            if(row.Verified && PickedUp!=null)PickedUp(Player,row);
        }
    }
}
