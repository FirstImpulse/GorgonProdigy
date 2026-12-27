using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        IEnumerable<LootEvent> VerifiedRows {get{return active.Loot.Entries.Where(x=>x.Verified);}}
        void Planner(){
            Navigate("Farm planner",()=>{
                LootAction("Find an item",true,ItemSearch);LootAction("Refresh",false,()=>DrawTool());
                if(!HasPlayer())return;
                var open=MyGoals().Where(g=>active.Loot.Count(g)<g.Amount).ToList();
                if(open.Count==0){LootMessage("Choose an item to set a collection goal and see where it dropped for you.");return;}
                var remaining=open.GroupBy(g=>g.Type).ToDictionary(g=>g.Key,g=>g.Max(x=>x.Amount-active.Loot.Count(x)));
                foreach(var g in open)LootRow(g.Name,Num(remaining[g.Type])+" left","Collected "+Num(g.Amount-remaining[g.Type])+" / "+Num(g.Amount),()=>PlanItem(g.Type),g.Type);
                Section("Best areas for your wishlist");
                var estimates=FarmEstimate.Rank(active.Loot.Entries,remaining,true);
                var matches=VerifiedRows.Where(x=>x.Pickup && remaining.ContainsKey(x.Type)).ToLookup(x=>x.Area,x=>x.Type);
                if(estimates.Count==0)Detail("Waiting for matching mob receipts.");
                foreach(var e in estimates.Take(25)){
                    var known=new HashSet<int>(matches[e.Area]);
                    string names=String.Join(", ",open.Where(g=>known.Contains(g.Type)).Select(g=>g.Name));
                    LootRow(e.Area,e.Coverage+" / "+open.Count+" goals",names+"\n"+Forecast(e),()=>AreaDetail(e.Area));
                }
                Foot("Ranked by goals covered, then time for those goals. Estimates use recorded kill intervals, excluding gaps over five minutes. Shared kills can skew rates.");
            });
        }
        static string Forecast(FarmEstimate e){
            return (e.PerHour>0?e.PerHour.ToString("0.##",US)+" items/h   ·   "+EtaText(e.Seconds,false):"Timing unavailable")+
                "\n≈ "+Num((long)e.Kills)+" kills   ·   "+(e.ExpectedXP>0?"≈ "+Short((long)e.ExpectedXP)+" XP":"XP unknown")+"   ·   "+Num(e.Sample)+" sampled";
        }
        void PlanItem(int id){
            if(active==null)return;
            var goal=MyGoals().FirstOrDefault(g=>g.Type==id);
            long saved=goal==null?0:Math.Max(0L,goal.Amount-active.Loot.Count(goal));
            int count=(int)Math.Max(1,saved);
            Navigate("Plan a hunt",()=>{
                LootAction("Refresh",false,()=>{if(goal!=null)count=(int)Math.Max(1,goal.Amount-active.Loot.Count(goal));DrawTool();});
                long remaining=goal==null?0:Math.Max(0L,goal.Amount-active.Loot.Count(goal));
                LootHeading(ItemName(id),goal==null?"Set a goal for future mob pickups.":Num(active.Loot.Count(goal))+" / "+Num(goal.Amount)+" collected");
                ToolNumber("Quantity left to farm",count,1,9999999,n=>count=n,"Estimate",true);
                if(remaining<count || goal==null)LootRows.Children.Add(Chip(goal==null?"Add to wishlist":"Increase goal to match",true,()=>{
                    if(!AcceptNumbers())return;
                    Wish(id,count);goal=MyGoals().First(g=>g.Type==id);DrawTool();
                }));
                if(goal!=null)LootRows.Children.Add(Chip("Manage wishlist",false,()=>LootSection(3)));
                Section("Fastest observed sources");
                var estimates=FarmEstimate.Rank(active.Loot.Entries,new Dictionary<int,long>{{id,count}},false);
                if(estimates.Count==0)Detail("No verified mob pickups for this item yet. Check the item’s catalog sources.");
                foreach(var e in estimates){
                    string finish=e.Seconds>0 && e.Seconds<31536000?"By "+DateTime.Now.AddSeconds(e.Seconds).ToString(e.Seconds>86400?"MMM d, HH:mm":"HH:mm",US):"";
                    LootRow(e.Mob,finish,e.Area+"\n"+Forecast(e),()=>Beast(e.Mob));
                }
                Foot("Forecast for "+Num(count)+" additional items. Small samples are less reliable. XP is from recorded kills.");
            });
        }
        void Areas(){
            Navigate("Area guide",()=>{
                if(!HasPlayer())return;
                string area=active.Hunt.Area;
                if(!String.IsNullOrEmpty(area))LootAction("Current area",true,()=>AreaDetail(area));
                LootAction("Compare places",false,ComparePlaces);
                var names=VerifiedRows.Select(x=>x.Area).Union(active.Journal.Select(x=>x.Area)).Where(s=>!String.IsNullOrEmpty(s) && MatchesTool(s)).OrderBy(s=>s);
                ToolList(names,s=>LootRow(s,s==area?"Here":"","",()=>AreaDetail(s)),"No matching areas in your logs.");
            },"Find a visited area");
        }
        static string AreaReport(AreaIntel a){
            return a.Sessions+(a.Sessions==1?" session":" sessions")+"    ·    "+(a.Best>0?"Best "+RateText(a.Best*12,false):"No XP record")+
                (a.Valuable.Count==0?"":"\nTop value   "+String.Join(", ",a.Valuable))+
                (a.Loadout.Count==0?"":"\nSuggested   "+String.Join(" + ",a.Loadout))+
                (a.Wishlist.Count==0?"":"\nWishlist   "+String.Join(", ",a.Wishlist.Take(4)));
        }
        void AreaDetail(string area){
            Navigate("Area guide",()=>{
                var a=AreaIntel.Build(active,area,MyGoals(),LootMarket);
                LootHeading(area,AreaReport(a));LootAction("Refresh",false,()=>DrawTool());
                if(a.Loadout.Count>0 && a.Loadout.All(x=>active.Tracked.Contains(x))){
                    bool already=Profiles().Any(x=>x.Pins.Count==a.Loadout.Count && !x.Pins.Except(a.Loadout).Any());
                    if(!already)LootAction("Save suggested loadout",true,()=>{
                        string name=area;int suffix=1;
                        while(Profiles().Any(x=>String.Equals(x.Name,name,StringComparison.OrdinalIgnoreCase)))name=area+" "+(++suffix);
                        prefs.Profiles.Add(new PinProfile{Player=active.Key,Name=name,Pins=a.Loadout.ToList()});Remember();DrawTool(false);
                    });
                    else LootMessage("Suggested skills saved under Combat → Pinned skill sets.",green);
                }
                if(a.Skills.Count>0)Detail("Top XP skills    "+String.Join(", ",a.Skills));
                var wishlist=new HashSet<int>(MyGoals().Where(g=>active.Loot.Count(g)<g.Amount).Select(g=>g.Type));
                Section("Mobs by total value");
                foreach(var group in a.Rows.GroupBy(x=>x.Mob).OrderByDescending(g=>g.Sum(x=>x.Worth(LootMarket))).Take(50)){
                    var s=new LootStats(group,0,LootMarket);
                    string goals=String.Join(", ",group.Where(x=>wishlist.Contains(x.Type)).Select(x=>x.Name).Distinct());
                    LootRow(group.Key,CoinText(s.Coins)+"c",Num(s.Kills)+" kills"+(goals==""?"":"   ·   Wanted   "+goals),()=>Beast(group.Key));
                }
                var gains=active.Journal.Where(x=>x.Area==area).ToLookup(g=>g.Session);
                var rows=a.Rows.ToLookup(x=>x.Session);
                Section("Sessions and best skill pairs");
                foreach(long key in gains.Select(g=>g.Key).Union(rows.Select(g=>g.Key)).OrderByDescending(x=>x).Take(20)){
                    var s=new LootStats(rows[key],0,LootMarket);
                    var skills=gains[key].GroupBy(g=>g.Skill).OrderByDescending(g=>g.Sum(x=>x.XP)).Take(2).Select(g=>g.Key);
                    long at=gains[key].Select(g=>g.At).Concat(rows[key].Select(x=>x.At)).Min();
                    Detail(LootTime(at).ToString("MMM d, HH:mm",US)+"    "+Short(gains[key].Sum(g=>g.XP))+" XP   ·   "+s.Kills+" kills   ·   "+CoinText(s.Coins)+"c\n"+String.Join(" + ",skills));
                }
                Section("Collected items");
                ToolList(a.Rows.Where(x=>x.Pickup).GroupBy(x=>x.Type).OrderByDescending(g=>g.Sum(x=>(long)x.Quantity)),
                    g=>LootRow(g.First().Name,"×"+Num(g.Sum(x=>(long)x.Quantity)),"",()=>ItemDetails(g.Key),g.Key),"No recorded pickups here yet.");
                Foot("Suggested skills earned the most XP in your best five-minute window here. Saving a loadout leaves current pins unchanged.");
            });
        }
        void Bestiary(){
            Navigate("Bestiary",()=>{
                if(!HasPlayer())return;
                var rows=VerifiedRows.ToLookup(x=>x.Mob);
                var seen=active.Loot.Sightings.Values.ToLookup(s=>s.Name);
                var beasts=rows.Select(g=>g.Key).Union(seen.Select(g=>g.Key)).Where(name=>MatchesTool(name) ||
                    rows[name].Any(x=>MatchesTool(x.Area) || MatchesTool(x.Name)) || seen[name].Any(x=>MatchesTool(x.Area)))
                    .Select(name=>new{Name=name,Stats=new LootStats(rows[name]),Places=rows[name].Select(x=>x.Area).Union(seen[name].Select(x=>x.Area))})
                    .OrderByDescending(x=>x.Stats.Kills).ThenBy(x=>x.Name);
                ToolList(beasts,x=>LootRow(x.Name,Num(x.Stats.Kills)+" kills",String.Join(", ",x.Places)+"   ·   "+Num(x.Stats.Looted)+" looted",()=>Beast(x.Name)),
                    "No matching encounters. Enable combat logging for kill history.");
                Foot("Your hits establish sightings. Only finishing blows and shared kills confirmed by a pickup count as kills.");
            },"Enemy, area or collected item");
        }
        void Beast(string name){
            Navigate("Bestiary",()=>{
                var rows=VerifiedRows.Where(x=>x.Mob==name).ToList();
                var seen=active.Loot.Sightings.Values.Where(x=>x.Name==name).ToList();
                if(rows.Count==0 && seen.Count==0){LootMessage("No recorded encounters.");return;}
                var dates=rows.Select(x=>x.Date).Concat(seen.SelectMany(x=>new[]{LootTime(x.First),LootTime(x.Last)}));
                var stats=new LootStats(rows,0,LootMarket);
                var fights=rows.Where(x=>!x.Pickup && x.Fight>0).ToList();
                LootHeading(name,Num(stats.Kills)+" kills    ·    "+Num(stats.Looted)+" looted    ·    "+(fights.Count>0?fights.Average(x=>x.Fight).ToString("0.#",US)+"s avg fight":"Fight time unknown")+
                    "\n"+dates.Min().ToString("MMM d yyyy, HH:mm",US)+"   →   "+dates.Max().ToString("MMM d yyyy, HH:mm",US));
                LootAction("Refresh",false,()=>DrawTool());
                foreach(string area in rows.Select(x=>x.Area).Union(seen.Select(x=>x.Area)))LootAction(area,false,()=>AreaDetail(area));
                var kills=rows.Where(x=>x.Grants!=null && x.Grants.Length>0).ToList();
                if(kills.Count>0){
                    Section("Average skill XP   ·   "+Num(kills.Count)+" recorded kills");
                    foreach(var g in kills.SelectMany(x=>x.Grants).GroupBy(g=>g.Skill).OrderByDescending(g=>g.Sum(x=>x.XP)))
                        Detail(g.Key+"     +"+Num((long)Math.Round(g.Sum(x=>x.XP)/(double)kills.Count))+" XP");
                }else Detail("No per-skill awards recorded yet.");
                Section("Items   ·   frequency per looted corpse");
                ToolList(rows.Where(x=>x.Pickup).GroupBy(x=>x.Type).OrderByDescending(g=>g.Count()),g=>{
                    var s=new LootStats(rows,g.Key);
                    LootRow(g.First().Name,"×"+Num(s.Units),Frequency(s.Found,s.Looted,s.Units)+"\n"+StreakText(s),()=>ItemDetails(g.Key),g.Key);
                },"Waiting for item receipts.");
                Foot("Only timed fights and kills with recorded XP contribute to averages. Dry streaks count kills without a recorded pickup.");
            });
        }
        void Trends(){
            int range=0,offset=0;
            Navigate("Trends",()=>{
                if(!HasPlayer())return;
                string[] titles={"Session","Day","Week","Month","Routes"};
                for(int i=0;i<titles.Length;i++){
                    int next=i;LootAction(titles[i],range==i,()=>{range=next;offset=0;DrawTool();});
                }
                var runs=active.Combined.Sessions;
                if(range==4){Routes(runs);return;}
                DateTime now=DateTime.Now;
                DateTime first=now.Date;
                int count=24;long span=3600;
                IEnumerable<FieldGain> gains=active.Journal;
                IEnumerable<LootEvent> rows=VerifiedRows;
                string label="";
                if(range==0){
                    if(offset>=runs.Count){LootMessage("Waiting for a session.");return;}
                    var run=runs[offset];
                    first=LootTime(run.Start);
                    gains=gains.Where(g=>g.Session==run.AfterId);rows=rows.Where(x=>x.Session==run.AfterId);
                    long seconds=Math.Max(1,run.Seconds(now)??(gains.Select(g=>g.At).Concat(rows.Select(x=>x.At)).DefaultIfEmpty(run.Start).Max()-run.Start));
                    span=Math.Max(60,60*(long)Math.Ceiling((seconds+1)/1800.0));
                    count=(int)(seconds/span)+1;
                    label=run.Name??"";
                }else if(range==1)first=first.AddDays(-offset);
                else if(range==2){first=first.AddDays(-((int)first.DayOfWeek+6)%7-7*offset);count=7;span=86400;}
                else {first=new DateTime(now.Year,now.Month,1).AddMonths(-offset);count=DateTime.DaysInMonth(first.Year,first.Month);span=86400;}
                var bins=FarmPeriod.Bins(gains,rows,SecondsAt(first),span,count,LootMarket);
                var nav=new WrapPanel();
                if(offset<(range==0?runs.Count-1:240))nav.Children.Add(Chip("‹ Earlier",false,()=>{offset++;DrawTool();}));
                nav.Children.Add(Chip("Refresh",false,()=>DrawTool()));
                if(offset>0)nav.Children.Add(Chip("Later ›",false,()=>{offset--;DrawTool();}));
                LootSummary.Children.Add(nav);
                string when=first.ToString(range==0?"MMM d, HH:mm":range==3?"MMMM yyyy":"MMM d, yyyy",US);
                if(range==2)when+=" – "+first.AddDays(6).ToString("MMM d",US);
                LootHeading(when+"   "+label,Num(bins.Sum(b=>b.XP))+" XP    ·    "+Num(bins.Sum(b=>b.Tokens))+" tokens\n"+
                    Num(bins.Sum(b=>b.Kills))+" kills   ·   "+Num(bins.Sum(b=>b.Units))+" items   ·   ≈ "+CoinText(bins.Sum(b=>b.Value))+"c");
                Graph("XP gained",bins.Select(b=>(double)b.XP).ToArray(),green,first,span);
                Graph("Loot value  ·  councils",bins.Select(b=>b.Value).ToArray(),gold,first,span);
                Graph("Kills / min",bins.Select(b=>b.Kills*60.0/span).ToArray(),Ink("86BEEE"),first,span);
                Section("Personal records");
                Detail("Best five minutes    "+RateText(active.Combined.BestFive*12,true));
                var best=VerifiedRows.GroupBy(x=>x.Date.Date).Select(g=>new{Day=g.Key,Value=g.Sum(x=>x.Worth(LootMarket))}).OrderByDescending(g=>g.Value).FirstOrDefault();
                if(best!=null)Detail("Most loot in a day    "+CoinText(best.Value)+"c    ·    "+best.Day.ToString("MMM d, yyyy",US));
                Foot("Each bar spans "+(span==86400?"one day":span==3600?"one hour":(span/60)+" min")+". Hover for details. Kills/min uses the full interval. Export an XP and loot card from Session.");
            });
        }
        void Graph(string title,double[] values,Brush color,DateTime start,long step){
            double max=values.Max();
            Section(title+"     ·     peak "+max.ToString("#,0.##",US));
            var plot=new System.Windows.Controls.Primitives.UniformGrid{Rows=1,Height=58,Background=Surface("FieldBrush")};
            for(int i=0;i<values.Length;i++){
                string time=start.AddSeconds(i*step).ToString(step==86400?"MMM d":"HH:mm",US);
                var cell=new Grid{Background=Brushes.Transparent,ToolTip=time+"    "+values[i].ToString("#,0.###",US)};
                cell.Children.Add(new Border{VerticalAlignment=VerticalAlignment.Bottom,Height=max==0?0:values[i]/max*54,MaxWidth=48,
                    Margin=new Thickness(1,0,1,0),Background=color,CornerRadius=new CornerRadius(2,2,0,0)});
                plot.Children.Add(cell);
            }
            LootRows.Children.Add(plot);
            var labels=new DockPanel();
            string fmt=step>=86400?"MMM d":"HH:mm";
            var end=LootLine(start.AddSeconds(step*(values.Length-1)).ToString(fmt,US),11,HintInk);
            DockPanel.SetDock(end,Dock.Right);if(values.Length>1)labels.Children.Add(end);
            labels.Children.Add(LootLine(start.ToString(fmt,US),11,HintInk));LootRows.Children.Add(labels);
        }
        void Routes(IEnumerable<LoginSummary> sessions){
            var groups=VerifiedRows.ToLookup(x=>x.Session);
            var gains=active.Journal.ToLookup(g=>g.Session);
            var runs=sessions.Select(r=>new{Run=r,Stats=new LootStats(groups[r.AfterId],0,LootMarket),Seconds=r.Seconds(DateTime.Now,prefs.PauseIdle)??0,
                Route=String.Join("  ›  ",FarmPeriod.Route(gains[r.AfterId],groups[r.AfterId]))}).ToList();
            if(runs.Count==0){LootMessage("No sessions yet.");return;}
            var baseline=runs[0];
            LootMessage("Compare recent routes with your latest session. Changes show value per hour.");
            foreach(var row in runs){
                var run=row.Run;
                double diff=row.Seconds>0 && baseline.Seconds>0?(row.Stats.Coins/row.Seconds-baseline.Stats.Coins/baseline.Seconds)*3600:0;
                Section((run.Name??"")+"   "+LootTime(run.Start).ToString("MMM d, HH:mm",US)+"   ·   "+Num(row.Stats.Kills)+" kills");
                Detail(row.Route==""?"Area unknown":row.Route);
                Detail(row.Seconds<=0?"No timing available":RateText(run.XP*3600.0/row.Seconds,false)+"   ·   "+
                    CoinText(row.Stats.Coins*3600/row.Seconds)+"c/h"+(row==baseline?"   ·   Latest":baseline.Seconds>0?"   ("+diff.ToString("+0;-0;0",US)+"c/h)":""),
                    diff==0?HintInk:diff>0?green:loss);
            }
        }
    }
}
