using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        LootArchive archive;
        int journalRevision=-1,lootTab,lootPage,lootOrder;
        string lootArea,lootMob,filterChoice,lootTitle,lootFlags,lootSearch="",mobSearch="";
        DateTime? lootDate;
        long lootSession;
        int lootType;
        bool fromSession,otherSources,compareAreas,catalogOpen,changingLoot,goalEditing;
        bool savedView,readingGear;
        GearReport savedReport;
        SavedGear savedCopy;
        string gearMessage;
        int gearRequest;
        readonly string[] lootTabs={"LootMobs","LootItems","LootRates","LootGoals"};
        readonly string[] lootSortLabels={"Value / hr","Value / kill","XP / hr","Total value"};
        string lootQuery="";
        bool filtersOpen;
        StackPanel LootRows {get{return F<StackPanel>(page==10?"ToolRows":"LootRows");}}
        StackPanel LootSummary {get{return F<StackPanel>(page==10?"ToolSummary":"LootSummary");}}
        WrapPanel LootActions {get{return F<WrapPanel>(page==10?"ToolActions":"LootActions");}}
        static DateTime LootTime(long t){return new DateTime(t*TimeSpan.TicksPerSecond);}
        void SetupLoot(){
            On("SessionLoot",()=>{if(displayedLogin!=null)OpenLoot(null,displayedLogin);});
            for(int i=0;i<lootTabs.Length;i++){
                int tab=i;On(lootTabs[i],()=>LootHome(tab));
            }
            foreach(string id in new[]{"LootArea","LootDate","LootSession"}){
                On(id,()=>{
                    if(filterChoice==null)lootSearch=Box("LootQuery").Text;
                    filterChoice=filterChoice==id?null:id;
                    SetLootQuery(filterChoice==null?lootSearch:"");
                });
            }
            On("LootClear",()=>{SetLootQuery("");Box("LootQuery").Focus();});
            On("ShowLootFilters",()=>{
                filtersOpen=!filtersOpen;
                if(filterChoice!=null){filterChoice=null;SetLootQuery(lootSearch);}
                else DrawLoot(false);
            });
            On("ResetLootFilters",()=>{
                lootArea=null;lootDate=null;lootSession=0;lootPage=0;
                if(filterChoice!=null){filterChoice=null;SetLootQuery(lootSearch);}
                else DrawLoot(true);
            });
            Box("LootQuery").TextChanged+=delegate{
                if(page==9 && !changingLoot){lootPage=0;DrawLoot(true);}
            };
            F<CheckBox>("TargetLoot").Click+=delegate{
                prefs.TargetLoot=F<CheckBox>("TargetLoot").IsChecked==true;floatKey=null;Remember();
            };
        }
        void ResetLoot(){
            ClearSavedView();
            journalRevision=-1;goalRevision=-1;filtersOpen=false;
            fromSession=otherSources=catalogOpen=goalEditing=false;
            lootTab=lootType=lootPage=0;lootSession=0;lootDate=null;
            lootArea=lootMob=filterChoice=null;lootSearch=mobSearch="";
            changingLoot=true;Box("LootQuery").Clear();changingLoot=false;
            if(page==9)DrawLoot(true);
        }
        void OpenLoot(string mob=null,LoginSummary session=null,int tab=0){
            if(locked || confirmingExit)return;
            ResetLoot();fromSession=session!=null;
            if(session!=null){lootSession=session.AfterId;lootTab=1;filtersOpen=true;}
            else if(mob==null)ResumeJournal(tab);
            lootMob=mob;
            Tx("Subtitle").Text="Loot journal";Panel(9);DrawLoot(true);
            JournalView view;
            if(mob==null && session==null && journalViews.TryGetValue(tab,out view))
                F<ScrollViewer>("LootScroll").ScrollToVerticalOffset(view.Scroll);
        }
        void LootHome(int tab){
            ClearSavedView();
            lootTab=tab;lootMob=filterChoice=null;lootType=0;catalogOpen=goalEditing=false;
            if(tab>=2)otherSources=false;
            SetLootQuery("");
        }
        void SetLootQuery(string query){
            changingLoot=true;Box("LootQuery").Text=query;changingLoot=false;
            lootPage=0;DrawLoot(true);
        }
        bool LootBack(){
            if(filterChoice!=null){filterChoice=null;SetLootQuery(lootSearch);return true;}
            if(goalEditing){goalEditing=false;DrawLoot(true);return true;}
            if(lootType!=0){lootType=0;savedCopy=null;DrawLoot(true);return true;}
            if(savedView){otherSources=false;LootHome(1);return true;}
            if(catalogOpen){LootHome(3);return true;}
            if(lootMob!=null){lootMob=null;SetLootQuery(mobSearch);return true;}
            if(fromSession){
                Tx("Subtitle").Text="Session";Panel(6);fromSession=false;ShowSession();return true;
            }
            return false;
        }
        void ShowMobLoot(string name){
            mobSearch=Box("LootQuery").Text;lootMob=name;SetLootQuery("");
        }
        void ShowLootItem(int id,string name,string flags){
            lootType=id;lootTitle=name;lootFlags=flags;lootPage=0;DrawLoot(true);
        }
        bool LootMatch(string text){
            return text.IndexOf(lootQuery,StringComparison.OrdinalIgnoreCase)>=0;
        }
        void LootAction(string label,bool selected,Action action){
            LootActions.Children.Add(Chip(label,selected,action));
        }
        void LootMessage(string text,Brush color=null){
            var label=LootLine(text,12.5,color??HintInk);label.Margin=new Thickness(0,2,0,7);LootSummary.Children.Add(label);
        }
        void LootHeading(string text,string sub,int icon=0){
            var body=new StackPanel();
            body.Children.Add(LootLine(text,15,gold,true));
            if(sub!=""){var note=LootLine(sub,12.5,Surface("SoftInk"));note.Margin=new Thickness(0,3,0,0);body.Children.Add(note);}
            var heading=new DockPanel();
            if(icon>0)heading.Children.Add(ItemArt(LootItem.Find(icon),38));
            heading.Children.Add(body);
            LootSummary.Children.Add(new Border{Child=heading,CornerRadius=new CornerRadius(5),Background=Surface("FieldBrush"),
                Padding=new Thickness(10,8,10,8),Margin=new Thickness(0,0,0,7)});
        }
        Button LootRow(string title,string value,string info,Action action,int type=0,string flags="",SavedGear gear=null){
            var row=new DockPanel();
            if(type!=0)row.Children.Add(ItemArt(LootItem.Find(type),34));
            var body=new StackPanel();
            var line=new DockPanel();
            if(value!=""){
                var label=CardLabel(value,13,gold,true);label.Margin=new Thickness(7,0,0,0);
                DockPanel.SetDock(label,Dock.Right);line.Children.Add(label);
            }
            line.Children.Add(CardLabel(title,13.5,Surface("TextInk"),true));body.Children.Add(line);
            if(info!=""){var sub=LootLine(info,12,HintInk);sub.Margin=new Thickness(0,2,0,0);body.Children.Add(sub);}
            row.Children.Add(body);
            var btn=new Button{Style=(Style)win.FindResource("DropChoice"),Content=row,Background=Surface("CardBrush"),
                Padding=new Thickness(9,7,7,7),Margin=new Thickness(0,0,2,3),Tag="›"};
            if(type!=0)ItemTip(btn,type,title,flags,gear);
            btn.Click+=delegate{action();};LootRows.Children.Add(btn);return btn;
        }
        void PageLoot<T>(IEnumerable<T> items,Action<T> show,string empty){
            const int size=32;
            var list=items.ToList();
            if(list.Count==0){LootMessage(empty);return;}
            lootPage=Math.Min(lootPage,(list.Count-1)/size);
            foreach(var x in list.Skip(size*lootPage).Take(size))show(x);
            if(list.Count<=size)return;
            var pager=new WrapPanel{HorizontalAlignment=HorizontalAlignment.Center};
            if(lootPage>0)pager.Children.Add(Chip("‹  Previous",false,()=>{lootPage--;DrawLoot(true);}));
            pager.Children.Add(CardLabel("  "+(lootPage+1)+" / "+((list.Count+size-1)/size)+"   ",12,HintInk,true));
            if((lootPage+1)*size<list.Count)pager.Children.Add(Chip("Next  ›",false,()=>{lootPage++;DrawLoot(true);}));
            LootRows.Children.Add(pager);
        }
        void LootFilterButton(string id,string label,bool set){
            var button=Btn(id);
            var text=CardLabel(label,12,set || id==filterChoice?gold:HintInk,set);
            text.MaxWidth=Math.Max(33,(ContentWidth-(El("ResetLootFilters").Visibility==Visibility.Visible?112:64))/3-28);button.Content=text;button.ToolTip=label;
            button.Background=Surface(set?"ButtonBrush":"FieldBrush");
        }
        string LootSessionName(long id,long start){
            var run=active.Sessions.FirstOrDefault(x=>x.AfterId==id);
            if(run!=null && !String.IsNullOrEmpty(run.Name))return run.Name;
            if(run!=null)start=run.Start;
            return start<=0?"Session":LootTime(start).ToString("MMM d HH:mm",US);
        }
        void ChooseLootFilter(Action choice){
            choice();filterChoice=null;SetLootQuery(lootSearch);
        }
        void LootOptions(List<LootEvent> entries){
            if(filterChoice=="LootSort"){
                LootMessage("Rank by");
                for(int i=0;i<lootSortLabels.Length;i++){
                    int index=i;
                    LootRow(lootSortLabels[i],i==lootOrder?"✓":"","",()=>ChooseLootFilter(()=>lootOrder=index));
                }
                return;
            }
            bool area=filterChoice=="LootArea",date=filterChoice=="LootDate";
            string all=area?"All areas":date?"All dates":"All sessions";
            LootRow(all,"","",()=>ChooseLootFilter(()=>{
                if(area)lootArea=null;else if(date)lootDate=null;else lootSession=0;
            }));
            if(area)PageLoot(entries.Select(x=>x.Area).Distinct().Where(LootMatch).OrderBy(x=>x),
                a=>LootRow(a,"","",()=>ChooseLootFilter(()=>lootArea=a)),"No matching areas.");
            else if(date)PageLoot(entries.Select(x=>x.Date.Date).Distinct().OrderByDescending(x=>x)
                .Where(d=>LootMatch(d.ToString("MMM d, yyyy",US))),d=>LootRow(d.ToString("MMM d, yyyy",US),"","",
                    ()=>ChooseLootFilter(()=>lootDate=d)),"No matching dates.");
            else{
                var sessions=entries.GroupBy(x=>x.Session).ToDictionary(g=>g.Key,g=>g.First().Start);
                foreach(var run in active.Sessions)sessions[run.AfterId]=run.Start;
                PageLoot(sessions.OrderByDescending(x=>x.Key).Where(x=>LootMatch(LootSessionName(x.Key,x.Value))),
                    x=>LootRow(LootSessionName(x.Key,x.Value),"",LootTime(x.Value).ToString("ddd, MMM d yyyy  ·  HH:mm:ss",US),
                        ()=>ChooseLootFilter(()=>lootSession=x.Key)),"No matching sessions.");
            }
        }
        void DrawLoot(bool top){
            if(page!=9)return;
            if(top){F<ScrollViewer>("Secondary").ScrollToTop();F<ScrollViewer>("LootScroll").ScrollToTop();}
            Tx("Subtitle").Text=destinations[lootTab==3?"wishlist":lootTab==2?"rates":"loot"].Label;
            LootRows.Children.Clear();LootSummary.Children.Clear();LootActions.Children.Clear();
            Tx("LootNote").Text="";
            bool detail=lootType!=0 && filterChoice==null,goals=lootTab==3;
            lootQuery=Box("LootQuery").Text.Trim();
            Vis("LootClear",lootQuery!="");
            int selected=(lootArea!=null?1:0)+(lootDate!=null?1:0)+(lootSession!=0?1:0);
            bool canFilter=!goals && !goalEditing && !savedView && filterChoice!="LootSort";
            Vis("ShowLootFilters",canFilter);
            Btn("ShowLootFilters").Content="Filters"+(selected>0?" ("+selected+")":"")+(filtersOpen?"  ▴":"  ▾");
            Btn("ShowLootFilters").Background=Surface(filtersOpen || selected>0?"ButtonBrush":"FieldBrush");
            Btn("ShowLootFilters").Foreground=selected>0?gold:Surface("TextInk");
            Vis("ResetLootFilters",selected>0);
            Vis("LootFilters",canFilter && (filtersOpen || detail));
            Vis("LootSearch",!detail && (!goals || catalogOpen) && filterChoice!="LootSort");
            Vis("LootHint",Box("LootQuery").Text.Length==0);
            bool itemList=lootMob!=null || lootTab==1;
            Tx("LootHint").Text=savedView?"Search saved gear…":filterChoice!=null?"Search options…":goals?"Find an item by name…":itemList?"Search collected items…":
                lootTab==2 && compareAreas?"Search areas…":otherSources?"Search sources…":"Search mobs…";
            for(int i=0;i<4;i++)ChooseButton(lootTabs[i],i==lootTab);
            Btn("Back").ToolTip=detail || filterChoice!=null || catalogOpen || lootMob!=null || savedView?"Back":fromSession?"Back to session":ReturnLabel;
            if(active==null){
                Vis("LootFilters",false);Vis("LootSearch",false);LootMessage("Waiting for a character login in ChatLogs.");return;
            }
            var entries=active.Loot.Entries;
            if(archive!=null && archive.Failed)LootMessage("Couldn’t read or save part of the local loot archive. Live logging continues.",loss);
            journalRevision=feed.Data.LootRevision;
            if(savedView){DrawSavedGear();return;}
            LootFilterButton("LootArea",lootArea??"All areas",lootArea!=null);
            LootFilterButton("LootDate",lootDate.HasValue?lootDate.Value.ToString("MMM d",US):"All dates",lootDate.HasValue);
            var marker=lootSession==0?null:entries.FirstOrDefault(x=>x.Session==lootSession);
            LootFilterButton("LootSession",lootSession==0?(ContentWidth<370?"Sessions":"All sessions"):LootSessionName(lootSession,marker==null?0:marker.Start),lootSession!=0);
            if(filterChoice!=null){LootOptions(entries);return;}
            if(goals && !detail){DrawWishlist();return;}
            var rows=goals?entries.Where(x=>x.Verified).ToList():active.Loot.Select(lootSession,lootArea,lootDate,!otherSources).ToList();
            if(lootMob!=null)rows=rows.Where(x=>x.Mob==lootMob).ToList();
            if(detail){DrawItemSources(rows);return;}
            if(lootTab==2 && lootMob==null){CompareLoot(rows);return;}
            if(lootMob==null){
                LootAction("Mob loot",!otherSources,()=>{otherSources=false;SetLootQuery("");});
                LootAction("Other sources",otherSources,()=>{otherSources=true;SetLootQuery("");});
                if(lootTab==1)LootAction("Saved gear",false,ReadSavedGear);
            }else LootAction(lootTab==2?"‹  Compare":otherSources?"‹  Sources":"‹  Mobs",false,()=>LootBack());
            var total=new LootStats(rows,0,LootMarket);
            var amounts=Num(total.Units)+" items   ·   ≈ "+CoinText(total.Coins)+" councils";
            string counts=otherSources?Num(rows.Count)+" named pickups":Num(total.Looted)+" looted   /   "+Num(total.Kills)+" kills";
            LootHeading(lootMob??counts,(lootMob==null?"":counts+"\n")+amounts);
            Tx("LootNote").Text=otherSources?"Named receipts without a matching kill, including containers. Excluded from mob rates and goals.":
                "Collected loot only. Hover over an item for details. " +LootPriceNote;
            if(total.Units==0){
                LootMessage(otherSources?"No other named pickups here.":"No matched pickups here. Enable detailed item receipts and combat logging in Project Gorgon. Detailed receipts may require VIP.");
                return;
            }
            if(itemList){
                var items=rows.Where(x=>x.Pickup).GroupBy(x=>x.Type)
                    .Where(g=>g.Any(x=>LootMatch(x.Name)) || LootMatch(BaseName(g.Key)))
                    .OrderByDescending(g=>g.Sum(x=>(long)x.Quantity)).ThenBy(g=>g.Last().Name);
                PageLoot(items,g=>{
                    var x=g.Last();long count=g.Sum(a=>(long)a.Quantity);
                    int sources=g.Select(a=>a.Mob).Distinct().Count();
                    string sub=lootMob!=null && !otherSources?Frequency(g.Select(a=>a.Source).Distinct().Count(),total.Looted,count):
                        Num(sources)+(otherSources?" source":" mob")+(sources==1?"":"s")+"   ·   ≈ "+CoinText(g.Sum(a=>a.Worth(LootMarket)))+" councils";
                    LootRow(x.Name,"×"+Num(count),sub,()=>ShowLootItem(x.Type,x.Name,x.Flags),x.Type,x.Flags);
                },"No matching items.");
                if(lootMob!=null && !otherSources)Tx("LootNote").Text="Frequency and average quantity use looted mobs only. Items left behind aren’t logged.";
            }else{
                var groups=rows.Where(x=>x.Pickup && LootMatch(x.Mob)).GroupBy(x=>x.Mob)
                    .Select(g=>new{Name=g.Key,Stats=new LootStats(g,0,LootMarket),Count=g.Count(),Items=g.Select(x=>x.Type).Distinct().Count()})
                    .OrderByDescending(x=>x.Stats.Units).ThenBy(x=>x.Name);
                PageLoot(groups,x=>{
                    string count=otherSources?Num(x.Count)+" pickups":Num(x.Stats.Looted)+" looted";
                    LootRow(x.Name,Num(x.Stats.Units)+" items",count+"   ·   "+x.Items+" types   ·   ≈ "+CoinText(x.Stats.Coins)+" councils",()=>ShowMobLoot(x.Name));
                },"No matching sources.");
            }
        }
        static string BaseName(int type){
            var x=LootItem.Find(type);return x==null?"":x.Name;
        }
        static string Frequency(int times,int total,long units){
            return total==0?"No looted mobs":Num(times)+" / "+Num(total)+" looted  ("+(100.0*times/total).ToString("0.#",US)+"%)   ·   "+
                ((double)units/total).ToString("0.##",US)+" avg   ·   "+LootStats.Evidence(total);
        }
        void DrawItemSources(List<LootEvent> rows){
            LootAction("‹  Back",false,()=>LootBack());
            var goal=MyGoals().FirstOrDefault(g=>g.Type==lootType);
            if(!goalEditing)LootAction(goal==null?"＋  Set goal":"Edit goal",true,()=>{goalEditing=true;DrawLoot(true);});
            if(goalEditing){EditLootGoal(goal);return;}
            var card=ItemCard(lootType,lootTitle,lootFlags,Math.Min(488,ContentWidth-48));
            card.Margin=new Thickness(0,0,0,6);LootSummary.Children.Add(card);
            var picks=rows.Where(x=>x.Type==lootType).ToList();
            if(picks.Count==0){LootMessage("No pickups in this selection.");return;}
            var sources=new HashSet<string>(picks.Select(x=>x.Mob));
            var last=picks.Last();
            LootMessage(Num(picks.Sum(x=>(long)x.Quantity))+" collected   ·   Last on "+last.Date.ToString("MMM d, HH:mm",US)+"\n"+last.Mob+"  ·  "+last.Area,gold);
            var variants=picks.GroupBy(x=>new{x.Name,x.Flags}).ToList();
            if(variants.Count>1){
                LootMessage("Includes "+variants.Count+" variants of the same base item. Hover to inspect each one.");
                foreach(var v in variants){
                    var x=v.Last();LootRow(x.Name,"×"+Num(v.Sum(a=>(long)a.Quantity)),x.Flags,
                        ()=>ShowLootItem(x.Type,x.Name,x.Flags),x.Type,x.Flags);
                }
            }
            var matches=rows.Where(x=>sources.Contains(x.Mob)).GroupBy(x=>x.Mob)
                .Select(g=>new{Name=g.Key,Stats=new LootStats(g,lootType)}).OrderByDescending(x=>x.Stats.Units);
            foreach(var m in matches){
                var s=m.Stats;
                string stats=otherSources?"Named pickups":Frequency(s.Found,s.Looted,s.Units)+"\n"+
                    StreakText(s);
                LootRow(m.Name,"×"+Num(s.Units),stats,()=>{
                    lootTab=0;lootType=0;catalogOpen=false;ShowMobLoot(m.Name);
                });
            }
            Tx("LootNote").Text=otherSources?"This source has no verified kill.":"Frequency and average quantity use looted mobs. Dry streaks count recorded kills of that mob, including unlooted kills.";
        }
        void ClearSavedView(){
            gearRequest++;savedView=readingGear=false;savedReport=null;savedCopy=null;
        }
        async void ReadSavedGear(){
            if(active==null || feed==null || readingGear)return;
            var owner=active;string folder=feed.Folder;int request=++gearRequest;
            savedReport=null;savedCopy=null;savedView=readingGear=true;gearMessage="Reading the latest storage report…";
            SetLootQuery("");
            GearReport loaded=null;string issue=null;
            try{
                loaded=await System.Threading.Tasks.Task.Run(()=>GearReport.Latest(folder,owner));
            }catch(Exception){
                issue="Couldn’t read the latest storage report. Try exporting it again.";
            }
            if(request!=gearRequest || active!=owner || closed)return;
            readingGear=false;savedReport=loaded;
            gearMessage=issue??"No storage report for this character. Export an item report as JSON from the game’s VIP panel, then refresh.";
            DrawLoot(true);
        }
        void DrawSavedGear(){
            if(savedCopy!=null){
                LootAction("‹  Saved gear",false,()=>LootBack());
                var card=ItemCard(savedCopy.TypeID,savedCopy.Name,"",Math.Min(488,ContentWidth-48),savedCopy);
                LootSummary.Children.Add(card);
                Tx("LootNote").Text="This copy comes from your storage export. It may have changed since then.";
                return;
            }
            LootAction("Mob loot",false,()=>{otherSources=false;LootHome(1);});
            LootAction("Other sources",false,()=>{otherSources=true;LootHome(1);});
            LootAction("Saved gear",true,ReadSavedGear);
            if(savedReport==null){
                LootMessage(gearMessage);
                if(!readingGear)LootAction("Refresh",false,ReadSavedGear);
                return;
            }
            var title=new DockPanel{Margin=new Thickness(0,0,2,6)};
            var refresh=Chip("Refresh",false,ReadSavedGear);
            DockPanel.SetDock(refresh,Dock.Right);title.Children.Add(refresh);
            title.Children.Add(LootLine("Exported "+savedReport.At.ToString("MMM d, yyyy  HH:mm",US),12,HintInk));
            LootSummary.Children.Add(title);
            PageLoot(savedReport.Items.Where(x=>LootMatch(x.Name) || LootMatch(BaseName(x.TypeID)) ||
                LootMatch(x.Rarity??"") || LootMatch(x.Slot??"")).OrderByDescending(x=>x.Level).ThenBy(x=>x.Name),x=>{
                string label=ItemCategory(LootItem.Find(x.TypeID),x);
                LootRow(x.Name,"",label,()=>{
                    savedCopy=x;lootType=x.TypeID;DrawLoot(true);
                },x.TypeID,"",x);
            },"No matching equipment in this report.");
            Tx("LootNote").Text="Hover to inspect a saved copy. Click to keep it open. Saved gear is separate from your pickup history.";
        }
        void CompareLoot(List<LootEvent> rows){
            LootAction("Mobs",!compareAreas,()=>{compareAreas=false;SetLootQuery("");});
            LootAction("Areas",compareAreas,()=>{compareAreas=true;SetLootQuery("");});
            LootAction(Crafts.LootPrices?"My prices":"Base prices",Crafts.LootPrices,ToggleLootPrices);
            LootAction(lootSortLabels[lootOrder]+"  ▾",true,()=>{
                lootSearch=Box("LootQuery").Text;filterChoice="LootSort";DrawLoot(true);
            });
            var total=new LootStats(rows,0,LootMarket);
            LootHeading("≈ "+CoinText(total.Coins)+" councils   ·   "+Num(total.Kills)+" kills",
                PaceLabel(total.PerHour,total.Seconds)+" councils/hr   ·   "+PaceLabel(total.XPPerHour,total.Seconds)+" XP/hr");
            var groups=rows.GroupBy(x=>compareAreas?x.Area:x.Mob).Where(g=>LootMatch(g.Key))
                .Select(g=>new{Name=g.Key,Stats=new LootStats(g,0,LootMarket)})
                .OrderByDescending(x=>lootOrder==0?x.Stats.PerHour:lootOrder==1?x.Stats.PerKill:lootOrder==2?x.Stats.XPPerHour:x.Stats.Coins)
                .ThenByDescending(x=>x.Stats.Kills);
            PageLoot(groups,g=>{
                var s=g.Stats;
                string cost=CoinText(Math.Round(s.PerKill,2))+"/kill",rate=PaceLabel(s.PerHour,s.Seconds)+"/hr";
                string xp=PaceLabel(s.XPPerHour,s.Seconds)+" XP/hr",sum=CoinText(s.Coins)+" councils";
                string[] values={rate,cost,xp,sum};
                LootRow(g.Name,values[lootOrder],Num(s.Kills)+" kills   ·   "+String.Join("   ·   ",values.Where((v,i)=>i!=lootOrder)),()=>{
                    if(compareAreas){lootArea=g.Name;LootHome(0);}else ShowMobLoot(g.Name);
                });
            },"No recorded kills in this selection.");
            Tx("LootNote").Text="Rates use time between your kills in the area, skipping gaps over 5 min. XP includes matched skills. " +LootPriceNote;
        }
        static string PaceLabel(double n,long seconds){return seconds<=0?"—":n.ToString("N0",US);}
        IEnumerable<LootGoal> MyGoals(){
            return prefs.LootGoals.Where(x=>x!=null && active!=null && x.Player==active.Key && x.Amount>0);
        }
        void DrawWishlist(){
            if(catalogOpen){
                LootAction("‹  Wishlist",false,()=>LootHome(3));
                var catalog=LootItem.All.Where(x=>LootMatch(x.Name)).OrderBy(x=>x.Name,StringComparer.OrdinalIgnoreCase);
                PageLoot(catalog,x=>LootRow(x.Name,"#"+x.Id,x.Kind,()=>ShowLootItem(x.Id,x.Name,""),x.Id),"No catalog items match.");
                Tx("LootNote").Text="Project Gorgon v494   ·   Choose an item to see details and set a goal.";
                return;
            }
            LootAction("＋  Find item",true,()=>{catalogOpen=true;SetLootQuery("");Box("LootQuery").Focus();});
            LootAction(prefs.ShowLootGoals?"Hide overlay":"Show overlay",prefs.ShowLootGoals,()=>{
                prefs.ShowLootGoals=!prefs.ShowLootGoals;SaveWishlist();
            });
            var goals=MyGoals().ToList();
            if(goals.Count==0)LootMessage("Search the item catalog or open a collected item and choose Set goal. The overlay appears once you have a goal.");
            foreach(var g in goals){
                var progress=GoalProgress(g);
                LootRow(g.Name,Num(progress.Amount)+" / "+Num(g.Amount),progress.Label+(g.Notify?"   ·   Alerts on":""),
                    ()=>ShowLootItem(g.Type,g.Name,""),g.Type);
            }
            Tx("LootNote").Text="Goals count verified mob loot since you set them, across sessions. Kills since pickup include known sources of that item.";
        }
        sealed class GoalState {
            internal long Amount;
            internal string Label;
        }
        GoalState GoalProgress(LootGoal goal){
            var entries=active.Loot.Entries;
            var sources=new HashSet<string>(entries.Where(x=>x.Verified && x.Type==goal.Type).Select(x=>x.Mob));
            var stats=new LootStats(entries.Where(x=>x.Verified && sources.Contains(x.Mob)),goal.Type);
            long amount=active.Loot.Count(goal);
            return new GoalState{Amount=amount,Label=amount>=goal.Amount?"Goal reached":sources.Count==0?"Waiting for first pickup":Num(stats.Dry)+" kills since pickup"};
        }
        void EditLootGoal(LootGoal goal){
            LootHeading(lootTitle,goal==null?"Count future pickups from verified mobs.":"Collected since starting   "+Num(active.Loot.Count(goal)));
            var amount=new TextBox{Text=goal==null?"10":goal.Amount.ToString(),MaxLength=7,Margin=new Thickness(0,0,0,8)};
            var alerts=new CheckBox{Content="Notify me on pickup",IsChecked=goal!=null && goal.Notify,
                Foreground=Surface("TextInk"),Margin=new Thickness(0,4,0,9)};
            LootMessage("Target quantity");LootSummary.Children.Add(amount);LootSummary.Children.Add(alerts);
            var group=new WrapPanel();
            var error=LootLine("",12,loss);
            group.Children.Add(Chip("Save goal",true,()=>{
                int n;
                if(!int.TryParse(amount.Text,out n) || n<1){error.Text="Enter a positive whole number.";return;}
                if(goal==null){
                    goal=new LootGoal{Player=active.Key,Type=lootType,Name=BaseName(lootType),After=active.Loot.Last};
                    if(goal.Name=="")goal.Name=lootTitle;prefs.LootGoals.Add(goal);
                }
                goal.Amount=n;goal.Notify=alerts.IsChecked==true;SaveWishlist();
            }));
            if(goal!=null){
                group.Children.Add(Chip("Start over",false,()=>{goal.After=active.Loot.Last;SaveWishlist();}));
                group.Children.Add(Chip("Remove",false,()=>{
                    prefs.LootGoals.Remove(goal);
                    OfferUndo("Removed "+goal.Name,()=>{
                        if(prefs.LootGoals.Any(g=>g.Player==goal.Player && g.Type==goal.Type))return false;
                        prefs.LootGoals.Add(goal);return true;
                    });
                    SaveWishlist();
                }));
            }
            LootSummary.Children.Add(group);LootSummary.Children.Add(error);
        }
        void SaveWishlist(){
            InvalidateGoals();Remember();goalRevision=-1;LootHome(3);TickLoot();
        }
        void LootArrived(Character player,LootEvent item){
            FieldPickup(player,item);
            var goal=prefs.LootGoals.FirstOrDefault(x=>x!=null && x.Notify && x.Player==player.Key && x.Type==item.Type && item.Id>x.After);
            if(goal==null || !LiveNotice(player,item.At))return;
            long n=player.Loot.Count(goal);
            QueueNotice(n>=goal.Amount && n-item.Quantity<goal.Amount?"Loot goal reached":"Wishlist pickup",
                item.Name+"  ×"+Num(item.Quantity)+"   ·   "+Num(n)+" / "+Num(goal.Amount));
        }
        void TickLoot(){
            if(archive!=null)archive.Save(feed,false);
            if(page==9 && active!=null && feed!=null && journalRevision!=feed.Data.LootRevision &&
                !goalEditing && !savedView && filterChoice==null && !catalogOpen)DrawLoot(false);
            if(!testing)UpdateGoalWindow();
        }
    }
}
