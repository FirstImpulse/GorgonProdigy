using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        static byte[] Png(Visual visual,int w,int h) {
            var bitmap=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
            bitmap.Render(visual);
            var enc=new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(bitmap));
            using(var s=new MemoryStream()){enc.Save(s);return s.ToArray();}
        }
        void Icon(string dir) {
            using(var output=new BinaryWriter(File.Create(Path.Combine(dir,"Prodigy.ico")))){
                int[] sizes={16,24,32,48,64,128,256};
                output.Write((short)0);output.Write((short)1);output.Write((short)sizes.Length);
                var images=new System.Collections.Generic.List<byte[]>();
                int offset=6+sizes.Length*16;
                foreach(int sz in sizes){
                    var drawn=new DrawingVisual();
                    using(var dc=drawn.RenderOpen()){
                        dc.DrawRoundedRectangle(Ink("1B2230"),null,new Rect(0,0,sz,sz),sz*.21,sz*.21);
                        dc.DrawRectangle(new VisualBrush(El("Logo")),null,new Rect(sz*.125,sz*.08,sz*.75,sz*.84));
                    }
                    var png=Png(drawn,sz,sz);images.Add(png);
                    output.Write((byte)sz);output.Write((byte)sz);output.Write((short)0);
                    output.Write((short)1);output.Write((short)32);output.Write(png.Length);output.Write(offset);
                    offset+=png.Length;
                }
                foreach(byte[] bytes in images)output.Write(bytes);
            }
        }
        void Shot(string dir,string name) {
            var root=El("Frame");
            SaveUI(root,dir,name);
        }
        // Popups are separate windows. Lay out the same menu card offscreen for the samples.
        void MenuShot(string dir,string name,string button,bool categories=false){
            var target=Btn(button);
            var root=El("Frame");
            PrepareMenu(target,button.StartsWith("Filter"));
            if(categories)OpenCategories(true);
            var card=El("MenuCard");
            foreach(var view in new[]{root,card}){
                for(int j=0;j<3;j++){
                    view.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
                    view.Arrange(new Rect(view.DesiredSize));view.UpdateLayout();
                }
            }
            var offset=skillMenu.CustomPopupPlacementCallback(card.RenderSize,target.RenderSize,new Point())[0].Point;
            var origin=target.TranslatePoint(offset,root);
            var shot=new DrawingVisual();
            using(var dc=shot.RenderOpen()){
                foreach(var view in new[]{root,card}){
                    var bitmap=new RenderTargetBitmap((int)Math.Ceiling(view.ActualWidth),(int)Math.Ceiling(view.ActualHeight),96,96,PixelFormats.Pbgra32);
                    bitmap.Render(view);
                    dc.DrawImage(bitmap,new Rect(view==root?new Point():origin,new Size(bitmap.PixelWidth,bitmap.PixelHeight)));
                }
            }
            File.WriteAllBytes(Path.Combine(dir,name+".png"),Png(shot,(int)Math.Ceiling(root.ActualWidth),
                (int)Math.Ceiling(Math.Max(root.ActualHeight,origin.Y+card.ActualHeight))));
        }
        void SaveUI(FrameworkElement root,string dir,string name) {
            for(int j=0;j<3;j++) {
                root.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
                root.Arrange(new Rect(root.DesiredSize));root.UpdateLayout();
            }
            int w=(int)Math.Ceiling(root.DesiredSize.Width),h=(int)Math.Ceiling(root.DesiredSize.Height);
            File.WriteAllBytes(Path.Combine(dir,name+".png"),Png(root,w,h));
            Console.WriteLine(name+"  "+w+" x "+h);
        }
        public void Sample(string dir,bool real) {
            feed=new Reader(prefs);
            if(real)feed.Load();
            else {
                var data=feed.Data;
                var now=DateTime.Now;
                Func<int,string> stamp=offset=>now.AddMinutes(offset).ToString("yy-MM-dd HH:mm:ss",System.Globalization.CultureInfo.InvariantCulture);
                data.Parse("*** Logged In As Scout. Server Sample.",1,stamp(-40));
                var names=new[]{"Endurance","First Aid","Priest","Survival Instincts"};
                data.Player.Report=new Sheet{At=now,Player="Scout",Area="Serbule"};
                for(int j=0;j<names.Length;j++) {
                    data.Player.Report.Skills[names[j]]=new SheetSkill{Name=names[j],Level=new[]{113,110,110,108}[j]};
                    data.Player.RecordLevel(names[j],true,new[]{13,18,47,10}[j],stamp(-3));
                    long start=new long[]{141000,175001010,40000312,97000650}[j];
                    long gain=new long[]{1400,63100625,18000625,41020735}[j];
                    data.Parse("[Status] You earned "+start+" Prodigy XP in "+names[j]+".",data.Awards+2,stamp(-26));
                    data.Player.Skills[names[j]].Calibrate(prefs,start,data.Player.Skills[names[j]].Target);
                    data.Parse("[Status] You earned "+gain+" Prodigy XP in "+names[j]+".",data.Awards+2,stamp(-3));
                }
            }
            hotkey=true; Refresh();Shot(dir,"Preview");Icon(dir);
            if(!real){
                var hero=feed.Data.Player;
                hero.Report.Skills["Cow"]=new SheetSkill{Name="Cow",Level=108,BonusLevels=8,Capped=true};
                hero.TrackProdigy("Cow",prefs);
                Choose(2);Shot(dir,"Unlocked");
                hero.Report.Skills.Remove("Cow");hero.Skills.Remove("Cow");Choose(0);
                int rows=prefs.Rows;prefs.Rows=2;
                ListView.Sort(SkillOrder.Rate);ListView.ActiveOnly=true;Refresh();MenuShot(dir,"Sort","SortList");
                prefs.Field.ToolWidth=326;prefs.Width=326;ListView.Sort(SkillOrder.Gained);Refresh();Shot(dir,"SortNarrow");
                prefs.Field.ToolWidth=0;prefs.Width=422;Refresh();Shot(dir,"Filtered");
                prefs.Rows=rows;ListView.Reset();Refresh();
            }
            Compact();Shot(dir,"HudCompact");Compact();
            OpenOptions();ShowHotkeys(true);Shot(dir,"Hotkeys");ShowHotkeys(false);
            ApplyAppearance(false);Shot(dir,"ClassicSettings");prefs.GorgonTheme=false;Back();Shot(dir,"Classic");
            prefs.GorgonTheme=true;ApplyAppearance(true);Refresh();
            AskToClose();Shot(dir,"ExitPrompt");CancelExit();
            var example=ReleaseInfo.Parse(@"{'tag_name':'v1.26','draft':false,'prerelease':false,'assets':[{'name':'GorgonProdigy-v1.26.exe','state':'uploaded','size':530000,
                'digest':'sha256:HASH','browser_download_url':'https://github.com/FirstImpulse/GorgonProdigy/releases/download/v1.26/GorgonProdigy-v1.26.exe'}]}".Replace("HASH",new string('a',64)).Replace('\'','"'),ReleaseInfo.Installed);
            Tx("InstalledFile").Text=UpdateInstaller.VersionedName(ReleaseInfo.Installed);
            DisplayRelease(example);Shot(dir,"UpdateAvailable");
            var normalWidth=prefs.Width;prefs.Field.ToolWidth=326;prefs.Width=326;Refresh();Shot(dir,"UpdateNarrow");prefs.Field.ToolWidth=0;prefs.Width=normalWidth;Refresh();
            OpenOptions();SettingsTab("Updates");Shot(dir,"UpdateSettings");Back();
            DisplayRelease(ReleaseInfo.Parse("{\"tag_name\":\"v1.11\",\"draft\":false,\"prerelease\":false}",ReleaseInfo.Installed));
            SessionSamples(dir,real);
            EnsureCombat();
            var clock=new CombatClock();
            long t=DateTime.Now.Ticks/TimeSpan.TicksPerSecond;
            clock.Use(CombatAbility.FromId("CorruptHate11"),t-56,true);
            clock.Use(CombatAbility.FromId("RippleOfAmnesia6"),t-52,true);
            clock.Use(CombatAbility.FromId("ToughenUp10"),t-31,true);
            clock.Use(CombatAbility.FromId("FirstAid7"),t-19,true);
            clock.Use(CombatAbility.FromId("CorruptHate11"),t-4,true);
            foreach(var s in new[]{"Priest","First Aid","Vampirism","Survival Instincts"})
                clock.Award(s,s=="Priest"?4623741:s=="First Aid"?1274853:2257209,t-3);
            DrawCombat(clock.Active(t),t,"");SaveUI(combatFrame,dir,"CombatXP");
            var basic=new CombatClock();
            basic.Award("Endurance",185,t-10);basic.Award("Fire Magic",365720,t-12);
            DrawCombat(basic.Active(t,true),t,"");SaveUI(combatFrame,dir,"RecentXP");
            DrawCombat(clock.Active(t+61),t+61,"Use a combat ability to start a timer");SaveUI(combatFrame,dir,"CombatIdle");
            if(mode==1){Compact();Shot(dir,"CompactPinned");Compact();}
            OpenTargets();Shot(dir,"TargetSetup");Back();
            OpenBuffs();Shot(dir,"BuffSetup");Back();
            bool saved=prefs.BuffEnabled;
            prefs.BuffEnabled=true;Vis("BuffPanel",true);
            var demo=new Effects();string time="26-12-05 17:01:00";
            demo.Read("[Combat] Scout: Psi Adrenaline Wave 4 on Scout!","Scout",time);
            demo.Read("[Combat] Scout: Unfetter 3 on Scout!","Scout",time);
            long instant=Skill.TimeCode(time)+7;
            DrawEffects(demo.Active(instant),instant,null);
            Shot(dir,"BuffTimers");
            ClearIcons();prefs.BuffEnabled=saved;Vis("BuffPanel",saved);
            EnsureCard();
            var book=active.Hunt;
            var estimate=book.Estimate("Ratkin Mugger");
            var latest=book.LastKill;
            if(estimate.Samples==0)estimate=new Prediction{Name="Forest Sentinel",Area="Meadow",Samples=6,
                Gains=new System.Collections.Generic.List<Reward>{new Reward("Priest",347117,true),new Reward("Endurance",125,true)}};
            if(latest==null)latest=new Kill{Enemy="Forest Sentinel",Gains=new System.Collections.Generic.List<Reward>{new Reward("Priest",371000,true),new Reward("Endurance",78,true)}};
            DrawCard(estimate,"SELECTED TARGET",null);SaveUI(floatFrame,dir,"TargetEstimate");
            DrawCard(null,"",latest);SaveUI(floatFrame,dir,"TargetAward");
            DrawCard(estimate,"SELECTED TARGET",latest);SaveUI(floatFrame,dir,"TargetXP");
            Choose(3);Shot(dir,"threshold");Choose(0);
            OpenSkill(active.Skills.Values.First(s=>s.Name=="Priest"));Shot(dir,"edit");Back();
            OpenOptions();Shot(dir,"settings");
            SettingsTab("Tracking");Shot(dir,"Tracking");SettingsTab("Logs");Shot(dir,"Logs");
            SettingsTab("Updates");Shot(dir,"Updates");Back();
            Compact();Shot(dir,"small");Compact();
            Choose(2);Shot(dir,"all");
            if(CanAdd()){OpenPicker();Shot(dir,"sheet");Back();}
            prefs.Field.ToolWidth=326;prefs.Width=326;Refresh();Shot(dir,"narrow");
            AskToClose();Shot(dir,"ExitNarrow");CancelExit();
            OpenOptions();F<Slider>("TargetAlpha").Value=65;F<Slider>("CombatAlpha").Value=80;Shot(dir,"OpacityNarrow");
            ShowHotkeys(true);Shot(dir,"KeysNarrow");ShowHotkeys(false);
            SettingsTab("Tracking");Shot(dir,"TrackingNarrow");Back();
            foreach(var sk in active.Select(0,4))sk.Pref.Pinned=true;
            Choose(1);Shot(dir,"pinned");
            prefs.Field.ToolWidth=0;prefs.Width=422;Choose(0);Refresh();
            if(!real){
                feed=new Reader(prefs);
                feed.Data.Parse("*** Logged In As Ranger. Server Sample.",1,DateTime.Now.ToString("yy-MM-dd HH:mm:ss",US));
                Refresh();Shot(dir,"Basic");
                OpenPicker();Shot(dir,"AddSkill");
                Box("FindSkill").Text="Archery";
                ((Button)F<UniformGrid>("SkillChoices").Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Box("ManualRegular").Text="103";Box("ManualRank").Text="7";Box("Balance").Text="42,150,000";
                Shot(dir,"BasicEdit");
                Back();OpenOptions();SettingsTab("Logs");
                Box("PathBox").Text=@"C:\Users\Player\AppData\LocalLow\Elder Game\Project Gorgon\ChatLogs";
                Shot(dir,"BasicLogs");Back();
                FarmSamples(dir);
                LootSamples(dir);
            }
        }
        void LootSamples(string dir){
            feed=new Reader(prefs);prefs.Field.ToolWidth=0;prefs.Width=422;prefs.Scale=100;
            var time=new DateTime(2026,12,1,15,30,0);
            long id=0;
            Action<string> log=line=>feed.Data.Parse(line,++id,time.ToString("yy-MM-dd HH:mm:ss",US));
            log("*** Logged In As Mira. Server Sample.");
            log("*** Entering Area: Serbule");
            string[] mobs={"Forest Sentinel","Marsh Spider","Meadow Hare","Ravenous Wolf","Hill Troll","River Drake"};
            int[] items={28107,1156,1425,44671,10002};
            for(int i=0;i<60;i++){
                if(i==20)log("*** Entering Area: Eltibule");
                string mob=mobs[i%6];
                time=time.AddSeconds(24);
                log("[Status] You earned 24,500 Prodigy XP in Priest.");
                log("[Combat] Mira: Smite on "+mob+" #"+(i+1)+"! Dmg: 10 health. (FATALITY!)");
                foreach(int type in items){
                    if(type==44671?i!=30:(i+type)%7>2)continue;
                    var x=LootItem.Find(type);
                    log("[JSON:AddItem] {\"Name\":\""+x.Name+"\",\"TypeId\":"+type+",\"Stack\":"+Math.Min(i%4+1,x.Stack)+
                        ",\"Flags\":[],\"FromName\":\""+mob+"\",\"FromEntityId\":"+(i+1)+"}");
                }
            }
            foreach(var view in feed.Data.Player.Views)view.Sessions[0].Finish(SecondsAt(time));
            Refresh();OpenLoot();Shot(dir,"Loot");
            ShowMobLoot(mobs[0]);Shot(dir,"MobLoot");
            var gear=LootItem.Find(44671);
            ShowLootItem(gear.Id,gear.Name,"");Shot(dir,"LootGear");
            var baseGear=ItemCard(gear.Id,gear.Name,"",488,null,true);baseGear.Width=488;SaveUI(baseGear,dir,"BaseGearTip");
            var material=ItemCard(28107,BaseName(28107),"",488,null,true);material.Width=488;SaveUI(material,dir,"ItemTip");
            var sample=new SavedGear{TypeID=41208,Name=BaseName(41208)+" of Loud Playing",
                Level=110,Rarity="Legendary",Slot="Legs",Durability=.20,CraftPoints=20,Value=2574,
                AttunedTo="Mira",Crafter="Mira",Exported=time,IsAugmented=true,
                TSysPowers=new[]{"BlastAbilityRange","ThunderousNoteBoost","BardBoostNature","EmbraceOfDespairDebuffDarkness",
                    "EnthrallBoostBlood","SongOfDiscordBoost"}.Select(s=>new GearPower{Power=s,Tier=s=="BlastAbilityRange"?13:22}).ToList()};
            var tooltip=ItemCard(sample.TypeID,sample.Name,"",488,sample,true);
            tooltip.Width=488;SaveUI(tooltip,dir,"GearTip");
            var scaled=new Border{Child=tooltip,LayoutTransform=new ScaleTransform(1.5,1.5)};
            SaveUI(scaled,dir,"GearLarge");scaled.Child=null;
            ((Action<bool>)tooltip.Tag)(true);SaveUI(tooltip,dir,"GearExpanded");
            SaveUI(ItemCard(sample.TypeID,sample.Name,"",279,sample),dir,"GearSmall");
            SaveUI(ItemCard(41208,BaseName(41208),"",488,null,true),dir,"LegTip");
            LootHome(1);Shot(dir,"LootItems");
            savedView=true;savedReport=new GearReport{At=time,Items=new System.Collections.Generic.List<SavedGear>{sample}};
            DrawLoot(true);Shot(dir,"SavedGear");
            savedCopy=sample;lootType=sample.TypeID;DrawLoot(true);Shot(dir,"GearDetail");
            LootHome(2);Shot(dir,"LootRates");
            foreach(int type in items.Take(2))prefs.LootGoals.Add(new LootGoal{Player=active.Key,Type=type,Name=BaseName(type),Amount=80,After=120});
            LootHome(3);Shot(dir,"LootWishlist");
            CreateGoalWindow();DrawGoalWindow();SaveUI(goalFrame,dir,"GoalOverlay");
            EnsureCard();DrawCard(active.Hunt.Estimate(mobs[0]),"SELECTED TARGET",null);SaveUI(floatFrame,dir,"TargetLoot");
            prefs.Field.ToolWidth=326;prefs.Width=326;Refresh();LootHome(0);ShowMobLoot(mobs[0]);Shot(dir,"MobLootNarrow");
            ShowLootItem(28107,BaseName(28107),"");Shot(dir,"LootDetailNarrow");
            prefs.Field.ToolWidth=0;prefs.Width=422;Panel(0);Refresh();Shot(dir,"Tracker20");OpenTools();Shot(dir,"Tools");
            prefs.Field.StarPages.AddRange(new[]{"journal","orders","inventory","recipes"});
            DrawTool();Shot(dir,"Favorites");prefs.Field.StarPages.Clear();DrawTool();
            for(int n=0;n<groups.Length;n++){
                section=groups[n];DrawTool();Shot(dir,"MenuGroup"+n);
            }
            section=null;DrawTool();EditShortcuts();Shot(dir,"MenuShortcuts");ToolBack();
            Box("ToolSearch").Text="timer";Shot(dir,"MenuSearch");Box("ToolSearch").Clear();
            Box("ToolSearch").Text="Butter";Shot(dir,"MenuCatalog");Box("ToolSearch").Clear();
            prefs.GorgonTheme=false;ApplyAppearance(false);DrawTool();Layout();
            El("ToolScroll").UpdateLayout();Shot(dir,"MenuClassic");
            prefs.GorgonTheme=true;ApplyAppearance(true);DrawTool();Layout();
            El("ToolScroll").UpdateLayout();
            var spare=new SavedGear{TypeID=41208,Name=BaseName(41208),Level=110,Rarity="Rare",Slot="Legs",Durability=.95,CraftPoints=15,StorageVault="Vault",Exported=time,
                TSysPowers=sample.TSysPowers.Take(2).ToList()};
            storage=new GearReport{At=time,Items=new System.Collections.Generic.List<SavedGear>{sample,spare}};
            storage.Owned[5010]=3;storage.Owned[5001]=1;
            Planner();Shot(dir,"Planner");PlanItem(28107);Shot(dir,"Estimate");
            Bestiary();Shot(dir,"Bestiary");Beast(mobs[0]);Shot(dir,"Beast");
            AreaDetail(active.Hunt.Area);Shot(dir,"Area");
            Trends();Shot(dir,"Trends");
            ItemSearch();Box("ToolSearch").Text="phlogiston";Shot(dir,"Items19");
            ItemDetails(28107);Shot(dir,"Item19");
            Materials(FieldGuide.Data.Recipes[1],5011);Shot(dir,"Materials");
            CompareGear(sample,spare);Shot(dir,"CompareGear");
            WindowsPage();Shot(dir,"Windows19");WindowSettings("Dashboard",10);Shot(dir,"DashboardOptions");
            NewRule(0,0);Shot(dir,"Rule");
            foreach(var pick in VerifiedRows.Where(x=>x.Pickup).Take(6))TickerLine.Push(pickups,pick,false,prefs.Field);
            foreach(string name in new[]{"Dashboard","Loot ticker","Area summary"}){
                var p=MakeField(name);ApplyFloatingStyle(p.Frame);
                if(name=="Dashboard")DrawDashboard(p);else if(name=="Loot ticker")DrawTicker(p);else DrawArea(p);
                p.Host.Content=null;SaveUI(p.Frame,dir,name.Replace(" ",""));
            }
            CraftSamples(dir,time);
            prefs.Field.ToolWidth=326;prefs.Width=326;OpenTools();Shot(dir,"ToolsNarrow");
            for(int n=0;n<groups.Length;n++){section=groups[n];DrawTool();Shot(dir,"MenuNarrow"+n);}
            section=null;DrawTool();EditShortcuts();Shot(dir,"ShortcutsNarrow");ToolBack();
        }
        void CraftSamples(string dir,DateTime now){
            active.Report=new Sheet{At=now,Player="Mira"};
            active.Report.Skills["Cooking"]=new SheetSkill{Name="Cooking",Level=48};
            var recipes=FieldGuide.Data.Recipes;
            foreach(var r in recipes.Values.Where(r=>r.Level<=44 && r.Id%5!=1))
                active.Report.RecipeCompletions[r.Key]=r.Id%6;
            active.Report.RecipeCompletions[recipes[1114].Key]=0;
            active.Report.RecipeCompletions[recipes[113].Key]=8;
            foreach(int n in new[]{113,1114,1054,1048,1188}){
                foreach(var part in recipes[n].Ingredients.Where(x=>x.Id!=0))storage.Owned[part.Id]=part.Quantity*4;
            }
            storage.Owned[5011]=3;storage.Owned[5307]=1;storage.Owned[5002]=6;
            Crafts.Stars.AddRange(new[]{113,1114,1054});Crafts.Skills.AddRange(new[]{"Cooking","Cheesemaking","Tailoring"});
            Crafts.Filter=new CraftFilter{Skill="Cooking",Sort=2};
            RecipeSearch();Box("ToolSearch").Text="soup";Shot(dir,"Recipes");
            var filter=(Button)LootActions.Children[0];filter.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Shot(dir,"RecipeFilter");
            Collection();Shot(dir,"Collection");
            foreach(int n in new[]{1114,113})prefs.Field.Shopping.Add(new ShoppingList{Player=active.Key,Recipe=n,Quantity=4});
            Crafts.Project=1114;
            var p=MakeField(CraftWindow);ApplyFloatingStyle(p.Frame);DrawCraft(p);p.Host.Content=null;SaveUI(p.Frame,dir,"CraftTracker");
            CombinedShopping();Shot(dir,"Combined");
            Materials(recipes[1114],0);Shot(dir,"CraftRecipe");
            IngredientTree(recipes[1114],4,CraftBook.Choices(recipes[1114],null));
            var toggle=LootRows.Children.OfType<DockPanel>().Last().Children.OfType<Button>().First();
            toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Shot(dir,"CraftTree");
            GuideSamples(dir,now);
            AdventureSamples(dir,now);
            ActivitySamples(dir);
            prefs.Field.ToolWidth=326;prefs.Width=326;OpenTools();RecipeSearch();Box("ToolSearch").Text="soup";Shot(dir,"RecipesNarrow");
            Materials(recipes[1114],0);Shot(dir,"RecipeNarrow");
        }
        void ActivitySamples(string dir){
            var now=DateTime.Now;long stamp=SecondsAt(now);long id=900000;
            var opts=ActivityOptions;
            for(int i=13;i>=0;i--){
                long at=stamp-i*86400-1200;
                ActivityLog.Record(new ActivityEntry{Id=id++,At=at,Kind="Wisdom",Area="Serbule",Name="Forest Sentinel",Amount=45+(i*11)%41});
                opts.Wallet.Add(new WalletPoint{At=at,Currency="GOLD",Amount=14025+(14-i)*315+i%3*670});
            }
            foreach(int n in new[]{1114,113,1054,1048,1188}){
                var r=FieldGuide.Data.Recipes[n];
                ActivityLog.Record(new ActivityEntry{Id=id++,At=stamp-750+(id%10)*20,Kind="Craft",Area="Serbule",Name=r.Name,Code=n,Count=n==113?1:12,XP=530});
            }
            ActivityLog.Record(new ActivityEntry{Id=id++,At=stamp-498,Kind="Money",Name="Earned",Amount=3820});
            ActivityLog.Record(new ActivityEntry{Id=id++,At=stamp-455,Kind="Money",Name="Stolen",Amount=-145});
            ActivityLog.Record(new ActivityEntry{Id=id++,At=stamp-430,Kind="Money",Name="Recovered",Amount=145});
            ActivityLog.Record(new ActivityEntry{Id=id++,At=stamp-400,Kind="Wisdom",Area="Eltibule",Name="Marsh Spider",Amount=76});
            ActivityLog.Record(new ActivityEntry{Id=id++,At=stamp-388,Kind="Wisdom",Area="Eltibule",Name="Hill Troll",Amount=65});
            opts.Timers.Add(new BossClock{Name="Forest Sentinel",Last=stamp-1200});
            ActivityLog.Incoming("[Combat] Hill Troll #88: Bash on Scout! Dmg: 125 health, 37 armor","Scout",stamp-210);
            ActivityLog.Incoming("[Combat] Scout: Heal on Scout! Heal: 62 health","Scout",stamp-205);
            var death=ActivityLog.Incoming("[Combat] Hill Troll #88: Sword Smash on Scout (CRIT!) Dmg: 240 health. (FATALITY!)","Scout",stamp-200);
            death.Area="Eltibule";death.At=stamp-200;death.Id=id++;ActivityLog.Record(death);
            opts.Words.Add("Royal Jelly");opts.Wish=opts.Missing=true;
            account=new System.Collections.Generic.List<GearReport>();
            foreach(var owner in new[]{active.Name,"Oak"}){
                var snap=new GearReport{Character=owner,ServerName=active.Server,At=now.AddMinutes(-10)};
                foreach(int n in new[]{5011,5307,5002}){
                    snap.Stacks[n]=1;snap.Owned[n]=n%7+1;
                    snap.Places[n]=new System.Collections.Generic.Dictionary<string,long>{{owner==active.Name?"Inventory":"Serbule Bank",snap.Owned[n]}};
                }
                account.Add(snap);
            }
            prefs.Field.ToolWidth=422;
            OpenTools();WisdomPage();Shot(dir,"Wisdom");WalletPage();Shot(dir,"Wallet");
            CraftHistory();Shot(dir,"Made");DeathPage();LastHits(death);Shot(dir,"Recap");
            ChatPage();Shot(dir,"ChatAlerts");AccountPage();Shot(dir,"Account");TripPage();Shot(dir,"Trip");
            OpenTools();prefs.Field.ToolWidth=326;
            ChatPage();Shot(dir,"ChatNarrow");TripPage();Shot(dir,"TripNarrow");
            foreach(string name in new[]{WisdomWindow,TripWindow}){
                var card=MakeField(name);ApplyFloatingStyle(card.Frame);
                if(name==WisdomWindow)DrawWisdom(card);else DrawTrip(card);
                card.Host.Content=null;SaveUI(card.Frame,dir,name==WisdomWindow?"WisdomCard":"TripCard");
            }
        }
        void AdventureSamples(string dir,DateTime time){
            prefs.Field.ToolWidth=0;prefs.Width=422;OpenTools();
            var journal=active.Report.Journal=new Journey{HasQuests=true,HasOrders=true,HasPeople=true,HasTitles=true,Host="Fainor",Activity="Cooking lesson",Seconds=9650};
            journal.Active.UnionWith(World.Quests.Where(q=>!q.Order && !q.Hidden && Place(q)=="Serbule")
                .OrderByDescending(q=>Prize(q)!="").Take(12).Select(q=>q.Key));
            journal.Completed.UnionWith(World.Quests.Where(q=>!q.Order && !q.Hidden && !journal.Active.Contains(q.Key)).Take(42).Select(q=>q.Key));
            journal.Titles.UnionWith(World.Titles.Keys.Take(32));
            int sampleLevel=0;
            foreach(var skill in World.Skills.Where(s=>s.Levels.Length>25).Take(52))
                active.Report.Skills[skill.Name]=new SheetSkill{Name=skill.Name,Level=(sampleLevel++*7)%26};
            foreach(var skill in active.Skills.Keys)active.RecordLevel(skill,true,++sampleLevel%17,time.ToString("yy-MM-dd HH:mm:ss",US));
            journal.Orders.UnionWith(new[]{"Gardening_Potatoes","Gardening_Onions","Gardening_Daisies","Fishing_Cavefish","Fishing_GrapefishFillets"});
            int i=0;
            foreach(var d in Deliveries()){
                storage.Owned[d.Item]=i++<2?d.Quest.Units:6;
                storage.Places[d.Item]=new System.Collections.Generic.Dictionary<string,long>{{i==1?"Inventory":"Serbule Bank",storage.Owned[d.Item]}};
            }
            i=0;
            foreach(var npc in World.People.Where(n=>n.Area=="Serbule" && n.Gifts.Length>0).OrderBy(n=>n.Name).Take(18)){
                int rank=i++%4;
                journal.People[npc.Key]=new Contact{Key=npc.Key,Level=Contact.Ranks[rank+4],Favor=new[]{65,173,490,850}[rank],
                    Reset=DateTime.UtcNow.AddHours(i*3-7),Spent=100*i,Gifts=i%4};
                foreach(int gift in npc.Gifts.Where(g=>g.Wanted).SelectMany(g=>g.Items).Take(2))storage.Owned[gift]=3;
            }
            Plans.Favorites.Add(journal.People.Keys.First());
            var first=Journey.Quest(journal.Active.First());
            Plans.Toggle("Quest",first.Key,first.Name);Plans.Toggle("Order","Fishing_Cavefish","Cavefish");
            Plans.Toggle("Note","one","Visit the bank");Plans.Toggle("Shopping","lists","Shopping lists");
            Plans.Tasks.Last().Done=true;
            JournalPage("");Shot(dir,"Journal");QuestPage(first);Shot(dir,"Quest23");
            OrdersPage("",false);Shot(dir,"Orders");OrderPage(Journey.Quest("Fishing_GrapefishFillets"));Shot(dir,"OrderDetails");
            FavorPage("",false);Shot(dir,"Favor");FriendPage(journal.People.Keys.First());Shot(dir,"Friend");
            TimerPage("",false);Shot(dir,"VendorTimes");CompletionPage();Shot(dir,"Completion");
            TodoPage();Shot(dir,"Todo");ZonePage("Serbule");Shot(dir,"Zone");
            string original=active.Hunt.Area;active.Hunt.Reset("Serbule");
            foreach(var name in new[]{TodoWindow,ZoneWindow,VendorWindow}){
                var p=MakeField(name);ApplyFloatingStyle(p.Frame);
                if(name==TodoWindow)DrawTodo(p);else if(name==ZoneWindow)DrawZone(p);else DrawTimers(p);
                p.Host.Content=null;SaveUI(p.Frame,dir,name.Replace(" ","")+"Card");
            }
            active.Hunt.Reset(original);
            OpenTools();OpenTask(destinations["layouts"]);Shot(dir,"Layouts");
            var logFile=feed.FilePath;int read=feed.FilesRead;
            feed.FilePath="Chat-26-12-01.log";feed.FilesRead=4;
            OpenTools();OpenTask(destinations["diagnostics"]);Shot(dir,"Diagnostics");
            OpenTools();OpenTask(destinations["places"]);Shot(dir,"PlaceCompare");
            OpenTools();SupplyStops();Shot(dir,"Stops24");
            prefs.Field.ToolWidth=326;OpenTools();OpenTask(destinations["layouts"]);Shot(dir,"LayoutsNarrow");
            OpenTools();OpenTask(destinations["places"]);Shot(dir,"PlacesNarrow");
            OpenTools();OpenTask(destinations["diagnostics"]);Shot(dir,"DiagNarrow");
            feed.FilePath=logFile;feed.FilesRead=read;
            prefs.Field.ToolWidth=690;
            foreach(string name in new[]{StockWindow,PlanWindow}){
                var card=MakeField(name);ApplyFloatingStyle(card.Frame);
                if(name==StockWindow)DrawStockCard(card);else DrawPlanCard(card);
                card.Host.Content=null;SaveUI(card.Frame,dir,name==StockWindow?"StockCard":"PlannerCard");
            }
            prefs.Field.ToolWidth=326;prefs.Width=326;OpenTools();OrdersPage("",false);Shot(dir,"OrdersNarrow");
            FavorPage("",false);Shot(dir,"FavorNarrow");TimerPage("",false);Shot(dir,"TimersNarrow");
        }
        void GuideSamples(string dir,DateTime time){
            foreach(var pair in storage.Owned){
                storage.Stacks[pair.Key]=1;
                storage.Places[pair.Key]=new System.Collections.Generic.Dictionary<string,long>{{"Inventory",pair.Value}};
            }
            storage.Stacks[5011]=2;
            storage.Places[5011]["Inventory"]=1;
            storage.Places[5011]["Serbule Bank"]=2;
            Crafts.PlanGoal=51;
            active.Report.Skills["Cooking"].RegularTarget=World.BySkill["Cooking"].Levels[48];
            active.Report.Skills["Cooking"].RegularXP=2500;
            Crafts.Quote(5011,32,time.AddDays(-5));Crafts.Quote(5011,38.50,time.AddDays(-2));Crafts.Quote(5011,36,time);
            Crafts.Quote(6324,175,time);
            Universal("Butter");Shot(dir,"Universal");
            NpcPage(World.People.First(n=>n.Key=="NPC_Fainor"));Shot(dir,"Trainer");
            GiftFans(5011);Shot(dir,"Gifts");
            Learn(FieldGuide.Data.Recipes[113]);Shot(dir,"Learning");
            QuestPage(World.Quests.First(q=>q.Id==19501));Shot(dir,"Quest");
            PricePage(5011);Shot(dir,"Prices");
            Profits();Box("ToolSearch").Text="Cooking";Shot(dir,"Profits");
            BreakEven(FieldGuide.Data.Recipes[1114]);Shot(dir,"Costs");
            Inventory();Shot(dir,"Inventory");
            PlanXP("Cooking");Shot(dir,"CraftXP");
            Crafts.BreakDown=true;
            PlanSettings();Shot(dir,"MakeBuy");CombinedShopping();Shot(dir,"Combined22");SupplyStops();Shot(dir,"Stops");
            prefs.Field.ToolWidth=326;prefs.Width=326;OpenTools();Inventory();Shot(dir,"InventoryNarrow");PlanXP("Cooking");Shot(dir,"CraftXPNarrow");
            prefs.GorgonTheme=false;ApplyAppearance(false);DrawTool();Shot(dir,"PlannerClassic");
            prefs.GorgonTheme=true;ApplyAppearance(true);Crafts.Prices.Clear();Crafts.Personal=Crafts.BreakDown=false;
        }
        void FarmSamples(string dir){
            feed=new Reader(prefs);
            long id=0;
            var now=DateTime.Now;
            Action<int,string> log=(offset,line)=>feed.Data.Parse(line,++id,now.AddSeconds(offset).ToString("yy-MM-dd HH:mm:ss",US));
            const string login="*** Logged In As Mira. Server Sample.";
            const string award="[Status] You earned ";
            for(int d=1;d>=0;d--){
                int start=-1800-d*3600;
                log(start,login);
                log(start,"*** Entering Area: "+(d==1?"Serbule":"Eltibule"));
                for(int i=0;i<120;i++){
                    int t=start+15*i;
                    if(i==44)log(t,"*** Entering Area: "+(d==1?"Eltibule":"Rahu"));
                    if(i==72)log(t,"*** Entering Area: "+(d==1?"Serbule":"Sun Vale"));
                    if(i%17==7 || (i>88 && i<93))continue;
                    int amount=(int)(651000+300000*Math.Sin(i*.18+d*3)+125000*Math.Sin(i*2.1));
                    log(t,award+amount+" Prodigy XP in Priest"+(i==37 || i==94?" and gained a Prodigy Token":"")+".");
                    log(t,award+(int)(190000+120000*Math.Cos(i*.27))+" Prodigy XP in First Aid"+(i==100?" and gained a Prodigy Token":"")+".");
                    if(i%3==0)log(t,award+"154100 Prodigy XP in Endurance.");
                    if(i%2==0)log(t,award+"3,540 XP in Archery.");
                    if(i%4==0)log(t,award+"5,215 XP in Foraging.");
                    if(i%3==0)log(t,award+"730 XP in Mycology.");
                    if(i%8==0)log(t,award+"1,500 XP in Gardening.");
                    if(i==0 && d==0){
                        foreach(var sk in feed.Data.Player.Skills.Values){
                            sk.SetGoal(prefs,sk.Name=="Priest"?4:sk.Name=="First Aid"?1:2,true);
                            sk.Calibrate(prefs,1400,sk.Target);
                        }
                    }
                }
                if(d==1)log(start+1800,"*** Logged Out");
            }
            var ch=feed.Data.Player;
            ch.Report=new Sheet{At=now,Player="Mira",Area="Sun Vale"};
            ch.Report.Skills["Foraging"]=new SheetSkill{Name="Foraging",Level=48,RegularXP=71850,RegularTarget=85000};
            ch.Report.Skills["Archery"]=new SheetSkill{Name="Archery",Level=74,RegularXP=145100,RegularTarget=400000};
            ch.Pin("Archery",true,prefs);
            Refresh();OpenFarm();FarmTab(0);Shot(dir,"Goals");
            FarmTab(1);showPrevious=true;DrawPace(now);Shot(dir,"Pace");
            FarmTab(2);Shot(dir,"Areas");FarmTab(3);EditProfile(null);Shot(dir,"Loadouts");Back();
            SwitchXP(1);Choose(0);Shot(dir,"SkillXP");
            ListView.Categories=SkillCategory.Gathering;Refresh();MenuShot(dir,"Categories","FilterList",true);
            ListView.Sort(SkillOrder.Progress);ListView.SpecialOnly=true;Refresh();MenuShot(dir,"SkillSort","FilterList");
            Box("FilterSearch").Text="xyz";Shot(dir,"ListEmpty");
            ListView.Reset();Refresh();
            OpenSession();Shot(dir,"SkillSession");
            Btn("Scope2").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Shot(dir,"Combined");
            runCategories=SkillCategory.Gathering|SkillCategory.Weapons;ApplyRunFilter();MenuShot(dir,"SessionCategories","FilterRun",true);
            runCategories=SkillCategory.All;runTokens=true;ApplyRunFilter();MenuShot(dir,"SessionFilter","FilterRun");
            prefs.Field.ToolWidth=326;prefs.Width=326;Layout();Shot(dir,"FilterNarrow");
            Btn("OpenShare").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Shot(dir,"FilteredShare");
            Back();
            prefs.Field.ToolWidth=0;prefs.Width=422;ResetRunFilter();ApplyRunFilter();
            prefs.GorgonTheme=false;ApplyAppearance(false);Refresh();Shot(dir,"ClassicScroll");
            prefs.GorgonTheme=true;ApplyAppearance(true);Refresh();Shot(dir,"GorgonScroll");
            Btn("OpenShare").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Shot(dir,"Share");
            File.WriteAllBytes(Path.Combine(dir,"SessionCard.png"),EncodeCard((BitmapSource)F<Image>("SharePreview").Source));
            Back();Back();OpenOptions();SettingsTab("Session");ShowReminders(true);Shot(dir,"Alerts");Back();
            StyleNotice("Goal reached","First Aid   ·   1 token");SaveUI(noticeFrame,dir,"FloatingAlert");
            prefs.Field.ToolWidth=326;prefs.Width=326;Refresh();Shot(dir,"SkillNarrow");OpenFarm();
            FarmTab(1);Shot(dir,"PaceNarrow");FarmTab(2);Shot(dir,"AreasNarrow");
        }
        void SessionSamples(string dir,bool real){
            var original=feed;
            if(!real){
                feed=new Reader(new Settings());
                var now=DateTime.Now;
                long id=0;
                Action<int,string> log=(minutes,text)=>feed.Data.Parse(text,++id,now.AddMinutes(minutes).ToString("yy-MM-dd HH:mm:ss",US));
                const string login="*** Logged In As Scout. Server Sample.";
                for(int d=27;d>0;d--){
                    log(-1440*d,login);
                    for(int n=0;n<1+(d*5)%7;n++)log(-1440*d+n,"[Status] You earned "+(7212450+d*610050)+
                        " Prodigy XP in Priest"+(n%2==0?" and gained a Prodigy Token":"")+".");
                    log(-1440*d+60,"*** Logged Out");
                }
                log(-240,login);
                log(-223,"[Status] You earned 11,310,003 Prodigy XP in First Aid.");
                log(-213,"[Status] You earned 9,730,003 Prodigy XP in Priest and gained a Prodigy Token.");
                log(-201,"[Status] You earned 13,840,003 Prodigy XP in Survival Instincts.");
                log(-180,"*** Logged Out");
                log(-84,login);
                Refresh();OpenSession();Shot(dir,"SessionEmpty");Back();
                log(-83,"*** Entering Area: Serbule");
                for(int n=0;n<18;n++){
                    int i=n%4;
                    var who=new[]{"Forest Sentinel","Ratkin Mugger","Giant Spider","Cave Bat"}[i];
                    var target="[Combat] Scout: Strike on "+who+" #"+(3200+n)+"! Dmg: 300 health";
                    var at=now.AddMinutes(-80+n);
                    if(i!=3)feed.Data.Parse(target,++id,at.AddSeconds(-new[]{27,14,21,0}[i]).ToString("yy-MM-dd HH:mm:ss",US));
                    log(-80+n,"[Status] You earned "+new[]{523620,382640,415350,180100}[i]+" Prodigy XP in Priest.");
                    log(-80+n,target+". (FATALITY!)");
                }
                log(-61,"[Status] You earned 22,945,380 Prodigy XP in First Aid and gained a Prodigy Token.");
                log(-52,"[Status] You earned 16,572,600 Prodigy XP in Survival Instincts.");
                log(-31,"[Status] You earned 9,170,220 Prodigy XP in Priest and gained a Prodigy Token.");
                log(-18,"[Status] You earned 6,302,410 Prodigy XP in Endurance.");
                log(-10,"[Status] You earned 4,810,310 Prodigy XP in First Aid.");
                var hero=feed.Data.Player;
                hero.Sessions[0].Rename(prefs,hero,"Serbule circuit",()=>true);
                hero.Sessions[1].Rename(prefs,hero,"Cavern run",()=>true);
            }
            Refresh();OpenSession();Shot(dir,"Session");
            var width=prefs.Width;
            if(!real){
                prefs.DailyGoal=5;prefs.TokenBanner=true;
                foreach(string tab in new[]{"Compare","Enemies","History"}){
                    RunTab(tab);Shot(dir,tab);
                    prefs.Field.ToolWidth=326;prefs.Width=326;Layout();Shot(dir,tab+"Narrow");
                    if(tab=="History"){Graph(28,true);Shot(dir,"MonthNarrow");Graph(7,false);}
                    prefs.Field.ToolWidth=0;prefs.Width=width;Layout();
                }
                OpenOptions();Shot(dir,"SessionDisplay");SettingsTab("Session");Shot(dir,"RunSettings");Back();
                TokenArrived(active,"Priest",DateTime.Now.Ticks/TimeSpan.TicksPerSecond);
                TickNotices(DateTime.Now);Shot(dir,"TokenNotice");ClearNotices();
                prefs.DailyGoal=0;prefs.TokenBanner=false;OpenSession();
            }
            prefs.Field.ToolWidth=326;prefs.Width=326;Layout();Shot(dir,"SessionNarrow");
            if(active!=null && active.Sessions.Count>1){SelectLogin(1);Shot(dir,"SessionPrevious");}
            if(!real){
                feed.Data.NewSession(DateTime.Now,()=>true);
                Refresh();Shot(dir,"SessionReset");
                feed.Data.Parse("[Status] You earned 2,702,451 Prodigy XP in First Aid.",200,
                    DateTime.Now.ToString("yy-MM-dd HH:mm:ss",US));
                Refresh();Shot(dir,"SessionAfter");
            }
            prefs.Field.ToolWidth=0;prefs.Width=width;feed=original;Back();
        }
    }
    static class Preview {
        [STAThread] public static void Main(string[] args){
            try {var app=new Application();var view=new Overlay(new Settings(),true);view.Sample(args[0],args.Length>1);app.Shutdown();}
            catch(Exception ex){Console.Error.WriteLine(ex);Environment.ExitCode=1;}
        }
    }
}
