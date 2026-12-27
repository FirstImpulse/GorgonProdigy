using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        const string WisdomWindow="Combat Wisdom",TripWindow="Trip planner";
        ActivityPrefs ActivityOptions {get{return Plans.Activity;}}
        ActivityBook ActivityLog {get{return active.Events;}}
        long ActivityStart {get{return active.Sessions.Count==0?0:active.Sessions[0].AfterId;}}
        IEnumerable<ActivityEntry> HistoryRows(string kind,bool session){
            return ActivityLog.History(kind,session?ActivityStart:0);
        }
        static string ChangeLabel(long n){return (n>0?"+":"")+Num(n);}
        static string EventTime(long at){return LootTime(at).ToString("MMM d, HH:mm",US);}
        static string LocationName(string area){
            if(String.IsNullOrEmpty(area))return "Unknown zone";
            string pretty;return World.Areas.TryGetValue(area,out pretty)?pretty:area;
        }
        void RepaintActivity(){fieldSecond=-1;adventureRevision++;Remember();DrawTool(false);}
        void ActivityArrived(Character ch,ActivityEntry row){
            if(ch!=active || row.At<SecondsAt(DateTime.Now)-60)return;
            if(row.Kind=="Favor" && row.Description!="" && ActivityOptions.Unlocks)
                AdventureNotice("New favor services",row.Name+"   ·   "+row.Description);
        }
        Character syncedOwner;
        Sheet syncedSheet;
        int syncedVersion=-1;
        long syncedStart;
        void SyncActivity(){
            if(active==null || feed==null || feed.Data.Player!=active)return;
            bool switched=active!=syncedOwner;
            if(!switched && syncedVersion==ActivityLog.Revision && syncedSheet==active.Report && syncedStart==ActivityStart)return;
            if(switched){chatLines.Clear();account=null;accountRead++;readingAccount=false;lastTimerTick=0;}
            syncedOwner=active;syncedVersion=ActivityLog.Revision;syncedSheet=active.Report;syncedStart=ActivityStart;
            var opt=ActivityOptions;
            bool save=opt.Snapshot(active.Report);
            if(opt.AdvanceLists(active,prefs.Field,Crafts.Project)){projectRevision++;save=true;}
            if(opt.CompleteTasks(active,Plans.Tasks)){adventureRevision++;save=true;}
            foreach(var clock in opt.Timers){
                var last=HistoryRows("Wisdom",false).FirstOrDefault(x=>x.Name==clock.Name);
                if(last!=null && last.At>clock.Last){clock.Last=last.At;save=true;}
            }
            if(save)Remember();
            fieldSecond=-1;
            if(page==10 && tool!=null && !F<ScrollViewer>("ToolScroll").IsKeyboardFocusWithin &&
                new[]{WisdomWindow,TripWindow,"Wallet","Craft history","Death recap","Quest & favor changes",
                    "Shopping lists","Combined list","My collection","Recipes"}.Contains(tool.Title))DrawTool(false);
        }
        long lastTimerTick;
        void TickActivity(long now){
            if(chatChanged && now>chatRedraw && page==10 && tool!=null && tool.Title=="Chat alerts" && !F<ScrollViewer>("ToolScroll").IsKeyboardFocusWithin){
                chatRedraw=now;chatChanged=false;if(entryHistoryVisible)DrawTool(false);
            }
            bool ready=active!=null && feed!=null && feed.Data.Player==active;
            if(ready){
                foreach(var t in ActivityOptions.Timers){
                    long due=t.Last+t.Minutes*60;
                    if(lastTimerTick>0 && lastTimerTick<due && now>=due && t.Alerted!=t.Last){
                        t.Alerted=t.Last;Remember();AdventureNotice("Boss timer elapsed",t.Name+"   ·   Estimated ready");
                    }
                }
                lastTimerTick=now;
                if(page==10 && tool!=null && tool.Title==WisdomWindow)foreach(var update in adventureClocks.ToArray())update();
                if((FieldEnabled(TripWindow) || ActivityOptions.Monitor && ActivityOptions.Missing ||
                    page==10 && tool!=null && tool.Title==TripWindow) && now>=nextStorageCheck && !readingStorage){
                    nextStorageCheck=now+8;ReadInventory(true);
                }
            }
            DisplayField(WisdomWindow,ready && FieldEnabled(WisdomWindow),now.ToString(),DrawWisdom);
            DisplayField(TripWindow,ready && FieldEnabled(TripWindow),ready?active.Key+"|"+ActivityLog.Revision+"|"+adventureRevision+"|"+storageRevision+"|"+projectRevision:"",DrawTrip);
        }
        static string TimerLabel(BossClock t){
            long left=t.Last+t.Minutes*60-SecondsAt(DateTime.Now);
            return left>0?Countdown(left):"Ready (est.)";
        }
        string WisdomPace(){
            long amount=HistoryRows("Wisdom",true).Sum(r=>r.Amount);
            long elapsed=active.Sessions.Count==0?0:active.Sessions[0].Seconds(DateTime.Now,false)??0;
            return Num(amount)+" this session   ·   "+(elapsed>0?Num((long)(3600.0*amount/elapsed))+"/h":"Rate pending");
        }
        void DrawWisdom(FieldPanel p){
            p.Body.Children.Add(LootLine(WisdomPace(),13,Surface("TextInk"),true));
            foreach(var t in ActivityOptions.Timers.OrderBy(x=>x.Last+x.Minutes*60).Take(5))
                p.Body.Children.Add(PanelButton(t.Name,TimerLabel(t),()=>BossPage(t.Name,t.Last)));
            if(ActivityOptions.Timers.Count==0)p.Body.Children.Add(PanelButton("Add a boss timer","›",WisdomPage));
        }
        void WisdomPage(){
            bool session=true,byZone=false;
            Navigate(WisdomWindow,()=>{
                if(!HasPlayer())return;
                LootAction(session?"Session":"All time",true,()=>{session=!session;tool.Index=0;DrawTool();});
                LootAction(byZone?"By zone":"By enemy",false,()=>{byZone=!byZone;tool.Index=0;DrawTool();});
                LootAction("Window",FieldEnabled(WisdomWindow),()=>WindowSettings(WisdomWindow,-1));
                var rows=HistoryRows("Wisdom",session).ToList();
                var summary=LiveTime(WisdomPace);LootRows.Children.Add(summary);
                if(!session)Detail(Num(rows.Sum(x=>x.Amount))+" recorded across all logs.");
                if(ActivityOptions.Timers.Count>0){
                    Section("Boss timers   ·   estimated");
                    foreach(var t in ActivityOptions.Timers){
                        var pair=Pair(CardLabel(t.Name,13,Surface("TextInk"),true),LiveTime(()=>TimerLabel(t)));
                        var button=new Button{Content=pair,Style=(Style)win.FindResource("MenuChoice"),Background=Surface("CardBrush"),Margin=new Thickness(0,1,0,3)};
                        button.Click+=delegate{BossPage(t.Name,t.Last);};LootRows.Children.Add(button);
                    }
                }
                if(ActivityLog.DailyWisdom.Count>0){
                    DateTime first=DateTime.Today.AddDays(-13);
                    Graph("Daily Wisdom",Enumerable.Range(0,14).Select(i=>{long n;ActivityLog.DailyWisdom.TryGetValue(first.AddDays(i),out n);return (double)n;}).ToArray(),gold,first,86400);
                }
                Section(byZone?"Zones":"Enemies");
                var groups=rows.Where(e=>MatchesTool(e.Name) || MatchesTool(LocationName(e.Area))).GroupBy(e=>byZone?LocationName(e.Area):e.Name);
                ToolList(groups.OrderByDescending(g=>g.Sum(x=>x.Amount)),g=>{
                    var e=g.First();
                    LootRow(g.Key,"+"+Num(g.Sum(r=>r.Amount)),Joined(Num(g.Count())+" awards",byZone?e.Name:LocationName(e.Area),EventTime(e.At)),
                        ()=>{if(byZone){byZone=false;Box("ToolSearch").Text=g.Key;DrawTool();}else BossPage(e.Name,e.At);});
                },session?"No Wisdom awards this session. Try All time.":"No matching Combat Wisdom awards in the logs.");
                Foot("Select an enemy to set a cooldown estimate. Timers restart on a matching award.");
            },"Enemy or zone");
        }
        void BossPage(string name,long when){
            Navigate("Boss timer",()=>{
                var clocks=ActivityOptions.Timers;
                var t=clocks.FirstOrDefault(x=>x.Name==name);
                LootHeading(name,"Last award   ·   "+EventTime(when));
                ToolNumber("Minutes",t==null?180:t.Minutes,1,10080,n=>{
                    if(t==null){t=new BossClock{Name=name};clocks.Add(t);}
                    t.Last=when;t.Minutes=n;t.Alerted=0;RepaintActivity();
                },t==null?"Start":"Save");
                if(t!=null){
                    Detail("Estimated ready   ·   "+EventTime(t.Last+t.Minutes*60),green);
                    LootAction("Remove timer",false,()=>{clocks.Remove(t);RepaintActivity();});
                }
                Detail("Choose the cooldown for this enemy. The log records each award. Return times may vary.");
                Section("Previous awards");
                ToolList(HistoryRows("Wisdom",false).Where(x=>x.Name==name),x=>Detail(Joined(EventTime(x.At),LocationName(x.Area),"+"+Num(x.Amount))));
            });
        }
        void DeathPage(){
            string area="",mode="Recaps";
            Navigate("Death recap",()=>{
                if(!HasPlayer())return;
                var rows=HistoryRows("Death",false).ToList();
                Pick(mode,mode,new[]{"Recaps","Dangerous enemies","By zone"},v=>mode=v);
                AreaPick(area,rows.Select(e=>LocationName(e.Area)),s=>area=s);
                Pick(ActivityOptions.Seconds+" sec",ActivityOptions.Seconds+" sec",new[]{"10 sec","15 sec","20 sec","25 sec","30 sec"},
                    s=>{ActivityOptions.Seconds=int.Parse(s.Substring(0,2));Remember();});
                rows=rows.Where(x=>(area=="" || LocationName(x.Area)==area) && (MatchesTool(x.Name) || MatchesTool(x.Description) || MatchesTool(LocationName(x.Area)))).ToList();
                if(mode=="Recaps"){
                    ToolList(rows,x=>LootRow(x.Name,EventTime(x.At),Joined(x.Description,LocationName(x.Area)),()=>LastHits(x)),
                        "No matching fatal hits on this character. Turn on combat logging in the game.");
                }else ToolList(rows.GroupBy(x=>mode=="By zone"?LocationName(x.Area):x.Name).OrderByDescending(g=>g.Count()),
                    g=>LootRow(g.Key,g.Count()+" fatal",Joined("Last",EventTime(g.First().At),g.First().Description),()=>{
                        if(mode=="By zone")area=g.Key;else Box("ToolSearch").Text=g.Key;
                        mode="Recaps";tool.Index=0;DrawTool();
                    }));
                Foot("Select a death to review the last "+ActivityOptions.Seconds+" seconds.");
            },"Enemy, ability or zone");
        }
        void LastHits(ActivityEntry death){
            Navigate("Final hits",()=>{
                var hits=death.Hits.Where(h=>h.At>=death.At-ActivityOptions.Seconds).ToList();
                LootHeading(death.Name,Joined(death.Description,LocationName(death.Area),EventTime(death.At)));
                Detail(Num(hits.Sum(h=>(long)h.Health))+" health   ·   "+Num(hits.Sum(h=>(long)h.Armor))+" armor lost",loss);
                var heals=hits.Where(h=>h.Heal);
                Detail(Num(heals.Sum(h=>(long)h.Healing))+" healing recorded   ·   "+heals.Count(h=>h.Healing==0)+" casts without amounts",green);
                foreach(var g in hits.Where(h=>!h.Heal).GroupBy(h=>h.Type).OrderByDescending(g=>g.Sum(h=>(long)h.Health+h.Armor)))
                    Detail(g.Key+"   ·   "+Num(g.Sum(h=>(long)h.Health+h.Armor)));
                Section("Final "+ActivityOptions.Seconds+" seconds   ·   newest first");
                ToolList(hits.AsEnumerable().Reverse(),h=>{
                    string value=h.Heal?(h.Healing>0?"+"+Num(h.Healing):"Heal cast"):"−"+Num((long)h.Health+h.Armor);
                    LootRows.Children.Add(Pair(CardLabel(Joined((h.At-death.At)+"s",h.Ability),13,Surface("TextInk"),true),CardLabel(value,13,h.Heal?green:loss,true)));
                    Detail(Joined(h.Source,h.Type));
                });
                Foot("Damage types use unambiguous ability matches. A cast alone does not confirm healing.");
            });
        }
        void CraftHistory(){
            string mode="By recipe";bool session=true;
            Navigate("Craft history",()=>{
                if(!HasPlayer())return;
                Pick(mode,mode,new[]{"By recipe","Timeline","First crafts","Projects"},s=>mode=s);
                if(mode!="Projects")LootAction(session?"Session":"All time",true,()=>{session=!session;tool.Index=0;DrawTool();});
                LootAction("Lists",false,Shopping);
                WindowCheck("Count crafts toward tracked lists",ActivityOptions.Advance,b=>{ActivityOptions.Advance=b;ActivityOptions.CraftAfter=Math.Max(ActivityStart,ActivityLog.Last);});
                if(mode=="Projects"){
                    ToolList(ActivityOptions.Finished.Where(l=>MatchesTool(l.Name)),l=>LootRow(l.Name,"Complete",EventTime(l.At),()=>{
                            Recipe recipe;if(FieldGuide.Data.Recipes.TryGetValue(l.Recipe,out recipe))Materials(recipe,0);
                        }),"No completed projects. Track a saved shopping list to count matching crafts.");
                    return;
                }
                var rows=HistoryRows("Craft",session).Where(e=>MatchesTool(e.Name) || FieldGuide.Data.Recipes.ContainsKey(e.Code) &&
                    MatchesTool(FieldGuide.Data.Recipes[e.Code].Skill)).ToList();
                Detail(Num(rows.Count)+" uses   ·   "+Num(rows.Sum(e=>e.XP))+" matched XP   ·   "+Num(rows.Count(e=>e.Count==1))+" first crafts",gold);
                if(mode=="By recipe")ToolList(rows.GroupBy(e=>e.Code),g=>{
                    var e=g.First();long xp=g.Sum(x=>x.XP);
                    LootRow(e.Name,"×"+Num(g.Count()),Joined(xp==0?"XP unknown":Num(xp)+" XP",EventTime(e.At),g.Any(x=>x.Count==1)?"First craft":""),
                        ()=>CraftReview(g.ToList()));
                },"No matching recipe uses. Try All time or enable detailed logs.");
                else ToolList(rows.Where(e=>mode!="First crafts" || e.Count==1),e=>
                    LootRow(e.Name,e.XP>0?"+"+Num(e.XP)+" XP":"",Joined(EventTime(e.At),e.Count==1?"First craft":e.Count>1?"Use #"+Num(e.Count):"",LocationName(e.Area)),()=>CraftReview(new List<ActivityEntry>{e})));
                Foot("Includes utility recipes. XP requires a matching skill award within one second. First crafts use completion count 1.");
            },"Recipe or skill");
        }
        void CraftReview(List<ActivityEntry> rows){
            Navigate("Craft details",()=>{
                Recipe r;int runs=rows.Count;
                LootHeading(rows[0].Name,Num(runs)+" uses   ·   "+Num(rows.Sum(e=>e.XP))+" matched XP");
                if(FieldGuide.Data.Recipes.TryGetValue(rows[0].Code,out r)){
                    LootAction("Recipe",false,()=>Materials(r,0));
                    var market=new Market(Crafts);
                    var choices=CraftBook.Choices(r,SavedList(r));
                    var cost=r.Cost==""?market.Cost(r,choices)*runs:null;
                    var value=market.Sale(r)*runs;
                    Detail("Est. cost   "+Cash(cost)+"     ·     Est. profit   "+Cash(value-cost),gold);
                    Section("Estimated materials used");
                    foreach(var part in Supply.List(r,runs,choices,null).Where(p=>p.Part.Chance>0)){
                        double amount=(double)part.Part.Quantity*runs*part.Part.Chance*(part.Part.Durability>0?part.Part.Durability:1);
                        Detail(PartName(part)+"   ×"+CoinText(amount));
                    }
                    Detail("Uses current prices, saved choices and recipe probabilities. No inventory or balance is deducted.");
                }
                Section("Logged uses");
                ToolList(rows,e=>Detail(Joined(EventTime(e.At),LocationName(e.Area),e.Count==1?"First craft":"",e.XP>0?Num(e.XP)+" XP":"XP unknown")));
            });
        }
        string FavorGain(string key){
            long change=HistoryRows("Favor",true).Where(e=>e.Key==key).Sum(e=>e.Amount);
            return change==0?"":ChangeLabel(change)+" this session";
        }
        void JournalChanges(){
            bool session=true;
            Navigate("Quest & favor changes",()=>{
                if(!HasPlayer())return;
                LootAction(session?"Session":"All time",true,()=>{session=!session;tool.Index=0;DrawTool();});
                LootAction("To Do",false,TodoPage);
                WindowCheck("Notify me of new NPC services",ActivityOptions.Unlocks,b=>ActivityOptions.Unlocks=b);
                var rows=(session?ActivityLog.Since(ActivityStart):ActivityLog.Rows.AsEnumerable().Reverse()).Where(e=>
                    (e.Kind=="Accepted" || e.Kind=="Completed" || e.Kind=="Favor") && (MatchesTool(e.Name) || MatchesTool(e.Kind))).ToList();
                ToolList(rows,e=>LootRow(e.Name,e.Kind=="Favor"?ChangeLabel(e.Amount)+" favor":e.Kind,
                    Joined(EventTime(e.At),e.Description),()=>{
                        var q=Journey.Quest(e.Key);
                        if(q!=null)QuestPage(q);
                        else if(e.Kind=="Favor")FriendPage(e.Key);
                    }),"No matching quest or favor events. Enable detailed logging to see live changes.");
                Foot("The last character report supplies ranks. New log entries update favor, quests and pinned tasks.");
            },"Quest, NPC or event");
        }
        static string MoneyName(string code){
            return code=="GOLD"?"Councils":US.TextInfo.ToTitleCase(code.ToLowerInvariant().Replace('_',' '));
        }
        List<Payment> Payments(bool session){
            long start=active.Sessions.Count==0?0:active.Sessions[0].Start;
            return HistoryRows("Money",session).Select(e=>new Payment{Kind=e.Name,Amount=e.Amount,At=e.At,Label=e.Description})
                .Concat(ActivityOptions.Sales.Where(s=>!session || s.At>=start)).OrderByDescending(x=>x.At).ToList();
        }
        void WalletPage(){
            string mode="Summary",currency="GOLD";bool session=true;
            Navigate("Wallet",()=>{
                if(!HasPlayer())return;
                var opt=ActivityOptions;
                Pick(mode,mode,new[]{"Summary","Balances","Transactions","Vendors","Stall sales"},v=>mode=v);
                if(mode!="Balances" && mode!="Vendors")LootAction(session?"Session":"All time",true,()=>{session=!session;tool.Index=0;DrawTool();});
                LootAction("Record",false,RecordPayment);
                var payments=Payments(session);
                if(mode=="Vendors"){
                    LootAction("Resets",false,()=>TimerPage("",false));
                    var vendors=MyJourney==null?new List<Contact>():MyJourney.People.Values.Where(n=>n.Spent>=0 || n.Remaining>=0).OrderByDescending(n=>n.Spent).ToList();
                    ToolList(vendors.Where(n=>MatchesTool(n.Name) || MatchesTool(n.Area)),n=>LootRow(n.Name,n.Spent<0?"":Num(n.Spent)+"c spent",
                        Joined(n.Area,n.Remaining<0?"Budget unknown":Num(n.Remaining)+"c left",n.Reset==default(DateTime)?"":ResetLabel(n)),()=>FriendPage(n.Key)),
                        "No vendor spending in the latest character report.");
                    Foot("Vendor totals cover the report’s reset period. Remaining funds require a reported budget.");return;
                }
                if(mode=="Summary" || mode=="Balances"){
                    if(mode=="Summary"){
                        long plus=payments.Where(e=>e.Amount>0).Sum(e=>e.Amount),minus=payments.Where(e=>e.Amount<0).Sum(e=>e.Amount);
                        LootHeading(ChangeLabel(plus+minus)+"c recorded",Num(plus)+"c in   ·   "+Num(-minus)+"c out");
                        Detail(Joined("Stolen  "+Num(-payments.Where(e=>e.Kind=="Stolen").Sum(e=>e.Amount))+"c",
                            "Recovered  "+Num(payments.Where(e=>e.Kind=="Recovered").Sum(e=>e.Amount))+"c"));
                    }
                    var groups=opt.Wallet.GroupBy(x=>x.Currency).OrderByDescending(g=>g.Key=="GOLD").ThenBy(g=>g.Key).ToList();
                    if(mode=="Balances" && groups.Count>0){
                        Pick(MoneyName(currency),MoneyName(currency),groups.Select(g=>MoneyName(g.Key)),s=>currency=groups.First(g=>MoneyName(g.Key)==s).Key);
                    }
                    var points=opt.Wallet.Where(p=>p.Currency==(mode=="Summary"?"GOLD":currency)).ToList();
                    if(points.Count>0){
                        var last=points.Last();
                        Section(MoneyName(last.Currency)+"    ·    "+Num(last.Amount));
                        Detail("Last report   "+EventTime(last.At));
                        var daily=points.GroupBy(p=>LootTime(p.At).Date).OrderBy(g=>g.Key).ToArray();
                        if(daily.Length>1){
                            var day=daily.Last().Key.AddDays(-13);
                            Graph("Reported closing balances",Enumerable.Range(0,14).Select(i=>{
                                var point=daily.LastOrDefault(g=>g.Key<=day.AddDays(i));return point==null?0:Math.Max(0,(double)point.Last().Amount);
                            }).ToArray(),green,day,86400);
                            Detail("Days between reports carry forward the last balance.");
                        }
                    }else Detail("Export a character report to start balance history.");
                    if(mode=="Balances"){
                        ToolList(points.AsEnumerable().Reverse(),p=>Detail(Joined(EventTime(p.At),Num(p.Amount))));
                    }else if(groups.Count>0 && Fold("Other currencies",groups.Count-1,false))
                        foreach(var g in groups.Where(g=>g.Key!="GOLD"))Detail(MoneyName(g.Key)+"   ·   "+Num(g.Last().Amount));
                }
                if(mode!="Balances"){
                    bool stall=mode=="Stall sales";
                    IEnumerable<Payment> shown=payments;
                    if(stall){
                        long start=session && active.Sessions.Count>0?active.Sessions[0].Start:0;
                        shown=shown.Concat(HistoryRows("Stall",false).Where(e=>e.At>=start)
                            .Select(e=>new Payment{Kind="Stall",Label=e.Name+" ×"+Num(e.Count),At=e.At,Amount=e.Amount})).OrderByDescending(x=>x.At);
                        Detail("Open your Shop Logs in game to import sales. Gross sales are separate from wallet receipts.");
                    }
                    var rows=shown.Where(x=>(!stall || x.Kind=="Stall") && (MatchesTool(x.Label) || MatchesTool(x.Kind))).ToList();
                    if(stall)Detail(Num(rows.Sum(x=>x.Amount))+"c in stall sales",gold);
                    Section(mode=="Summary"?"Recent transactions":mode);
                    ToolList(mode=="Summary"?rows.Take(4):rows,x=>{
                        bool manual=opt.Sales.Contains(x);
                        string desc=Joined(EventTime(x.At),x.Label,manual?"Manual":"");
                        if(manual)LootRow(x.Kind,ChangeLabel(x.Amount)+"c",desc,()=>PaymentDetails(x));
                        else Detail(Joined(desc,x.Kind,ChangeLabel(x.Amount)+"c"),x.Amount>0?green:loss);
                    },"No matching transactions. Use Record for a sale the log missed.");
                }
                Foot("Only explicit council transactions and your entries count toward net. Balance snapshots are separate.");
            },"Item, vendor or transaction");
        }
        void PaymentDetails(Payment x){
            Navigate("Recorded sale",()=>{
                LootHeading(Joined(x.Kind,x.Label),Joined(EventTime(x.At),ChangeLabel(x.Amount)+"c"));
                LootAction("Remove entry",false,()=>{ActivityOptions.Sales.Remove(x);Remember();ToolBack();});
            });
        }
        TextBox EntryBox(string value,int max=80){
            var box=new TextBox{Text=value,MaxLength=max,Padding=new Thickness(6,4,6,4),Margin=new Thickness(0,3,0,6)};
            LootRows.Children.Add(box);return box;
        }
        void RecordPayment(){
            string kind="Stall",label="";
            Navigate("Record transaction",()=>{
                Pick(kind,kind,new[]{"Stall","Vendor","Earned","Spent"},v=>kind=v);
                Detail("Item or vendor name");
                var box=EntryBox(label);box.TextChanged+=delegate{label=box.Text;};
                ToolNumber("Councils",1,1,999999999,n=>{
                    if(String.IsNullOrWhiteSpace(label)){Foot("Enter an item or vendor name.");return;}
                    ActivityOptions.Sales.Add(new Payment{At=SecondsAt(DateTime.Now),Label=label.Trim(),Kind=kind,Amount=kind=="Spent"?-n:n});
                    Remember();ToolBack();
                },"Save");
                Foot("Use for transactions missing from the log. Enter the total received or spent.");
            });
        }
    }
}
