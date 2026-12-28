using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Linq;
namespace GorgonProdigy {
    public static class Checks {
        static string Header="**************** Logged In As Tester. Server Local. Timezone Offset -05:00:00.";
        static string L(string body,int second=0){return "26-12-05 17:01:"+second.ToString("00")+"\t"+body+"\r\n";}
        static string X(string skill,long amount,bool token=false,int sec=0){return L("[Status] You earned "+amount+" Prodigy XP in "+skill+(token?" and gained a Prodigy Token":"")+".",sec);}
        static void Verify(bool ok,string label) { if(!ok)throw new Exception(label);Console.WriteLine("PASS "+label); }
        internal static void UpdateTests(string dir){
            Directory.CreateDirectory(dir);
            string json=@"{'tag_name':'v1.10','draft':false,'prerelease':false,'assets':[
                {'name':'Notes.txt','size':23,'state':'uploaded'},
                {'name':'GorgonProdigy-v1.10.exe','size':500000,'state':'uploaded',
                'browser_download_url':'https://github.com/FirstImpulse/GorgonProdigy/releases/download/v1.10/GorgonProdigy-v1.10.exe'}]}".Replace('\'','"');
            var current=new Version(1,9,0,0);
            Func<string,ReleaseInfo> read=body=>ReleaseInfo.Parse(body,current);
            var newer=read(json);
            string hashed=json.Replace("\"size\":500000","\"size\":500000,\"digest\":\"sha256:"+new string('a',64)+"\"");
            Verify(!newer.CanInstall && read(hashed).CanInstall && !read(hashed.Replace("sha256:","sha1:")).CanInstall &&
                !read(hashed.Replace("sha256:","sha256:0")).CanInstall && !read(hashed.Replace("500000","33554433")).CanInstall,
                "automatic installation requires a SHA-256 digest and a bounded file size");
            Verify(ReleaseInfo.AssetHost(new Uri("https://release-assets.githubusercontent.com/download")) &&
                !ReleaseInfo.AssetHost(null),"recognize the GitHub release asset host");
            foreach(string uri in new[]{"http://objects.githubusercontent.com/","https://release-assets.githubusercontent.com.example/",
                "https://example@objects.githubusercontent.com/","https://objects.githubusercontent.com:444/","file:///other"})
                Verify(!ReleaseInfo.AssetHost(new Uri(uri)),"reject an untrusted redirect "+uri);
            Verify(newer.Newer && newer.Download=="https://github.com/FirstImpulse/GorgonProdigy/releases/download/v1.10/GorgonProdigy-v1.10.exe" &&
                newer.Page=="https://github.com/FirstImpulse/GorgonProdigy/releases/tag/v1.10","v1.10 compares numerically after v1.9 and selects its uploaded Windows asset");
            Verify(!read(json.Replace("1.10","1.9")).Newer && !read(json.Replace("1.10","1.9.0")).Newer &&
                !read(json.Replace("1.10","1.8")).Newer,"equal, padded and older releases trigger no notice");
            Verify(read(json.Replace("1.10","1.9.1")).Newer && read(json.Replace("1.10","1.9.0.1")).Newer &&
                ReleaseInfo.Label(new Version(1,9,1,0))=="v1.9.1","patch and revision releases are recognized");
            Verify(UpdateInstaller.VersionedName(new Version(1,13,0,0))=="GorgonProdigy-v1.13.exe" &&
                UpdateInstaller.VersionedName(new Version(1,12,1,0))=="GorgonProdigy-v1.12.1.exe" &&
                UpdateInstaller.VersionedName(new Version(1,12,1,2))=="GorgonProdigy-v1.12.1.2.exe",
                "derive release filenames from numeric assembly versions");
            Verify(read(json.Replace("\"draft\":false","\"draft\":true"))==null &&
                read(json.Replace("\"prerelease\":false","\"prerelease\":true"))==null &&
                read(json.Replace("1.10","1.10-beta.1"))==null,"skip drafts, prereleases and beta tags");
            Verify(read("not json")==null && read("{}")==null && read(null)==null && read(new string('a',ReleaseInfo.Limit+1))==null &&
                read(json.Replace("v1.10","v1.10/../../other"))==null,"partial, oversized or invalid release data cannot create a download");
            Verify(read(json.Replace("uploaded","new")).Download==null && read(json.Replace("500000","0")).Download==null &&
                read(json.Replace("GorgonProdigy-v1.10.exe","GorgonProdigy-v1.8.exe")).Download==null &&
                read(json.Replace("GorgonProdigy-v1.10.exe","GorgonProdigy.exe")).Download!=null,
                "require a complete, nonempty executable with the correct name");
            foreach(string bad in new[]{"http://github.com/","https://github.com.example/","https://github.com/OtherProject/","file:///"})
                Verify(read(json.Replace("https://github.com/",bad)).Download==null,"reject an untrusted asset location "+bad);
            var page=read("{\"tag_name\":\"v2.0\",\"draft\":false,\"prerelease\":false,\"assets\":[]}");
            Verify(page.Newer && page.Download==null && page.Page.EndsWith("/tag/v2.0"),"release without a Windows asset offers only the official page");
            foreach(var tag in new[]{"1.25","1.25.0","1.25.0.0"}){
                var held=read(hashed.Replace("1.10",tag));
                Verify(held.UnderReview && !held.CanInstall,"v"+tag+" is withheld regardless of the release checksum");
            }
            Verify(read(hashed.Replace(new string('a',64),"26932E6A4E119C10C4960D7558C63DC834F43DF50100D83F82A882042A9B78BF")).UnderReview,
                "a relabeled copy of the withheld file is rejected");
            Verify(!read(hashed.Replace("1.10","1.25.1")).UnderReview,"later patches are evaluated independently");
            Verify(!ReleaseTrust.Matches(null,null) && !ReleaseTrust.Matches(new byte[0],new byte[0]) &&
                !ReleaseTrust.Matches(new byte[]{1},new byte[]{2}) && ReleaseTrust.Matches(new byte[]{1},new byte[]{1}),
                "only identical nonempty verified publisher certificates match");
            Verify(!ReleaseTrust.Available,"unsigned test executable has no trusted publisher");
            bool denied=false;
            try{read(hashed).DownloadAsync(System.Threading.CancellationToken.None).GetAwaiter().GetResult();}
            catch(InvalidDataException){denied=true;}
            Verify(denied,"unsigned build refuses a download before network access");
            using(var sample=File.OpenRead(UpdateInstaller.Executable)){
                denied=false;
                try{ReleaseTrust.RequirePublisher(sample);}catch(InvalidDataException){denied=true;}
                Verify(denied,"unsigned publisher fails closed");
            }
            string file=Path.Combine(dir,"prefs.xml");
            File.WriteAllText(file,"<Settings><Scale>95</Scale></Settings>");
            var prefs=Settings.Read(file);
            Verify(prefs.Scale==95 && prefs.CheckUpdatesAtStartup,"existing settings enable startup checks by default");
            prefs.CheckUpdatesAtStartup=false;
            Verify(prefs.Save(file) && !Settings.Read(file).CheckUpdatesAtStartup,"disabling startup checks persists");
            Verify(prefs.MenuShortcuts=="loot,planner,session","existing settings start with the three tracker shortcuts");
            prefs.MenuShortcuts="items,timer,session";
            Verify(prefs.Save(file) && Settings.Read(file).MenuShortcuts=="items,timer,session","custom tracker shortcuts reload in order");
            prefs.MenuShortcuts="";
            Verify(prefs.Save(file) && Settings.Read(file).MenuShortcuts=="","an empty shortcut bar stays empty on restart");
        }
        static void CombatTests(string root){
            var opt=new Settings();
            var ledger=new Ledger(opt);
            var clock=ledger.Clock;
            ledger.Parse(Header,1,"26-12-05 23:59:20");
            long start=Skill.TimeCode("26-12-05 23:59:25");
            ledger.Parse("[Combat] Friend: First Aid 7 on Tester!",2,"26-12-05 23:59:23");
            ledger.Parse("[Status] You earned 246 Prodigy XP in Endurance.",3,"26-12-05 23:59:24");
            ledger.Parse("[Combat] Tester: Front Kick 2 on Wolf #32! Dmg: 15 health",4,"26-12-05 23:59:24");
            Verify(clock.Active(start).Count==0,"incoming heals, passive XP and ambiguous action labels cannot start a skill");
            ledger.Parse("[Combat] Tester: First Aid 7 on Tester!",5,"26-12-05 23:59:25");
            ledger.Parse("[Combat] Tester: Corrupt Hate 11 on Wolf #32! Dmg: 10 health",6,"26-12-05 23:59:28");
            ledger.Parse("[Combat] Tester: Admonish 11 on Wolf #32! Dmg: 15 health",7,"26-12-05 23:59:35");
            ledger.Parse("[JSON:ParagonXP] {\"Skill\":\"FirstAid\",\"XP\":125,\"NewLevel\":7}",8,"26-12-05 23:59:40");
            ledger.Parse("[Status] You earned 125 Prodigy XP in First Aid.",9,"26-12-05 23:59:40");
            ledger.Parse("[Status] You earned 8 XP in Priest.",10,"26-12-05 23:59:41");
            var rows=clock.Active(start+10);
            Verify(rows.Count==2 && rows[0].Remaining(start+10)==50 && rows[1].Remaining(start+10)==60 &&
                rows[1].Ability=="Admonish 11","a different ability of the same skill resets only its own one-minute timer");
            rows=clock.Active(start+59);
            Verify(rows.Count==2 && rows[0].XP==125 && rows[1].XP==8 && rows[0].Remaining(start+59)==1,
                "last-minute XP counts both types once, independently of ability timestamps");
            Verify(clock.Active(start+60).Single().Skill=="Priest" && clock.Active(start+70).Count==0,
                "expiry at exactly 60 seconds across midnight, even after an XP award");
            clock.Use(CombatAbility.FromId("FirstAid7"),start+71,true);
            Verify(clock.Active(start+74).Single().XP==125 && clock.Active(start+75).Single().XP==0,
                "older XP falls out of the rolling minute without expiring a new cast");
            ledger.Parse("***** Logged Out",11,"26-12-06 00:00:44");
            Verify(clock.Active(start+80).Count==0,"logout clears ability windows");
            Verify(CombatAbility.FromId("CowKick2").Skill=="Cow" && CombatAbility.FromId("FrontKick2").Skill=="Unarmed",
                "internal IDs distinguish skills sharing an action name");

            string folder=Path.Combine(root,"ChatLogs");Directory.CreateDirectory(folder);
            string daily=Path.Combine(folder,"Chat-26-12-05.log"),player=Path.Combine(root,"Player.log");
            var utc=DateTime.UtcNow.AddSeconds(-5);
            Func<int,string> stamp=sec=>utc.AddSeconds(sec).ToLocalTime().ToString("yy-MM-dd HH:mm:ss",System.Globalization.CultureInfo.InvariantCulture);
            Func<int,string,string,string> use=(sec,id,tail)=>"["+utc.AddSeconds(sec).ToString("HH:mm:ss",System.Globalization.CultureInfo.InvariantCulture)+"] UseAbility(Ability("+id+",1234)): "+tail;
            string ok="unusableCode = Usable, target = Selectable(Tester, ID33)\n",accept="looksOkayToUse = True\n";
            File.WriteAllText(daily,stamp(-100)+"\t"+Header+"\r\n"+
                stamp(-2)+"\t[Combat] Tester: Toughen Up 10 on Tester!\r\n"+
                stamp(-1)+"\t[Status] You earned 17 Prodigy XP in Survival Instincts.\r\n"+
                stamp(-1)+"\t[Combat] Other: First Aid 7 on Tester!\r\n");
            File.WriteAllText(player,use(-69,"FrontKick2",ok)+use(-69,"FrontKick2",accept)+
                use(-4,"CowKick2","unusableCode = TooFarAway, target = Selectable(Rat, ID42)\n")+use(-4,"CowKick2",accept)+
                use(-3,"ToughenUp10",ok)+use(-3,"ToughenUp10",accept)+
                use(-2,"FirstAid7","unusableCode = Cooldown, target = Selectable(Tester, ID33)\n")+use(-2,"FirstAid7","looksOkayToUse = False\n")+
                use(-2,"CorruptHate11",ok)+use(-2,"CorruptHate11","looksOkayToUse = False\n")+
                use(-1,"RippleOfAmnesia6",ok)+use(-1,"RippleOfAmnesia6",accept.TrimEnd()));
            var reader=new Reader(new Settings{Folder=folder});reader.Load();
            long now=Skill.TimeCode(stamp(0));clock=reader.Data.Clock;
            var only=clock.Active(now).Single();
            Verify(only.Skill=="Survival Instincts" && only.Used==now-3 && only.XP==17 && only.FromClient,
                "startup restores a self cast at its use time and ignores stale, failed, partial and out-of-range attempts");
            File.AppendAllText(player,"\n");reader.Poll(false);reader.Poll(false);
            Verify(clock.Active(now).Count==2 && clock.Active(now).Last().Skill=="Vampirism" && clock.Active(now).First().XP==17,
                "tailing a split client line adds a nondamaging cast exactly once");
            File.AppendAllText(daily,stamp(0)+"\t[Combat] Tester: First Aid 7 on Tester!\r\n");reader.Poll(false);
            Verify(clock.Active(now).Last().Skill=="First Aid" && clock.Active(now).Count==3,"live daily log accepts support actions without an enemy ID");
            File.AppendAllText(daily,stamp(1)+"\t***** Logged In As Another. Server Local.\r\n");reader.Poll(false);
            Verify(clock.Active(now+1).Count==0,"switching characters discards previous timers and ignores earlier client records");
            opt.CombatLeft=-224.5;opt.CombatTop=400;opt.ShowCombatClock=false;
            var xml=Path.Combine(root,"test.xml");opt.Save(xml);var read=Settings.Read(xml);
            Verify(!read.ShowCombatClock && read.CombatLeft==-224.5 && read.CombatTop==400,"combat window preference and multi-monitor position survive a restart");
        }
        static void BasicChatTests(string root){
            var folder=Path.Combine(root,"ChatLogs");
            Directory.CreateDirectory(folder);
            var file=Path.Combine(folder,"Chat-26-12-05.log");
            var xml=Path.Combine(root,"settings.xml");
            File.WriteAllText(file,L(Header));
            var opt=new Settings{Folder=folder};
            var reader=new Reader(opt);reader.Load();
            var player=reader.Data.Player;
            Verify(reader.Issue==null && reader.SheetIssue==null && player.Report==null && player.Skills.Count==0 &&
                Hunt.ProdigySkills.Distinct().Count()==36,"basic login and skill catalog work without Reports, Player.log or detailed records");
            var skill=new Skill("Endurance",player.Key,opt);
            skill.Calibrate(opt,249950,skill.DefaultTarget);skill.Pref.Pinned=true;
            skill.Pref.ManualRegular=102;skill.SetManualLevel(opt,8);
            Verify(opt.Save(xml),"save a starting balance before the first reward");
            File.AppendAllText(file,X("Endurance",65,true,10)+X("First Aid",320,false,15)+
                L("[Status] You earned 10 XP and reached level 100 in First Aid.",16)+
                L("[Party] You earned 123 Prodigy XP in Sword.",17));
            reader=new Reader(Settings.Read(xml));reader.Load();player=reader.Data.Player;
            skill=player.Skills["Endurance"];
            Verify(skill.Synced && skill.Pref.Pinned && skill.Current==15 && player.Levels("Endurance").Text=="102 [9]" &&
                !reader.Data.HasCombat && !reader.Data.HasDetailedXP && reader.Data.LoginAwards==2,"replay plain XP and roll over a saved bar and level exactly once");
            var rate=skill.Measure(reader.Data,new DateTime(2026,12,5,17,2,0),5);
            Verify(rate.PerHour==3900 && rate.EtaSeconds>0 && player.Sessions[0].XP==385 && player.Sessions[0].Tokens==1 &&
                player.Sessions[0].Enemies(EnemySort.Kills).Count==0,"plain chat provides rates, ETA and totals without assigning a kill");
            Verify(player.Levels("First Aid").Text=="100 [—]" && player.Skills["First Aid"].Current==320 &&
                player.Skills.Count==2,"read a regular level from Status without adding ordinary XP or player chat to Prodigy");
            File.AppendAllText(file,X("Endurance",45,false,21)+X("First Aid",80,false,22));
            reader.Poll(false);reader.Poll(false);
            long at=Skill.TimeCode("26-12-05 17:01:22");
            var recent=reader.Data.Clock.Active(at,true);
            Verify(recent.Count==2 && recent.All(r=>r.Used==0) && recent.Sum(r=>r.XP)==125 &&
                reader.Data.Clock.Active(at).Count==0 && reader.Data.Clock.Active(at+60,true).Count==0,
                "recent XP rows expire after one minute and never imply an ability timer");
            Verify(skill.Current==60 && reader.Data.LoginAwards==4 && player.Sessions[0].XP==510,"tail plain records once per gain");
            File.AppendAllText(file,L("[JSON:ParagonXP] {\"Skill\":\"Endurance\",\"NewLevel\":10}",24)+
                X("Endurance",249950,true,24)+L("[Combat] Tester: First Aid 7 on Tester!",25));
            reader.Poll(false);
            Verify(reader.Data.HasDetailedXP && reader.Data.HasCombat && player.Levels("Endurance").Text=="102 [10]" &&
                skill.Current==10 && reader.Data.LoginAwards==5,"detailed records can resume without doubling levels or XP");
            File.AppendAllText(file,L(Header,30)+X("Endurance",250000,true,32));
            reader.Poll(false);
            Verify(!reader.Data.HasDetailedXP && !reader.Data.HasCombat && reader.Data.LoginAwards==1 &&
                player.Levels("Endurance").Text=="102 [11]","plain tokens advance a previously reported rank after a login without detailed records");
            File.AppendAllText(file,L(Header.Replace("Local","Other"),40));
            reader.Poll(false);
            Verify(reader.Data.Player.Skills.Count==0 && reader.Data.LoginAwards==0 && reader.Data.Player.Levels("Endurance").Text=="— [—]",
                "manual levels and log diagnostics are isolated by server and login");
        }
        static void LevelTests(string root){
            string folder=Path.Combine(root,"LevelLogs");Directory.CreateDirectory(folder);
            string file=Path.Combine(folder,"Chat-26-12-05.log");
            var opt=new Settings {Folder=folder};
            string json="[JSON:ParagonXP] {\"Skill\":\"FirstAid\", \"XP\": 500, \"OldLevel\": 46, \"NewLevel\": 47}";
            File.WriteAllText(file,L(Header)+L(json)+X("First Aid",500,true)+L(json.Replace("FirstAid","Werewolf").Replace("47}","0}"))+
                L("[JSON:EarnedXP] {\"Skill\": \"FirstAid\", \"NewLevel\": 109}")+X("Necromancy",20));
            var reader=new Reader(opt);reader.Load();var hero=reader.Data.Player;
            Verify(hero.Levels("First Aid").Text=="109 [47]" && hero.Levels("Lycanthropy").Text=="— [0]" &&
                hero.Skills["Lycanthropy"].NeedsBalance && hero.Skills["Lycanthropy"].Total==0 &&
                reader.Data.Awards==2 && hero.Skills["First Aid"].Total==500,
                "a zero Prodigy rank selects the skill without inventing XP or a balance");
            hero.Report=new Sheet{At=new DateTime(2026,12,5,17,1,2)};
            hero.Report.Skills["First Aid"]=new SheetSkill{Level=110,BonusLevels=10};
            Verify(hero.Levels("First Aid").Text=="110 [47]","newer sheet supplies total skill level including bonuses");
            File.AppendAllText(file,L("[JSON:EarnedXP] {\"Skill\":\"FirstAid\", \"NewLevel\":111}",3)+L(json.Replace("47}","48}"),4));
            reader.Poll(false);
            Verify(hero.Levels("First Aid").Text=="111 [48]" && reader.Data.Awards==2,"live level changes without double-counting XP");
            var necro=hero.Skills["Necromancy"];
            Verify(hero.Levels("Necromancy").Text=="— [—]","unknown levels are distinct from level zero");
            necro.SetManualLevel(opt,8);
            string saved=Path.Combine(root,"ranks.xml");
            Verify(opt.Save(saved) && !necro.Synced && necro.Current==20,"manual Prodigy level leaves XP untouched");
            File.AppendAllText(file,X("Necromancy",50,true,5));
            reader=new Reader(Settings.Read(saved));reader.Load();hero=reader.Data.Player;
            Verify(hero.Levels("Necromancy").Text=="— [9]" && hero.Levels("Necromancy").Manual,"replay a later token from a saved manual level");
            File.AppendAllText(file,L(json.Replace("FirstAid","Necromancy"),6)+L("[JSON:ParagonXP] {\"Skill\":\"FirstAid\"}",6));
            reader.Poll(false);
            Verify(hero.Levels("Necromancy").Prodigy==47 && !hero.Levels("Necromancy").Manual && hero.Levels("First Aid").Prodigy==48,
                "reported level replaces manual fallback and malformed records are skipped");
            File.AppendAllText(file,L(Header.Replace("Tester","Other"),7)+L("[Status] You earned 25 Prodigy XP and reached Prodigy level 2 in First Aid.",8));reader.Poll(false);
            Verify(reader.Data.Player.Levels("First Aid").Text=="— [2]" && hero.Levels("First Aid").Prodigy==48,
                "explicit level message and character isolation");
        }
        static void EffectTests(string root){
            string folder=Path.Combine(root,"Effects");Directory.CreateDirectory(folder);
            string file=Path.Combine(folder,"Chat-26-12-05.log");
            File.WriteAllText(file,L(Header)+L("[Combat] Tester: Unfetter 3 on Tester!",1)+L("[Combat] Friend: Psi Adrenaline Wave 4 on Tester!",2)+
                L("[Combat] Tester: Gallop on Friend!",3)+L("[Combat] Tester: Toughen Up 11 on Tester!",3)+L("[Party] Friend: Coax on Tester!",3));
            var r=new Reader(new Settings{Folder=folder});r.Load();
            long zero=Skill.TimeCode("26-12-05 17:01:00");
            var effects=r.Data.Player.Effects;
            var active=effects.Active(zero+4);
            Verify(active.Count==2 && active[0].Name=="Unfettered" && active[0].End==zero+21 && active[1].Name=="Adrenaline Wave" &&
                active[1].End==zero+62,"estimate supported self and incoming casts, ignore unrelated targets, heals, and chat");
            File.AppendAllText(file,L("[Combat] Tester: Unfetter 2 on Tester!",12)+L("[Combat] Tester: Canter on Tester!",12)+L("[Combat] Tester: Gallop on Tester!",13));
            r.Poll(false);
            Verify(effects.Active(zero+22).Count==3 && effects.Active(zero+27).First().Name=="Gallop" && effects.Active(zero+28).Count==1 &&
                effects.Active(zero+62).Count==0,"refresh timers and handle mutually exclusive casts and exact expiry");
            File.AppendAllText(file,L("***** Logged Out",19));r.Poll(false);
            Verify(effects.Active(zero+20).Count==0,"logout clears all buff predictions");
            File.AppendAllText(file,L(Header,20)+L("[Combat] Caster #33: Moment of Resolve 9 on Tester!",21)+
                L("[Combat] Caster #33: Haste Concoction 3 on Tester!",21)+L("[Combat] Caster #33: Mutation: Extra Skin 9 on Tester!",21)+
                L("[Combat] Caster #33: Tether Soul 3 on Tester!",21)+L("[Combat] Caster's Minigolem #34: Healing Mist 7 on Tester!",21));
            r.Poll(false);
            var party=effects.Active(zero+22);
            Verify(party.Count==4 && party[0].End==zero+29 && party[1].End==zero+31 && party[2].Remaining(zero+22)=="59m 59s" &&
                party.Any(c=>c.Name=="Tethered Soul"),"parse recipient-specific party buffs, rank durations and mutations, skipping golem bursts");
            File.AppendAllText(file,L("[Combat] Caster #33: Haste Concoction 6 on Tester!",23)+
                L("[Combat] Caster #33: Mutation: Extra Heart 5 on Tester!",23)+L("[Combat] Caster #33: Healing Mist 7 on Tester!",23));
            r.Poll(false);effects.Dismiss(party[1]);
            var updated=effects.Active(zero+30);
            Verify(updated.Count==4 && updated.Any(c=>c.Name=="Haste Concoction" && c.End==zero+36) &&
                !updated.Any(c=>c.Name=="Mutation: Extra Skin") && updated.Any(c=>c.Name=="Healing Mist" && c.End==zero+53),
                "new casts survive stale dismissals, update mutations and distinguish timed Healing Mist");
            effects.Dismiss(updated.First(c=>c.Name=="Tethered Soul"));
            Verify(effects.Active(zero+30).Count==3,"dismiss a consumed timer independently");
            string prefs=Path.Combine(folder,"Options.xml");
            var opt=new Settings{BuffEnabled=true,BuffW=720,BuffH=96,BuffGameW=1920,BuffGameH=1080,BuffX=240,BuffY=25,KeepTargetVisible=false};
            Verify(opt.Save(prefs) && Settings.Read(prefs).HasBuffArea && Settings.Read(prefs).BuffEnabled && !Settings.Read(prefs).KeepTargetVisible,
                "save icon crop independently of the target and preserve waiting preference");
            opt.BuffIcons=false;
            Verify(opt.Save(prefs) && !Settings.Read(prefs).ScanBuffArea && Settings.Read(prefs).HasBuffArea && Settings.Read(prefs).BuffEnabled,
                "timers-only mode survives restart with a saved but disabled crop");
        }
        static void SignalTests(string root){
            var gate=new ScanGate();bool timed;
            int start=gate.Begin(0,out timed);
            Verify(start>0 && gate.Begin(3000,out timed)==0 && !timed,"only one normal scan runs");
            int retry=gate.Begin(3300,out timed);gate.Finish(start);
            Verify(timed && retry>start && gate.Valid(retry) && !gate.Valid(start),"a hung scan is replaced and a late result cannot unlock the new scan");
            gate.Cancel();gate.Finish(retry);int live=gate.Begin(3500,out timed);
            gate.Restart();gate.Finish(live);
            Verify(!gate.Valid(live) && gate.Begin(3501,out timed)>live,"restart immediately discards old scans");
            var sight=new TargetLock();
            sight.Observe("Winter Court Saboteur",true,0,true);
            sight.Observe("Dread Pixie",true,300,true);
            Verify(sight.At(300)=="Dread Pixie","two agreeing name passes acquire and switch on the first scan");
            sight.Clear();sight.Observe("Dread Pixie",true,300);
            sight.Observe(null,false,600);sight.Observe(null,false,900);sight.Observe("Dread Pixie",true,1800);
            Verify(sight.At(1800)=="Dread Pixie","reacquire across intermittent blank frames");
            var h=new Hunt();
            const string stamp="26-12-25 04:25:07";
            foreach(var name in new[]{"Pixie","Dread Pixie","Gloamroot"})
                h.Combat("Test on "+name+" #1304409! Dmg: 6307 health",stamp);
            Verify(Hunt.ChooseName("Pixie","Dread Pixie",null,null)=="Dread Pixie" &&
                Hunt.ChooseName("Dread Pixie","Pixie",null,null)=="Dread Pixie" &&
                h.ReadName(new[]{"Dread","Pixie"})=="Dread Pixie" &&
                h.Identify("[Lv 103] Dread Pixie 3,000/5,000 HP")=="Dread Pixie","prefer complete names over fragments in both orders and combine split names");
            string folder=Path.Combine(root,"ChatLogs");Directory.CreateDirectory(folder);
            string file=Path.Combine(root,"Player.log");
            const string line="[09:25:17] UseAbility(Ability(CorruptHate11,9011)): unusableCode = TooFarAway, target = Selectable(Gloamroot, ID1314612)";
            var clock=new DateTime(2026,12,25,9,25,17,DateTimeKind.Utc);
            var abilities=new AbilityFeed();
            File.WriteAllText(file,line+"\r\n");abilities.Poll(folder,h,"Tester",clock,0);
            File.AppendAllText(file,line.Substring(0,66));abilities.Poll(folder,h,"Tester",clock,100);
            Verify(abilities.Recent(h,100)==null,"ignore previous sessions and incomplete ability lines");
            File.AppendAllText(file,line.Substring(66)+"\r\n");abilities.Poll(folder,h,"Tester",clock,300);
            Verify(abilities.Recent(h,300)=="Gloamroot","use exact ability target before damage including out of range");
            abilities.Accept(line.Replace("TooFarAway","NoTarget"),h,"Tester",clock,400);
            abilities.Accept(line.Replace("Gloamroot","Friendly"),h,"Tester",clock,500);
            abilities.Accept(line,h,"Gloamroot",clock,500);
            abilities.Accept(line,h,"Tester",clock.AddSeconds(30),600);
            Verify(abilities.Recent(h,600)==null,"drop no-target and refuse unknown allies, self and stale events");
            abilities.Accept(line,h,"Tester",clock,1000);
            Verify(abilities.Recent(h,9000)==null,"ability hints expire after eight seconds");
            abilities.Accept(line,h,"Tester",clock,9100);
            h.Combat("Strike on Gloamroot #1314612! Dmg: 300 health. (FATALITY!)",stamp);
            Verify(abilities.Recent(h,9200)==null,"a fatal hit ends the matching ability hint");
        }
        static void HuntTests(string root) {
            var cfg=new Settings();
            var hero=new Character("Test","Local");
            var test=hero.Skills["Priest"]=new Skill("Priest",hero.Key,cfg);
            test.Calibrate(cfg,700,1000);
            var grant=new Reward("Priest",100,true);
            Verify(grant.KillsLeft(hero)==3 && new Reward("Priest",99,true).KillsLeft(hero)==4 &&
                new Reward("Priest",500,true).KillsLeft(hero)==1,"kills use per-skill goal, ceil, and at least one kill");
            Verify(!new Reward("Priest",100,false).KillsLeft(hero).HasValue && !new Reward("Priest",0,true).KillsLeft(hero).HasValue &&
                !new Reward("Other",100,true).KillsLeft(hero).HasValue,"no invented counts for regular, empty or missing XP");
            test.Add(1,"26-12-05 17:01:00",350,true,1);
            Verify(test.Current==50 && grant.KillsLeft(hero)==10,"token rollover carries XP into the next kill estimate");
            var lockOn=new TargetLock();
            lockOn.Observe("Wolf",true,0);lockOn.Observe("Wolf",true,320);
            lockOn.Observe(null,false,640);lockOn.Observe(null,false,960);lockOn.Observe("Boar",true,1280);
            Verify(lockOn.At(1800)=="Wolf","missed frames and a single wrong name do not drop the target");
            lockOn.Observe("Boar",true,1900);
            Verify(lockOn.At(1900)=="Boar" && lockOn.At(4899)=="Boar" && lockOn.At(4900)==null,"confirmed switch and time-based expiry");
            lockOn.Observe("New",false,5100);lockOn.Observe("New",false,5400);
            Verify(lockOn.At(5400)==null,"discard short unrecognized text");
            lockOn.Observe("New",false,5700);
            Verify(lockOn.At(5700)=="New","acquire a stable new name");
            string folder=Path.Combine(root,"KillLogs");Directory.CreateDirectory(folder);
            string path=Path.Combine(folder,"Chat-26-12-05.log");
            Func<string,string> hit=enemy=>L("[Combat] Tester: Storm Kick on "+enemy+" #281! Dmg: 2000 health");
            Func<string,string> finish=enemy=>hit(enemy).TrimEnd()+". (FATALITY!)\r\n";
            string rat="Ratkin Mugger";
            string area=L("******* Entering Area: Statehelm");
            File.WriteAllText(path,L(Header)+area+hit(rat)+X("Priest",70000)+X("Endurance",60)+
                L("[JSON:ParagonXP] {\"Skill\":\"FirstAid\",\"XP\":70000,\"NewLevel\":17}")+X("First Aid",70000)+finish(rat)+
                X("Priest",90000)+finish(rat)+X("Priest",85000,true)+finish(rat)+hit("City Slime"));
            var r=new Reader(new Settings {Folder=folder});r.Load();var h=r.Data.Player.Hunt;
            var p=h.Estimate(rat);
            Verify(h.LastHit.Enemy=="City Slime" && h.Recorded==3 && p.Samples==3 && p.Area=="Statehelm" &&
                p.Gains.Single(x=>x.Skill=="Priest").XP==85000 && p.Gains.Single(x=>x.Skill=="Endurance").XP==60 &&
                h.LastKill.Enemy==rat && h.LastKill.Gains.Single().XP==85000 && r.Data.Awards==5,"learn historical hits, per-skill medians and credited awards without re-counting JSON");
            Verify(h.Identify("Ratkin Mugger Lv 105")==rat && h.Identify("Ratldn Mugger")==rat && h.Identify("Ratkin Mugger #281")==rat &&
                h.Identify("Unrelated name")==null && h.Estimate("City Slime").Samples==0,"recognize known targets, avoid attributing XP to an unknown target");
            string attack=finish("City Slime");
            File.AppendAllText(path,X("Priest",103000)+attack.Substring(0,30));r.Poll(false);
            Verify(h.LastKill.Enemy==rat,"do not match an incomplete fatality");
            File.AppendAllText(path,attack.Substring(30));r.Poll(false);
            Verify(h.LastKill.Enemy=="City Slime" && h.LastKill.Gains.Single().XP==103000 && h.LastHit==null,"complete kill can span tail reads");
            File.AppendAllText(path,X("Priest",1)+X("Priest",2)+finish("Doubtful")+X("Priest",23,false,3)+finish("Late")+
                X("Priest",400)+L("[Combat] Someone: Storm Kick on City Slime #267! Dmg: 2000 health. (FATALITY!)")+finish("Another")+
                L("[Party] Tester: You earned 300 Prodigy XP in Priest.")+finish("Chat"));
            r.Poll(false);
            Verify(h.Recorded==4 && h.LastKill.Gains.Count==0 && h.Estimate("Doubtful").Samples==0 && h.Estimate("Late").Samples==0,
                "reject duplicate-skill batches, stale awards, other players and pasted chat");
            File.AppendAllText(path,L("[Status] You earned 451 XP and reached level 27 in Archery.")+
                L("[Combat] Tester: Shot on Basilisk #912 (CRIT!) Dmg: 3100 armor (FATALITY!)"));
            r.Poll(false);
            Verify(h.LastKill.Enemy=="Basilisk" && !h.LastKill.Gains.Single().Prodigy && h.LastKill.Gains.Single().XP==451 &&
                !r.Data.Player.Skills.ContainsKey("Archery"),"regular combat XP remains separate from Prodigy bars");
            File.AppendAllText(path,L("****** Entering Area: Serbule"));r.Poll(false);
            Verify(h.LastHit==null && h.LastKill==null && h.Estimate(rat).Area==null && h.Estimate(rat).Samples==3,"clear live target on zoning and label cross-area fallback");
            for(int i=1;i<=12;i++)File.AppendAllText(path,X("Priest",i*10)+finish(rat));
            r.Poll(false);p=h.Estimate(rat);
            Verify(p.Samples==8 && p.Area=="Serbule" && p.Gains.Single().XP==85,"prefer only the latest eight kills in the current area");
            File.AppendAllText(path,L(Header.Replace("Tester","Alt")));r.Poll(false);
            Verify(r.Data.Player.Hunt.Estimate(rat).Samples==0,"enemy histories are character specific");
            File.AppendAllText(path,L(Header)+area);r.Poll(false);
            Verify(r.Data.Player.Hunt.LastKill==null && r.Data.Player.Hunt.Estimate(rat).Samples==3,"return to previous character without replaying old kill popup");
            var saved=new Settings{TargetEnabled=true,NameX=50,NameY=100,NameW=240,NameH=24,GameW=1920,GameH=1080,CardX=200,CardY=215};
            string file=Path.Combine(root,"hud.xml");
            Verify(saved.Save(file) && Settings.Read(file).HasNameArea && Settings.Read(file).TargetEnabled && Settings.Read(file).CardY==215,"remember name area and card placement");
        }
        static void ThresholdTests(string root) {
            var options=new Settings();
            int t;
            Verify(options.ActiveThreshold==900 && options.ShowAtText=="90","default to automatic visibility at 90%");
            Verify(Settings.TryThreshold("95.5%",out t) && t==955 && Settings.TryThreshold("89,9",out t) && t==899 &&
                !Settings.TryThreshold("0",out t) && !Settings.TryThreshold("100",out t) && !Settings.TryThreshold("89.95",out t) &&
                !Settings.TryThreshold("invalid",out t),"fractional input, range and precision validation");
            var d=new Ledger(options);
            const string stamp="26-12-25 01:00:00";
            d.Parse(Header,1,stamp);
            d.Parse("[Status] You earned 225,000 Prodigy XP in Endurance.",2,stamp);
            d.Parse("[Status] You earned 224999999 Prodigy XP in Priest.",3,stamp);
            d.Parse("[Status] You earned 200,000 Prodigy XP in Bard.",4,stamp);
            d.Parse("[Status] You earned 500 Prodigy XP in First Aid.",5,stamp);
            var ch=d.Player;
            var priest=ch.Skills["Priest"];var end=ch.Skills["Endurance"];var bard=ch.Skills["Bard"];
            bard.Pref.Pinned=true;
            var list=new ThresholdList();
            Verify(list.Update(ch,900) && list.Rows(3,2).SequenceEqual(new[]{end}) && priest.PercentText=="≥89.9%",
                "Endurance qualifies at 225,000 while a skill one XP short stays below");
            Verify(list.Rows(0,2).Count==3 && list.Rows(1,2).SequenceEqual(new[]{bard}) &&
                list.Rows(2,2).Count==4 && !end.Pref.Pinned,"unstarred threshold skills stay out of Pinned");
            end.Pref.Pinned=true;
            Verify(!list.Rows(1,2).Contains(end) && end.UpdateAlert(options) && end.Unread && end.Pref.Pinned,
                "a starred threshold skill moves columns with its star preserved and a new dot");
            end.Acknowledge();end.Pref.Pinned=false;
            Verify(!end.UpdateAlert(options) && !end.Unread,"reading an alert does not re-arm in the same cycle");
            d.Parse("[Status] You earned 1 Prodigy XP in Priest.",6,stamp);
            Verify(list.Update(ch,900) && list.Rows(3,2).SequenceEqual(new[]{priest,end}) && priest.PercentText=="≥90.0%" &&
                list.Rows(0,2).Count==3 && list.Rows(1,2).Count==1 && priest.UpdateAlert(options) && priest.Unread,
                "crossing is inclusive, promoted and deduplicated");
            d.Parse("[Status] You earned 24,000 Prodigy XP in Endurance.",7,stamp);
            Verify(!list.Update(ch,900) && list.Rows(3,2).First()==priest && !end.UpdateAlert(options) && !end.Unread,
                "no repeated red dots, scrolling or rearranging on continued gains");
            var ackFile=Path.Combine(root,"alerts.xml");
            Verify(options.Save(ackFile),"write threshold acknowledgments");
            var savedAlerts=Settings.Read(ackFile);
            var restored=new Skill("Endurance",ch.Key,savedAlerts);restored.Add(7,stamp,249000,false,1);
            Verify(!restored.UpdateAlert(savedAlerts) && !restored.Unread &&
                new Skill("Priest",ch.Key,savedAlerts).Unread && !new Skill("Priest","Other @ Local",savedAlerts).Unread,
                "both read and unread alerts persist independently by character");
            restored.Add(11,stamp,230000,true,1);
            Verify(restored.UpdateAlert(savedAlerts) && restored.Unread,"new cycle re-arms after offline rollover even if already over threshold");
            d.Parse("[Status] You earned 25,000,007 Prodigy XP in Priest and gained a Prodigy Token.",8,stamp);
            list.Update(ch,900);
            Verify(priest.UpdateAlert(options) && priest.Unread && !priest.Pref.AlertLive,"retain a past alert until explicit acknowledgment");
            priest.Acknowledge();
            Verify(priest.Current==7 && !list.Rows(1,2).Contains(priest) && !list.Rows(3,2).Contains(priest) &&
                list.Rows(0,2).Contains(priest),"rollover clears auto-show without hiding an active skill from Recent");
            bard.Calibrate(options,9550,10000);
            Verify(list.Update(ch,955) && list.Rows(1,2).Count==0 && list.Rows(3,2).Contains(bard),"custom target and threshold also move starred skills");
            bard.Calibrate(options,9549,10000);
            list.Update(ch,955);
            Verify(!list.Rows(3,2).Contains(bard) && list.Rows(1,2).Contains(bard),"manual corrections are immediate and preserve permanent pins");
            list.Update(ch,0);
            Verify(list.Rows(1,2).SequenceEqual(new[]{bard}) && list.Rows(0,2).Count==2,"disable restores normal views");
            list.Update(ch,900);
            d.Parse(Header.Replace("Tester","Other"),9,stamp);
            list.Update(d.Player,900);
            Verify(list.Rows(3,2).Count==0 && list.Rows(1,2).Count==0,"new character cannot inherit threshold matches");
            options.ThresholdViews.Add(ch.Key);options.ShowAtTenths=955;
            string file=Path.Combine(root,"threshold.xml");
            Verify(options.Save(file) && Settings.Read(file).ActiveThreshold==955 && Settings.Read(file).ThresholdViews.Contains(ch.Key),"custom percentage and threshold-only tab survive restart");
            options.AutoShow=false;
            Verify(options.Save(file) && Settings.Read(file).ActiveThreshold==0 && Settings.Read(file).ShowAtText=="95.5","disabled state preserves the last chosen percentage");
        }
        static void RateTests(string root) {
            var options=new Settings();
            var d=new Ledger(options);
            var start=new DateTime(2026,12,23,23,50,0);
            Func<int,DateTime> at=seconds=>start.AddSeconds(seconds);
            Func<int,string> stamp=seconds=>at(seconds).ToString("yy-MM-dd HH:mm:ss",System.Globalization.CultureInfo.InvariantCulture);
            d.Parse(Header,1,stamp(0));
            d.Parse("[Status] You earned 1,000,000 Prodigy XP in Priest.",2,stamp(60));
            d.Parse("[Status] You earned 100 Prodigy XP in Endurance.",3,stamp(120));
            d.Parse("[Status] You earned 200000 XP in Priest.",4,stamp(140));
            var a=d.Player.Skills["Priest"];
            var b=d.Player.Skills["Endurance"];
            var p=a.Measure(d,at(150),15);
            Verify(p.Seconds==150 && p.XP==1000000 && p.PerHour==24000000 && b.Measure(d,at(150),15).PerHour==2400,"independent rates use elapsed login time and only Prodigy XP");
            a.Calibrate(options,249000000,250000000);
            p=a.Measure(d,at(150),15);
            Verify(p.EtaSeconds==150 && p.PerHour==24000000,"manual balance changes ETA without counting as income");
            Verify(a.Measure(d,at(300),15).PerHour==12000000,"idle time lowers a growing average");
            d.Parse("[Status] You earned 1,500,000 Prodigy XP in Priest and gained a Prodigy Token.",5,stamp(360));
            p=a.Measure(d,at(360),5);
            Verify(a.Current==500000 && p.XP==1500000 && p.PerHour==18000000 && p.EtaSeconds==49900,"award on left boundary expires and token excess carries into the next ETA");
            Verify(a.Measure(d,at(360),15).XP==2500000 && a.Measure(d,at(360),0).PerHour==25000000,"switching rate periods preserves older awards");
            d.Parse("[Status] You earned 800,000 Prodigy XP in Priest.",6,stamp(620));
            d.Parse("[Status] You earned 2,000,000 Prodigy XP in Priest.",7,stamp(620));
            p=a.Measure(d,at(990),15);
            Verify(p.Seconds==900 && p.XP==4300000 && p.PerHour==17200000 && a.Measure(d,at(990),60).XP==5300000,"rolling rates across midnight and simultaneous grants");
            p=a.Measure(d,at(1520),15);
            Verify(p.XP==0 && p.PerHour==0 && double.IsNaN(p.EtaSeconds),"no stale ETA after the last award expires");
            d.Parse("***** Logged Out",8,stamp(1550));
            Verify(a.Measure(d,at(1600),0).Seconds==0,"offline rates suppressed");
            d.Parse(Header,9,stamp(1600));
            Verify(a.Measure(d,at(1601),0).XP==0,"no prior login XP leakage");
            d.Parse("[Status] You earned 1,000 Prodigy XP in Priest.",10,stamp(1601));
            Verify(a.Measure(d,at(1660),5).PerHour==60000,"restart baseline uses current login only");
            string file=Path.Combine(root,"legacy.xml");
            File.WriteAllText(file,"<Settings><Recent>7</Recent><Skills><SkillSetting><Name>Priest</Name><Player>Tester @ Local</Player><Pinned>true</Pinned><AnchorXP>47000</AnchorXP></SkillSetting></Skills></Settings>");
            var loaded=Settings.Read(file);
            Verify(loaded.RateMinutes==15 && loaded.Recent==7 && loaded.Skills[0].Pinned && loaded.Skills[0].AnchorXP==47000,"version 1 settings and pins survive upgrade");
            Verify(loaded.TargetAlpha==100 && loaded.CombatAlpha==100,"legacy preferences preserve full opacity on both floating windows");
            loaded.TargetAlpha=37;loaded.CombatAlpha=82;loaded.Alpha=74;
            Verify(loaded.Save(file),"save separate window opacities");
            var restored=Settings.Read(file);
            Verify(restored.TargetAlpha==37 && restored.CombatAlpha==82 && restored.Alpha==74 &&
                restored.Skills[0].Pinned && restored.Skills[0].AnchorXP==47000,"three opacity settings and synced XP survive restart");
            loaded.TargetAlpha=-1;loaded.CombatAlpha=300;
            Verify(loaded.Save(file) && Settings.Read(file).TargetAlpha==10 && Settings.Read(file).CombatAlpha==100,
                "out-of-range overlay settings stay visible");
            loaded.RateMinutes=0;
            Verify(loaded.Save(file) && Settings.Read(file).RateMinutes==0,"full login preference survives restart");
        }
        static void Test(string root) {
            string logs=Path.Combine(root,"ChatLogs"),reports=Path.Combine(root,"Reports");
            Directory.CreateDirectory(logs);Directory.CreateDirectory(reports);
            RateTests(root);
            ThresholdTests(root);
            HuntTests(root);
            string p=Path.Combine(logs,"Chat-26-12-05.log"), sheet=Path.Combine(reports,"Character_Tester_Local.json");
            string json=@"{ 'Report':'CharacterSheet', 'Character':'Tester', 'ServerName':'Local', 'Timestamp':'"+new DateTime(2026,12,5,17,1,3,DateTimeKind.Local).ToUniversalTime().ToString("u")+@"', 'MostRecentArea':'AreaTestZone', 'Skills':{ 'Priest':{ 'Level':110,'BonusLevels':10,'XpTowardNextLevel':0,'XpNeededForNextLevel':-1 }, 'FirstAid':{'Level':104,'BonusLevels':4,'ProdigyXpTowardNextLevel':42000, 'ProdigyXpNeededForNextLevel':250000000}}}";
            File.WriteAllText(sheet,json.Replace('\'','"'));
            File.WriteAllText(p,L(Header)+X("Priest",249999980)+L("[Party] You earned 123 Prodigy XP in Fake.")+L("[Status] You earned 100 XP in Pig.")+X("First Aid",1500,false,1)+X("First Aid",450,false,4)+X("Endurance",60)+X("Priest",35,true),Encoding.UTF8);
            var opt=new Settings {Folder=logs};var r=new Reader(opt);r.Load();
            var ch=r.Data.Player;
            var a=ch.Skills["Priest"];var b=ch.Skills["First Aid"];
            Verify(ch.Skills.Count==3 && r.Data.Awards==5 && ch.Skills["Endurance"].Target==250000,"separate skills and filter non-Prodigy and chat");
            Verify(a.Low==15 && a.High==34 && a.Tokens==1 && a.SheetData.Level==110,"keep token overflow and ignore ordinary capped XP");
            Verify(b.Current==42450 && b.FromSheet && b.Exact,"replay only post-sheet gains, including spaced names");
            Verify(a.SheetData.Capped && !a.FromSheet,"recognize capped sheet skill without assuming zero Prodigy XP");
            var fresh=new Skill("Shield",ch.Key,opt);
            fresh.Calibrate(opt,42000000,250000000);
            fresh.Pref.Pinned=true;
            string half=X("Priest",55,false,5);
            File.AppendAllText(p,half.Substring(0,21));
            r.Poll(false);Verify(a.Low==15,"incomplete lines wait");
            File.AppendAllText(p,half.Substring(21));r.Poll(false);r.Poll(false);
            Verify(a.Low==70 && a.Total==250000070,"split line counted once");
            a.Pref.Pinned=true;a.Calibrate(opt,249999980,250000000);
            string cfg=Path.Combine(root,"options.xml");Verify(opt.Save(cfg) && opt.Save(cfg),"save and replace preferences");
            File.AppendAllText(p,X("Priest",75,true,6));
            r=new Reader(Settings.Read(cfg));r.Load();a=r.Data.Player.Skills["Priest"];
            Verify(a.Pref.Pinned && a.Synced && a.Current==55,"pin, restart and sync across token");
            var past=a.Measure(r.Data,new DateTime(2026,12,5,17,2,0),15);
            Verify(past.XP==250000145 && past.Seconds==60 && past.PerHour==15000008700L,"restart includes earned XP while closed and handles multi-billion rates");
            var pre=r.Data.Player.Skills["Shield"];
            Verify(pre.Pref.Pinned && pre.Synced && pre.Current==42000000,"manual starting balance before the first logged gain");
            File.AppendAllText(p,X("Shield",105));r.Poll(false);
            Verify(pre.Current==42000105 && pre.Synced,"first gain uses saved starting balance");
            File.WriteAllText(sheet,json.Replace("42000","54000").Replace('\'','"'));
            r.Poll(true);Verify(a.Current==55 && a.Synced && r.Data.Player.Skills["First Aid"].Current==54450,"refresh sheet and preserve sync");
            string next=Path.Combine(logs,"Chat-26-12-06.log");
            File.WriteAllText(next,"26-12-06 00:00:01\t[Status] You earned 4,000 Prodigy XP in Priest.\r\n");
            r.Poll(true);Verify(a.Current==4055,"midnight and commas");
            File.AppendAllText(next,L(Header.Replace("Tester","Other"))+X("Priest",45)+L("***** Logged Out")+X("Priest",42));
            r.Poll(true);Verify(r.Data.Player.Skills["Priest"].Current==45 && !r.Data.Online && a.Current==4055,"switch login and reject logged-out awards");
            File.AppendAllText(next,L(Header)+X("Priest",25));r.Poll(false);
            Verify(a.Current==4080 && a.LoginXP==25,"return to character and preserve progress");
            File.WriteAllText(next,"");r.Poll(true);Verify(r.NeedReload,"detect rewritten log");
            a.Clear(opt);Verify(!a.Synced && a.Low==4025,"revert to inferred balances after inconsistent token");
        }
        static void SessionTests(string dir){
            Directory.CreateDirectory(dir);
            var prefs=new Settings{Folder=dir};
            var file=Path.Combine(dir,"Chat-26-12-05.log");
            File.WriteAllText(file,L(Header)+X("Priest",800,false,1)+
                L("[JSON:ParagonXP] {\"Skill\":\"Priest\",\"XP\":800,\"NewLevel\":10}",2)+
                L("[Status] You earned 999 XP in Club.",3)+
                L("*** Entering Area: Serbule",4)+X("Endurance",200,true,5));
            var reader=new Reader(prefs);reader.Load();
            var login=reader.Data.Player.Sessions.Single();
            var at=new DateTime(2026,12,5,17,1,30);
            Verify(login.Live && login.Count==2 && login.XP==1000 && login.Tokens==1,
                "count Prodigy rewards once across zones, excluding ordinary XP and JSON metadata");
            Verify(login.Seconds(at)==30 && LoginSummary.Hourly(login.XP,30)==120000,
                "session pace uses elapsed login time");
            var hero=reader.Data.Player;
            hero.Skills["Priest"].Calibrate(prefs,120000,250000000);
            hero.Skills["Priest"].ApplySheet(new SheetSkill{Current=300000,Target=250000000},at.AddDays(400));
            Verify(login.XP==1000 && login.Rows(SessionSort.XP)[0].XP==800,"manual corrections and reports never count as gains");
            File.AppendAllText(file,X("Priest",200,false,31).TrimEnd());
            reader.Poll(true);Verify(login.XP==1000,"wait for a complete gain before updating the session");
            File.AppendAllText(file,"\r\n"+L("*** Logged Out",40));
            reader.Poll(true);reader.Poll(true);
            Verify(!login.Live && login.Seconds(at.AddDays(2))==40 && login.XP==1200 && login.Rows(SessionSort.XP)[0].XP==1000,
                "logout freezes duration and final gains survive repeated polls");
            Verify(login.Rows(SessionSort.Tokens)[0].Name=="Endurance" && login.Rows(SessionSort.Name)[0].Name=="Endurance",
                "session sorting by XP, tokens and skill name");
            File.AppendAllText(file,L(Header,40)+X("Priest",77,false,40));
            var fresh=new Reader(prefs);fresh.Load();
            var sessions=fresh.Data.Player.Sessions;
            Verify(sessions.Count==2 && sessions[0].XP==77 && sessions[0].Tokens==0 && sessions[1].XP==1200 &&
                sessions[1].Tokens==1 && !sessions[1].Live,"restart rebuilds each login including gains while closed");
            var next=Path.Combine(dir,"Chat-26-12-06.log");
            File.WriteAllText(next,X("Bard",23,false,2).Replace("26-12-05 17:01:02","26-12-06 00:00:02"));
            fresh.Poll(true);
            Verify(sessions.Count==2 && sessions[0].XP==100 && sessions[0].Count==2,"midnight file rotation preserves the session");
            var data=fresh.Data;
            data.Parse("*** Logged In As Tester. Server Other.",91,"26-12-06 00:01:00");
            data.Parse("[Status] You earned 4,000,000,000 Prodigy XP in Priest.",92,"26-12-06 00:01:10");
            Verify(data.Player.Sessions.Single().XP==4000000000L && !sessions[0].Live && sessions[0].XP==100 &&
                !sessions[0].Seconds(at).HasValue,"separate servers, 64-bit XP and missing logout with unknown duration");
            data.Parse(Header,93,"26-12-06 00:02:00");
            Verify(data.Player.Sessions==sessions && sessions[0].Count==0 && sessions[0].XP==0 && sessions[1].XP==100,
                "empty login never borrows old skill totals");
            for(int i=0;i<LoginSummary.HistoryLimit+2;i++){
                data.Parse(Header,94+i*2,"26-12-06 00:02:00");
                data.Parse("[Status] You earned "+(i+1)+" Prodigy XP in Shield.",95+i*2,"26-12-06 00:02:00");
            }
            Verify(sessions.Count==LoginSummary.HistoryLimit && sessions.Last().XP==3 &&
                sessions.First().XP==LoginSummary.HistoryLimit+2,"bound recent login history even at identical timestamps");
        }
        static void ManualSessionTests(string dir){
            Directory.CreateDirectory(dir);
            var file=Path.Combine(dir,"Chat-26-12-05.log");
            var settings=Path.Combine(dir,"session-settings.xml");
            var prefs=new Settings{Folder=dir};
            File.WriteAllText(file,L(Header)+X("Priest",800,true,10)+X("Endurance",200,false,10));
            var reader=new Reader(prefs);reader.Load();
            var data=reader.Data;
            var history=data.Player.Sessions;
            var original=history.Single();
            var instant=new DateTime(2026,12,5,17,1,10);
            var priest=data.Player.Skills["Priest"];
            priest.Pref.Pinned=true;priest.Calibrate(prefs,2345,250000000);
            var sessionId=data.Session;
            var loginTime=data.LoginSecond;
            var beforeRevision=data.Clock.Revision;
            Verify(!data.NewSession(instant,()=>false) && original.Live && history.Count==1 &&
                prefs.SessionStarts.Count==0 && original.XP==1000,"preserve totals and history on a failed settings write");
            Verify(data.NewSession(instant,()=>prefs.Save(settings)) && history.Count==2 && history[0].Live &&
                history[0].XP==0 && history[0].Tokens==0 && history[0].Count==0 && history[0].Seconds(instant)==0 &&
                original.Seconds(instant.AddHours(2))==10 && original.Tokens==1,"end the old session and reset the new one in place");
            Verify(data.Session==sessionId && data.LoginSecond==loginTime && data.Online && data.Clock.Revision==beforeRevision &&
                priest.Current==2345 && priest.Pref.Pinned && priest.LoginTokens==1 && priest.Measure(data,instant,0).XP==800,
                "manual reset preserves login rates, pins, synced balances and combat clock");
            File.AppendAllText(file,X("Priest",25,false,10)+X("Priest",12,false,10)+X("Endurance",92,true,10));
            reader.Poll(true);
            Verify(history[0].XP==129 && history[0].Rows(SessionSort.Name)[1].XP==37 && history[0].Tokens==1 &&
                history[1].XP==1000 && priest.LoginXP==837 && priest.Current==2382,
                "separate same-second awards by log position without carrying old token counts forward");
            Verify(data.NewSession(instant.AddSeconds(5),()=>prefs.Save(settings)) &&
                data.NewSession(instant.AddSeconds(8),()=>prefs.Save(settings)) &&
                history.Count==3 && prefs.SessionStarts.Count==2 && history[1].Seconds(instant)==5,
                "restarting an empty timer avoids empty history and keeps the previous finish time");
            var fresh=new Reader(Settings.Read(settings));fresh.Load();
            history=fresh.Data.Player.Sessions;
            Verify(history.Count==3 && history[0].Manual && history[0].Count==0 && history[0].Seconds(instant.AddSeconds(10))==2 &&
                history[1].XP==129 && history[1].Seconds(instant)==5 && history[2].XP==1000,
                "multiple saved boundaries replay even before the next gain");
            File.AppendAllText(file,X("Bard",51,false,19)+L("*** Logged Out",20));
            fresh=new Reader(Settings.Read(settings));fresh.Load();
            history=fresh.Data.Player.Sessions;
            Verify(history.Count==3 && history[0].XP==51 && history[0].Seconds(instant.AddHours(1))==2 &&
                history[0].Rows(SessionSort.XP)[0].Name=="Bard" && !fresh.Data.NewSession(instant,()=>true),
                "replay awards earned while closed and reject resets after logout");
            File.AppendAllText(file,L(Header,21));fresh.Poll(true);
            Verify(fresh.Data.NewSession(instant.AddSeconds(14),()=>fresh.Data.Options.Save(settings)),
                "start before the first award of a new login");
            File.AppendAllText(file,X("Priest",1,false,24)+L("*** Logged In As Tester. Server Other.",25)+X("Priest",3,false,26));
            fresh=new Reader(Settings.Read(settings));fresh.Load();
            history=fresh.Data.Players["Tester @ Local"].Sessions;
            Verify(history.Count==4 && history[0].XP==1 && history[0].Manual && history[1].XP==51 &&
                fresh.Data.Player.Sessions.Single().XP==3 && !fresh.Data.Player.Sessions[0].Manual,
                "a reset before the first gain is isolated to its character, server and login");
        }
        static void RunTests(string dir){
            Directory.CreateDirectory(dir);
            string file=Path.Combine(dir,"Chat-26-12-05.log"),settings=Path.Combine(dir,"settings.xml");
            var prefs=new Settings{Folder=dir,DailyGoal=5,PauseIdle=true,TokenSound=true,TokenBanner=true};
            var start=new DateTime(2026,12,5,17,1,0);
            const string first="[Combat] Tester: Strike on Red Bat #100! Dmg: 20 health";
            const string last=first+". (FATALITY!)";
            const string rat="[Combat] Tester: Strike on Rat #2! Dmg: 30 health";
            const string dead=rat+". (FATALITY!)";
            File.WriteAllText(file,L(Header)+L("*** Entering Area: Cave")+L(first,2)+L(rat,5)+
                X("Priest",100,false,10)+L(dead,10)+X("Bard",100,true,12)+X("Priest",60,false,12)+
                L("[Status] You earned 750 XP in Archery.",12)+L(last,12)+
                X("Bard",80,false,13)+L(last,13)+X("Priest",123,false,14)+X("Priest",123,false,14)+L(last,14)+
                L("[Status] You earned 500 XP in Archery.",16)+L(dead,16));
            var reader=new Reader(prefs);reader.Load();
            var hero=reader.Data.Player;var run=hero.Sessions.Single();
            var enemies=run.Enemies(EnemySort.PerKill);
            Verify(enemies.Count==2 && enemies[0].Name=="Red Bat" && enemies[0].Kills==2 &&
                enemies[0].XP==240 && enemies[0].PerKill==120 && enemies[1].XP==100,
                "rank multi-skill Prodigy kills and reject ordinary or ambiguous batches");
            var timed=run.Enemies(EnemySort.PerMinute);
            Verify(timed.First().Name=="Rat" && timed[0].PerMinute==1200 && timed[1].PerMinute==960 &&
                timed[1].Timed==1 && timed[1].Seconds==10,"overlapping enemies use distinct fight times and skip one-shot timing");
            File.AppendAllText(file,L("*** Entering Area: Tower",18)+X("Priest",290,true,19)+L(last,19)+
                L(first,20)+L("*** Entering Area: Beach",21)+X("Priest",100,false,23)+L(last,23));
            reader.Poll(true);reader.Poll(true);
            enemies=run.Enemies(EnemySort.PerKill);
            Verify(enemies.Count==4 && enemies[0].Area=="Tower" && !enemies[0].PerMinute.HasValue &&
                enemies.Single(x=>x.Area=="Beach").Timed==0 && run.Enemies(EnemySort.Kills)[0].Area=="Cave",
                "rank by area, reset fight times across zones and count each award once");
            Verify(run.Rename(prefs,hero,"  Tower & Cave  ",()=>prefs.Save(settings)) && run.Name=="Tower & Cave" &&
                !run.Rename(prefs,hero,"Bad",()=>false) && run.Name=="Tower & Cave" &&
                prefs.SessionNames.Single().Name=="Tower & Cave","trim run names and roll back a failed write");
            Verify(reader.Data.NewSession(start.AddSeconds(23),()=>prefs.Save(settings)) &&
                hero.Sessions.First().Rename(prefs,hero,"New run",()=>prefs.Save(settings)),"name a manual run at its starting boundary");
            File.AppendAllText(file,X("Sword",91,true,23)+L(dead,23)+X("Priest",5,false,24));
            reader.Poll(true);
            var replay=Settings.Read(settings);
            Verify(replay.TokenSound && replay.TokenBanner && replay.PauseIdle && replay.DailyGoal==5 &&
                replay.SessionNames.Count==2,"save session names, goal, timing and token options");
            var fresh=new Reader(replay);fresh.Load();fresh.Poll(true);
            var newer=fresh.Data.Player.Sessions[0];var older=fresh.Data.Player.Sessions[1];
            Verify(newer.Name=="New run" && older.Name=="Tower & Cave" && !older.Live && newer.Live &&
                older.Enemies(EnemySort.PerKill).Count==4 && newer.Enemies(EnemySort.PerMinute).Single().XP==91 &&
                newer.Enemies(EnemySort.PerKill).Single().Timed==0,"restore names and credit the right session across a same-second reset and replay");
            var pairs=newer.Compare(older);
            Verify(pairs.Count==3 && pairs[0].Name=="Sword" && pairs[0].Earlier.XP==0 && pairs[0].Current.Tokens==1 &&
                pairs[1].Name=="Priest" && pairs[1].Current.XP==5 && pairs[1].Earlier.Tokens==1 &&
                pairs[2].Current.XP==0 && pairs[2].Earlier.XP==180,"comparison includes gained, shared and missing skills with their tokens");
            Verify(newer.Rename(replay,fresh.Data.Player,"",()=>true) && newer.Name=="" && replay.SessionNames.Single().Name==older.Name,
                "clear one run name without removing the other");
            var days=fresh.Data.Player.Days.Ending(start,28);
            Verify(days.Length==28 && days.Take(27).All(d=>d.XP==0) && days.Last().XP==newer.XP+older.XP &&
                days.Last().Tokens==3,"daily totals combine runs, fill missing dates and exclude ordinary awards");
            var data=fresh.Data;
            DateTime idleAt=start.AddSeconds(324);
            Verify(!newer.Paused(idleAt.AddSeconds(-1)) && newer.Paused(idleAt) &&
                newer.Seconds(start.AddSeconds(644),true)==301 && newer.Seconds(start.AddSeconds(644))==621,
                "optional pause caps a quiet interval after five minutes without changing wall time");
            data.Parse(first,5100,"26-12-05 17:11:44");
            Verify(!newer.Paused(start.AddSeconds(650)) && newer.Seconds(start.AddSeconds(650),true)==307,
                "a logged hit resumes the clock without adding back idle time");
            data.Parse("[Status] You earned 61 Prodigy XP in Sword.",5101,"26-12-05 17:21:44");
            data.Parse(last,5102,"26-12-05 17:21:44");
            Verify(newer.Seconds(start.AddSeconds(1248),true)==605 && newer.XP==157 &&
                newer.Enemies(EnemySort.PerMinute).All(x=>x.Timed==0),"a Prodigy award resumes timing and stale hits cannot inflate fight duration");
            data.Parse("*** Logged Out",5103,"26-12-05 17:41:44");
            Verify(newer.Seconds(start.AddDays(1),true)==901 && newer.Seconds(start.AddDays(1))==2421 &&
                !newer.Paused(start.AddDays(1)),"freeze active and elapsed duration at logout");
            data.Parse(Header,5104,"26-12-05 23:59:58");
            data.Parse("[Status] You earned 9 Prodigy XP in Priest and gained a Prodigy Token.",5105,"26-12-05 23:59:59");
            data.Parse("[Status] You earned 5 Prodigy XP in Priest and gained a Prodigy Token.",5106,"26-12-06 00:00:00");
            var week=data.Player.Days.Ending(start.AddDays(1),7);
            Verify(week[5].Tokens==4 && week[6].Tokens==1 && week[6].XP==5 && data.Player.Sessions[0].Tokens==2,
                "midnight resets daily progress while the session continues");
            for(int i=0;i<25;i++)data.Parse(Header,5200+i,"26-12-06 00:01:01");
            Verify(data.Player.Days.Ending(start.AddDays(1),7)[5].Tokens==4,"calendar survives the 20-run navigation limit");
            data.Parse(Header.Replace("Local","Other"),5300,"26-12-06 00:02:00");
            Verify(data.Player.Days.Ending(start.AddDays(1),28).All(x=>x.XP==0) && data.Player.Sessions.Single().Name=="",
                "keep daily data and run names separate across servers");
        }
        static void FarmingTests(string root){
            var folder=Path.Combine(root,"ChatLogs");
            Directory.CreateDirectory(folder);
            string file=Path.Combine(folder,"Chat-26-12-05.log"),xml=Path.Combine(root,"farm.xml");
            const string gain="[Status] You earned ";
            var start=new DateTime(2026,12,5,17,1,0);
            long t=start.Ticks/TimeSpan.TicksPerSecond;
            var opt=new Settings{Folder=folder};
            File.WriteAllText(file,L(Header)+L("*** Entering Area: Farm")+
                L(gain+"1 XP in Cow.",1)+L(gain+"1,000 XP and reached level 25 in Foraging.",2)+
                L("[JSON:EarnedXP] {\"Skill\":\"Mycology\",\"XP\":50,\"NewLevel\":16}",3)+
                L(gain+"50 XP in Mycology!",3)+L("[Party] You earned 100 XP in Cooking.",4)+L(gain+"0 XP in Cooking.",4));
            var reader=new Reader(opt);reader.Load();
            var data=reader.Data;var ch=data.Player;
            Verify(data.RegularAwards==3 && data.Awards==0 && ch.Regular.Sessions[0].XP==1051 && ch.Skills.Count==0 &&
                ch.Levels("Mycology").Regular==16 && ch.Levels("Foraging").Regular==25 && !ch.Regular.Earned.ContainsKey("Cooking"),
                "ordinary gains include short lines, trades and level-ups, ignoring chat, zero and duplicate metadata");
            var harvest=ch.Regular.Earned["Foraging"];
            Verify(harvest.Rate(data,t+60,5)==60000 && harvest.Rate(data,t+303,5)==0 &&
                harvest.Since(t)==1000 && harvest.Since(t+2)==0,"regular rates age out and sheet deltas start strictly after the report");
            Verify(data.NewSession(start.AddSeconds(5),()=>true) && ch.Views.All(v=>v.Sessions.Count==2 && v.Sessions[0].Manual),
                "regular-only manual reset splits all views together");
            File.AppendAllText(file,L(gain+"20 XP in Foraging.",6)+X("Cow",40,true,7)+X("Endurance",500,false,8));
            reader.Poll(true);
            Verify(ch.Sessions[0].XP==540 && ch.Regular.Sessions[0].XP==20 && ch.Combined.Sessions[0].XP==560 &&
                ch.Combined.Sessions[0].Tokens==1 && !ch.Leveling("Cow") && ch.Leveling("Foraging") &&
                ch.Regular.Earned["Foraging"].Login==1020,"graduated skills retain their leveling history without duplicating the live bar");
            var skill=ch.Skills["Endurance"];
            skill.Calibrate(opt,249800,250000);skill.SetGoal(opt,2,true);
            Verify(skill.GoalETA(data,start.AddSeconds(10),5)==5004,"goal ETA counts the partial bar and remaining whole tokens");
            var profile=new PinProfile{Name="Harvest",Player=ch.Key,Pins={"Foraging","Endurance"}};
            opt.Profiles.Add(profile);
            Verify(profile.Apply(ch,opt) && profile.Matches(ch,opt) && !profile.Apply(new Character(ch.Name,"Other"),opt) &&
                !ch.Skills.ContainsKey("Foraging"),"mixed pins are scoped to their owner and leave regular skills out of Prodigy");
            Verify(ch.Regular.Sessions[0].Rename(opt,ch,"Harvest run",()=>true) && ch.Views.All(v=>v.Sessions[0].Name=="Harvest run") &&
                opt.Save(xml),"session name and settings survive switching XP views");
            File.AppendAllText(file,X("Endurance",300,true,12)+L("*** Entering Area: Docks",20)+
                L(gain+"125 XP in Fishing.",21)+L("*** Logged Out",40));
            opt=Settings.Read(xml);reader=new Reader(opt);reader.Load();data=reader.Data;ch=data.Player;
            skill=ch.Skills["Endurance"];
            Verify(skill.GoalDone==1 && skill.Current==100 && opt.Profiles.Single().Matches(ch,opt) &&
                ch.Views.All(v=>v.Sessions[0].Name=="Harvest run" && !v.Sessions[0].Live) &&
                ch.Regular.Sessions[1].XP==1051 && ch.Combined.Sessions[0].XP==985 && ch.Combined.Days.Ending(start,1)[0].XP==2036,
                "replay restores regular reset, name, offline token, balance, mixed presets and daily total once");
            var areas=ch.Combined.Areas.Rank(t+80,null,true);
            Verify(areas.Count==2 && areas[0].Name=="Farm" && areas[0].Seconds==20 && areas[0].XP==1911 &&
                areas[0].TokenRate==360 && areas[1].Rate==22500 && ch.Regular.Areas.Rank(t+80,"Fishing",false).Single().Name=="Docks",
                "area visits cross manual splits, separate modes and stop at logout");
            skill.SetGoal(opt,3,false);
            Verify(skill.GoalDone==1 && double.IsNaN(skill.GoalETA(data,start.AddMinutes(1),5)),"editing a goal retains credit and offline ETA is unknown");
            skill.SetGoal(opt,1,true);
            Verify(skill.GoalDone==0 && skill.Pref.GoalAfter==skill.LastId,"restarting a goal moves the replay boundary");
            var live=new Ledger(new Settings());long id=0;
            Action<int,string> log=(sec,line)=>live.Parse(line,++id,start.AddSeconds(sec).ToString("yy-MM-dd HH:mm:ss",System.Globalization.CultureInfo.InvariantCulture));
            log(0,Header);log(1,"*** Entering Area: Lost");log(2,gain+"40 XP in Cooking.");
            log(10,Header);log(11,"*** Entering Area: Lodge");log(12,gain+"70 XP in Cooking.");log(15,gain+"55 XP in Cooking.");
            var book=live.Player.Regular;
            Verify(book.Areas.Rank(t+21,null,false).Single().Rate==45000 && book.Earned["Cooking"].Login==125 &&
                book.Earned["Cooking"].Total==165,"unfinished visits are discarded at login and active rates use elapsed time");
            var current=book.Sessions[0];
            Verify(!current.FirstFive(book,t+309) && current.FirstFive(book,t+310) && book.Best("Cooking")==125 &&
                !current.FirstFive(book,t+311),"first complete five-minute window counts sparse gains once");
            log(320,gain+"160 XP in Cooking.");log(320,gain+"40 XP in Cooking.");log(330,gain+"30 XP in First Aid.");
            var points=current.Trend("Cooking").Points(t+330,5);
            Verify(points.Length==121 && points[120]==12000 && points[0]==7500 && book.Best("Cooking")==200 &&
                book.BestFive==230 && current.Trend(null).Points(t+390,60).Last()==0,
                "graphs group same-second XP, expire old points and preserve individual five-minute bests");
            var trace=new LoginSummary.Trace();
            for(int i=0;i<9900;i++)trace.Add(t+i,10,t);
            Verify(trace.Points(t+9899,60).All(p=>p==36000) && trace.Peak==3000,"bounded graph retains a full hour plus the leading minute");
            string reports=Path.Combine(root,"Reports");
            Directory.CreateDirectory(reports);
            File.WriteAllText(Path.Combine(reports,"Character_Tester_Local.json"),
                ("{'Report':'CharacterSheet','Character':'Tester','ServerName':'Local','Timestamp':'2026-12-05 17:01:42Z','Skills':{"+
                "'Gardening':{'Level':35,'XpTowardNextLevel':4321,'XpNeededForNextLevel':9000},"+
                "'Endurance':{'Level':110,'BonusLevels':10,'XpTowardNextLevel':0,'XpNeededForNextLevel':-1}}}").Replace('\'','"'));
            reader.CheckSheet(true);
            Verify(ch.Leveling("Gardening") && ch.Report.Skills["Gardening"].RegularXP==4321 &&
                ch.Regular.Earned["Gardening"].Total==0 && !ch.Leveling("Endurance") && ch.Combined.Sessions[0].XP==985,
                "pinnable report-only skills add no XP and capped skills stay out of Skill XP");
        }
        static void UnlockTests(string root){
            string logs=Path.Combine(root,"ChatLogs"),reports=Path.Combine(root,"Reports");
            Directory.CreateDirectory(logs);Directory.CreateDirectory(reports);
            string file=Path.Combine(logs,"Chat-26-12-05.log");
            string sheet=Path.Combine(reports,"Character_Tester_Local.json");
            var prefs=new Settings{Folder=logs};
            File.WriteAllText(file,L(Header)+L("[Status] You earned 125 XP in Cow.")+
                L("[Status] You earned 30 XP in Ice Magic.")+L("[Status] You earned 5 XP in Fishing.")+
                L("[Status] You earned 11 XP in Fire Magic.")+L("[Status] You earned 6 XP in Shield."));
            var reader=new Reader(prefs);reader.Load();var ch=reader.Data.Player;
            ch.Pin("Cow",true,prefs);
            Verify(ch.Leveling("Cow") && !ch.Skills.Any(),"regular skill is pinnable before unlocking");
            string json=@"{'Report':'CharacterSheet','Character':'Tester','ServerName':'Local',
                'Timestamp':'2026-12-05 17:01:01Z','Skills':{
                'Cow':{'Level':108,'BonusLevels':8,'XpTowardNextLevel':0,'XpNeededForNextLevel':-1},
                'IceMagic':{'Level':101,'BonusLevels':11,'XpTowardNextLevel':0,'XpNeededForNextLevel':10000},
                'Fishing':{'Level':115,'BonusLevels':15,'XpTowardNextLevel':0,'XpNeededForNextLevel':-1},
                'FireMagic':{'Level':107,'BonusLevels':7},
                'Shield':{'Level':109,'BonusLevels':10,'XpNeededForNextLevel':-1}}}";
            File.WriteAllText(sheet,json.Replace('\'','"'));reader.CheckSheet(true);
            Verify(!ch.Leveling("Cow") && ch.Skills.Count==1 && ch.Skills["Cow"].NeedsBalance &&
                ch.Select(1,5).Single().Name=="Cow" && ch.Select(2,5).Count==1 && ch.Select(0,5).Count==0,
                "eligible cap moves a pin to Prodigy All before the first Prodigy award");
            Verify(ch.Leveling("Ice Magic") && ch.Leveling("Fishing") && ch.Leveling("Shield") && ch.Leveling("Fire Magic"),
                "bonus levels, unrelated caps, temporary caps and missing fields do not promote skills");
            File.WriteAllText(sheet,json.Replace("'XpNeededForNextLevel':-1","'XpNeededForNextLevel':9000").Replace('\'','"'));
            reader.CheckSheet(true);
            Verify(ch.Leveling("Cow") && ch.Pinned("Cow",prefs),"a confirmed normal bar reverses a sheet-only cap without losing a star");
            File.WriteAllText(sheet,json.Replace('\'','"'));reader.CheckSheet(true);
            File.AppendAllText(file,L("[JSON:ParagonXP] {\"Skill\":\"FireMagic\",\"NewLevel\":0,\"XP\":50}",2));
            reader.Poll(true);
            Verify(!ch.Leveling("Fire Magic") && ch.Skills["Fire Magic"].NeedsBalance && reader.Data.Awards==0 &&
                ch.Regular.Sessions[0].XP==177 && ch.Combined.Sessions[0].XP==177,"rank-only unlock keeps regular session history");
            ch.Skills["Cow"].Calibrate(prefs,750,250000000);
            File.AppendAllText(file,X("Cow",40,false,3)+X("Fire Magic",50,false,4));
            reader.Poll(true);
            Verify(ch.Skills["Cow"].Current==790 && ch.Skills["Fire Magic"].Total==50 &&
                ch.Sessions[0].XP==90 && ch.Combined.Sessions[0].XP==267,"first awards count once after a sheet or rank unlock");
            var replay=new Reader(prefs);replay.Load();ch=replay.Data.Player;
            Verify(ch.Skills["Cow"].Current==790 && ch.Skills["Cow"].Pref.Pinned && ch.Skills.Count==2 &&
                ch.Regular.Earned.Keys.Count(ch.Leveling)==3 && ch.Combined.Sessions[0].XP==267,"replay restores one tab per skill, pins and synced XP");
            replay.Data.Parse(Header.Replace("Tester","Alt"),555,"26-12-05 17:02:00");
            replay.Data.Parse("[Status] You earned 10 XP in Cow.",556,"26-12-05 17:02:01");
            Verify(replay.Data.Player.Leveling("Cow") && !ch.Leveling("Cow"),"a Prodigy unlock stays with its character");
        }
        static void ListTests(string root){
            var settings=new Settings();var data=new Ledger(settings);
            var start=new DateTime(2026,12,5,17,1,0);var now=start.AddMinutes(8);
            long id=0;
            Action<int,string> log=(offset,line)=>data.Parse(line,++id,start.AddSeconds(offset).ToString("yy-MM-dd HH:mm:ss",System.Globalization.CultureInfo.InvariantCulture));
            const string xp="[Status] You earned ";
            log(-600,Header);log(-580,xp+"250 XP in Skinning.");log(-570,xp+"500 Prodigy XP in Bard.");log(-500,"*** Logged Out");
            log(0,Header);log(10,xp+"40,000 Prodigy XP in Endurance.");log(15,xp+"8,000 XP in Cooking.");
            log(340,xp+"12,000 Prodigy XP in Priest.");log(350,xp+"20,000 Prodigy XP in First Aid.");
            log(360,xp+"500 XP in Foraging.");log(390,xp+"2,400 XP in Gardening.");
            var hero=data.Player;
            hero.Skills["First Aid"].Calibrate(settings,125000000,250000000);
            hero.Skills["Priest"].Calibrate(settings,240000000,250000000);
            hero.Skills["Priest"].SetGoal(settings,2,true);
            hero.Report=new Sheet{At=now,Player=hero.Name,Server=hero.Server};
            hero.Report.Skills["Gardening"]=new SheetSkill{Level=45,Name="Gardening",RegularXP=1,RegularTarget=10};
            hero.Report.Skills["Foraging"]=new SheetSkill{Level=27,Name="Foraging",RegularXP=9,RegularTarget=10};
            var prod=settings.ProdigyView;var regular=settings.RegularView;
            Func<string> p=()=>String.Join(",",prod.Apply(hero.Skills.Keys,data,false,now,5));
            Func<string> r=()=>String.Join(",",regular.Apply(hero.Regular.Earned.Keys,data,true,now,5));
            Verify(SkillCategories.Count==189 && Hunt.ProdigySkills.All(n=>SkillCategories.Matches(n,SkillCategory.Combat)),
                "the bundled categories cover the v494 catalog and all Prodigy skills");
            Verify(SkillCategories.Matches("Knife Fighting",SkillCategory.Weapons) &&
                SkillCategories.Matches("Anatomy Bears",SkillCategory.Knowledge) &&
                SkillCategories.Matches("Bear and Bugbear Anatomy",SkillCategory.Knowledge) &&
                SkillCategories.Matches("Lycanthropy",SkillCategory.Forms) &&
                SkillCategories.Matches("Werewolf",SkillCategory.Forms) &&
                SkillCategories.Matches("fIre mAgic",SkillCategory.Magic) &&
                SkillCategories.Matches("Textiles",SkillCategory.Crafting) &&
                SkillCategories.Matches("Textile Creation",SkillCategory.Crafting),
                "category lookup accepts English labels, internal IDs and character sheet names");
            Verify(SkillCategories.Matches("New unknown skill",SkillCategory.Other) &&
                SkillCategories.Matches("New unknown skill",SkillCategory.All) &&
                !SkillCategories.Matches("New unknown skill",SkillCategory.Crafting),
                "unknown skills remain in All and Other");
            prod.Categories=SkillCategory.Support;regular.Categories=SkillCategory.Gathering;
            prod.Sort(SkillOrder.Name);regular.Sort(SkillOrder.Name);
            Verify(p()=="Endurance,First Aid" && r()=="Foraging,Gardening,Skinning","different categories and name sorting work together on each XP tab");
            prod.Categories|=SkillCategory.Combat;
            regular.Categories|=SkillCategory.Crafting;regular.LoginOnly=true;
            Verify(p()=="Bard,Endurance,First Aid,Priest" && r()=="Cooking,Foraging,Gardening",
                "categories are inclusive without duplicates and combine with the login filter");
            regular.Query="cook";
            Verify(r()=="Cooking" && hero.Combined.Sessions[0].XP==82900,"category and search results leave session history intact");
            prod.Reset();regular.Reset();
            prod.Sort(SkillOrder.Gained);regular.Sort(SkillOrder.Rate);
            Verify(p()=="Endurance,First Aid,Priest,Bard" && r()=="Gardening,Foraging,Cooking,Skinning",
                "each dashboard sorts independently by login XP or rolling rate");
            prod.Sort(SkillOrder.Eta);
            Verify(p()=="Priest,First Aid,Bard,Endurance","fastest token first with unavailable times last");
            prod.Sort(SkillOrder.Eta);regular.Sort(SkillOrder.Progress);
            Verify(p()=="First Aid,Priest,Bard,Endurance" && r()=="Foraging,Gardening,Cooking,Skinning",
                "reverse ETA and sort known level percentages ahead of unknown balances");
            regular.Sort(SkillOrder.Level);regular.SpecialOnly=true;prod.SpecialOnly=true;
            Verify(r()=="Gardening,Foraging" && p()=="Priest","level bars and goals use the selected tab's filter");
            regular.Sort(SkillOrder.Name);regular.Sort(SkillOrder.Name);regular.Query=" rAgi ";
            prod.Reset();prod.LoginOnly=true;prod.Sort(SkillOrder.Latest);
            Verify(r()=="Foraging" && p()=="First Aid,Priest,Endurance","search is partial and case insensitive, latest is limited to this login");
            regular.Reset();regular.ActiveOnly=true;prod.ActiveOnly=true;
            Verify(r().Split(',').Length==2 && p()=="First Aid,Priest","active honors the dashboard window for both kinds of XP");
            now=now.AddMinutes(5);
            Verify(p()=="" && r()=="" && hero.Combined.Sessions[0].XP==82900,
                "a rate can age out of a filtered view without new log activity or changing totals");
            var file=Path.Combine(root,"views.xml");
            regular.Query="Keep private";regular.Sort(SkillOrder.Name);
            regular.Categories=SkillCategory.Crafting|SkillCategory.Knowledge;
            prod.Categories=SkillCategory.Magic;
            Verify(settings.Save(file),"save dashboard preferences");
            var read=Settings.Read(file);
            Verify(read.RegularView.Categories==(SkillCategory.Crafting|SkillCategory.Knowledge) &&
                read.ProdigyView.Categories==SkillCategory.Magic,"category selections persist separately on both XP tabs");
            Verify(read.RegularView.Query=="" && read.RegularView.Order==SkillOrder.Name && read.RegularView.Ascending &&
                read.ProdigyView.LoginOnly && read.ProdigyView.Order==SkillOrder.Latest && read.RegularView.ActiveOnly,
                "restore both selections without retaining typed search text");
            regular.Reset();prod.Reset();
            Verify(!prod.Changed && !regular.Changed && r().Split(',').Length==4 && p().Split(',').Length==4,
                "reset restores all skills from the original list");
        }
        static void AdventureTests(string dir){
            var s=Sheet.Parse(@"{
                'Report':'CharacterSheet','Character':'Mira','ServerName':'Local','Timestamp':'2026-12-10 13:00:00Z',
                'MostRecentArea':'AreaSerbule','Skills':{},'ActiveQuests':['Tomb1_CollectSpiderLegs','LaterVersion'],
                'CompletedQuests':['KillPanthers'],'ActiveWorkOrders':['Fishing_Cavefish','Fishing_GrapefishFillets'],
                'CompletedWorkOrders':['Unknown_RatTeeth'],'HangoutDescription':'Listen','HangoutNpc':'Fainor',
                'HangoutSecondsRemaining':240,'TitleIds':[1,2,2],'NPCs':{
                    'NPC_Braigon':{'FavorLevel':'Friends','Favor':465.5,'GiftsThisWeek':4,'CouncilsSpent':350,'VendorResetTime':'2026-12-12 23:34:00Z'},
                    'Unknown':{'FavorLevel':'Custom','VendorResetTime':'bad'}}}".Replace('\'','"'));
            var j=s.Journal;
            Verify(j.Active.Count==2 && j.Titles.Count==2 && j.Completed.Contains("KillPanthers") && j.Delivered.Contains("Unknown_RatTeeth"),
                "character report keeps separate quest and order histories and unique titles");
            Verify(j.Status(Journey.Quest("Fishing_Cavefish"))=="Active" && Journey.Quest("LaterVersion")==null &&
                j.Status(Journey.Quest("Unknown_RatTeeth"))=="Completed","identify work orders by catalog key, preserving unknown keys");
            var npc=j.People["NPC_Braigon"];
            Verify(npc.Reset.Kind==DateTimeKind.Utc && npc.Reset.Hour==23 && npc.Spent==350 && npc.Gifts==4 &&
                j.People["Unknown"].Reset==default(DateTime) && j.People["Unknown"].Fraction<0,"NPC reset timestamps use UTC and tolerate missing fields");
            Verify(Math.Abs(npc.Fraction-165.5/300)<.00001 && npc.Gap==135 && npc.Next=="Close Friends","decimal favor progress is relative to current tier");
            Verify(new Contact{Level="Tolerated",Favor=-50}.Fraction==.5 && new Contact{Level="SoulMates",Favor=4500}.Fraction==1,
                "favor progress includes negative ranks and capped relationships");
            var stock=new GearReport();
            stock.Owned[5011]=1;
            Verify(npc.GiftIdeas(stock).Contains(5011) && !npc.GiftIdeas(null).Any(),"gift ideas require real stock and a positive preference");
            var catalog=Discovery.Data;
            Verify(catalog.Quests.Count(q=>q.Order)==1326 && catalog.Quests.Where(q=>q.Order).All(q=>q.Pay>0 && q.DropArea!="" && q.Goods.Length>0),
                "all 1326 work orders link to delivery zones, reward and item choices");
            Verify(catalog.Quests.Any(q=>q.Previous.Any(k=>Journey.Quest(k)!=null && Journey.Quest(k).Next.Contains(q.Key))) &&
                catalog.People.Any(n=>n.Unlocks.Any(u=>u.Contains("storage slots"))),"quest chains have reverse links and NPCs include favor unlocks");
            var fish=Journey.Quest("Fishing_Cavefish");
            Verify(fish.Pay==968 && fish.Units==10 && fish.DropArea=="Serbule" && fish.Delivery=="Fitz the Boatman","delivery metadata includes recipient and payout");
            stock.Owned[fish.Goods.Single()]=14;
            var deliveries=Delivery.For(new[]{fish,fish},stock).ToList();
            Verify(deliveries[0].Ready && deliveries[1].Missing==6 && Delivery.For(new[]{fish},null).Single().Owned==-1,
                "orders reserve each stack once and distinguish a missing snapshot");
            var d=Delivery.For(new[]{Journey.Quest("Fishing_GrapefishFillets")},stock).Single();
            var r=MaterialPlan.Routes(d.Item).First();
            int runs=d.Batches(r,false);
            Verify(runs>0 && runs*r.Yield(d.Item)>=10 && (runs-1)*r.Yield(d.Item)<10,"order batches round up to guaranteed yield");
            Verify(d.Cost(r,new Market(new CraftProfile()),null)==90,"whole-order cost uses all guaranteed batches, including stock on hand");
            var settings=new Settings();
            Delivery.AddProject(settings.Field.Shopping,"Mira",r,runs+1);
            Delivery.AddProject(settings.Field.Shopping,"Mira",r,runs);
            Verify(settings.Field.Shopping.Single().Quantity==runs+1,"adding the same order preserves a larger shopping list");
            long at=s.At.Ticks/TimeSpan.TicksPerSecond;
            var away=new OfflineClock();
            away.Logout(at-40);away.Login(at+60);away.Logout(at+200);
            Verify(away.Remaining(s,at+250)==130,"hangouts count logged out time after the snapshot only");
            away.Login(at+300);
            Verify(away.Remaining(s,at+500)==80,"hangout timer pauses on login");
            away.Logout(at+510);
            Verify(away.Remaining(s,at+620)==0 && away.Remaining(new Sheet(),at+620)==-1,"hangout completion clamps to zero without inventing missing activities");
            var pref=settings.Field.Adventure("Mira");
            pref.Toggle("Quest",fish.Key,fish.Name);pref.Tasks[0].Done=true;pref.Favorites.Add(npc.Key);pref.VendorAlerts=true;
            settings.Field.StarPages.Add("journal");
            var file=Path.Combine(dir,"adventure.xml");
            Verify(settings.Save(file),"save adventure options");
            var saved=Settings.Read(file).Field;
            Verify(saved.Adventure("Mira").Tasks.Single().Done && saved.Adventure("Mira").VendorAlerts && saved.Adventure("Mira").Favorites.Single()==npc.Key &&
                !saved.Adventure("Other").Tasks.Any() && saved.StarPages.Contains("journal"),"checklist, favorites and alerts round trip with character isolation");
        }
        static void DiscoveryTests(){
            var guide=Discovery.Data;
            Verify(guide.People.Length==345 && guide.Quests.Length==3145 && guide.Skills.Length==189 &&
                guide.Sources.Count==4448 && guide.Rates.All(r=>guide.BySkill.ContainsKey(r.Skill)),
                "offline guide links skills, trainer, quest and recipe catalogs");
            Verify(guide.Sources[113].Any(x=>x.Name=="Fainor" && x.Area=="Serbule") &&
                guide.Sources[1114].Any(x=>x.Item==3154) && guide.Sources[1].Any(x=>x.Npc=="NPC_Braigon") &&
                guide.Lessons.Any(x=>x.Quest==19501) && guide.Taught["NPC_Fainor"].Any(x=>x.Id==113),
                "recipe sources connect to trainers, item books, quests and reverse NPC lookups");
            Verify(guide.People.Any(n=>n.Key=="NPC_Braigon" && n.Gifts.Any(g=>g.Wanted && g.Items.Contains(5011))) &&
                guide.People.Any(n=>n.Abilities.Length>0) && guide.Quests.Single(q=>q.Id==19501).Rewards.Any(x=>x.Contains("Onion Omelet")),
                "gift matches, ability training and named quest rewards survive offline conversion");
            Verify(guide.BySkill["Cooking"].Levels[29]==3360 && guide.BySkill["Tailoring"].Levels[52]==7650,
                "XP per earned level matches the cooking and tailoring tables");
            var rate=guide.ByRecipe[113];
            Verify(rate.Award(40,false)==120 && rate.Award(41,false)==108 && rate.Award(45,false)==108 &&
                rate.Award(46,false)==96 && rate.Award(100,false)==0 && rate.Award(100,true)==480,
                "repeat awards decline in steps and the first award stays intact");
            long[] levels={120,240,260};
            Verify(rate.CraftsTo(levels,0,2,0,0,true)==1 && rate.CraftsTo(levels,0,2,0,0,false)==3 &&
                rate.CraftsTo(levels,0,3,20,120,true)==2 && rate.CraftsTo(levels,0,3,20,120,false)==5 &&
                rate.CraftsTo(levels,0,4,0,0,false)==null && rate.CraftsTo(Enumerable.Repeat(900L,100).ToArray(),95,100,0,0,false)==null,
                "target projection carries XP between levels, counts first crafts once and stops on depleted XP");
            var p=new CraftProfile();var time=new DateTime(2026,7,1);
            var pie=FieldGuide.Data.Recipes[1114];var prices=new Market(p);
            p.Quote(5011,50,time);p.Quote(5011,36.5,time.AddDays(1));p.Quote(6324,175,time);
            var personal=new Market(p);
            Verify(personal.Sale(pie)==350 && personal.Cost(pie)==216.5 && prices.Cost(pie)==210 &&
                personal.Unit(5011)==36.5 && personal.Unit(5001)==prices.Unit(5001) && personal.Sale(new Recipe{RandomCount=1})==null,
                "unit prices override only recorded items, include guaranteed batches and exclude random proceeds");
            for(int i=0;i<53;i++)p.Quote(1,i,time.AddDays(i));
            p.Quote(1,-1,time);p.Quote(1,double.NaN,time);
            Verify(p.Prices.Count(x=>x.Item==1)==50 && new Market(p).Unit(1)==52 && p.Prices.Count(x=>x.Item==5011)==2,
                "price histories retain the last fifty prices per item and reject invalid values");
            var vault=new GearReport();vault.Owned[5011]=3;vault.Stacks[5011]=2;
            vault.Places[5011]=new Dictionary<string,long>{{"Vault",2},{"Inventory",1}};
            var lists=new List<ShoppingList>{new ShoppingList{Recipe=113,Quantity=4},new ShoppingList{Recipe=1114,Quantity=4}};
            var basic=MaterialPlan.Build(lists,vault,p);
            var held=StockRow.From(vault,personal,"Vault",basic.Parts).Single();
            Verify(held.Quantity==2 && held.Stacks==2 && held.Required==8 && held.Total==73 &&
                StockRow.From(vault,personal,"",basic.Parts).Single().Total==109.5,
                "location filter values the selected vault, labels duplicates and preserves shared demand");
            p.BreakDown=true;
            var plan=MaterialPlan.Build(lists,vault,p);
            Verify(plan.Steps.Single(x=>x.Item==5011).Runs==2 && plan.Parts.Single(x=>x.Id==5010).Need==4 &&
                plan.Parts.Single(x=>x.Id==5011).Used==3 && plan.Parts.Single(x=>x.Id==5001).Need==6 &&
                plan.Parts.All(x=>x.Used+x.Missing==x.Need) && !plan.Limited,
                "material breakdown uses stock first, combines sibling recipes and rounds shared batches only once");
            p.Sources.Add(new SourceChoice{Item=5011});
            var buy=MaterialPlan.Build(lists,vault,p);
            Verify(!buy.Steps.Any(x=>x.Item==5011) && buy.Parts.Single(s=>s.Id==5011).Missing==5,
                "buy override preserves uncrafted shortages");
            p.Sources[0].Recipe=1;
            Verify(MaterialPlan.Build(lists,null,p).Steps.Single(x=>x.Item==5011).Runs==3,
                "manual recipe choice plans the full quantity without a storage report");
            var more=lists.Concat(new[]{new ShoppingList{Recipe=1,Quantity=1}}).ToList();
            Verify(MaterialPlan.Build(more,vault,p).Parts.Single(x=>x.Id==5010).Need==6,
                "explicit butter and the batches needed by other projects both reserve milk");
            Verify(guide.Sources[10001].Any(x=>x.Skill=="Fletching" && x.Level==3),"automatic lessons include the skill reward level");
            foreach(var part in pie.Ingredients.Where(i=>i.Id!=5307))vault.Owned[part.Id]=10;
            var book=new CraftBook(new[]{pie,FieldGuide.Data.Recipes[113]},vault,null);
            Verify(book.Find("",p,new CraftFilter{Materials=3}).Single().Recipe==pie,
                "one away counts one missing ingredient type even if multiple units are needed");
        }
        static void CraftTests(){
            DiscoveryTests();
            var sheet=Sheet.Parse((@"{'Report':'CharacterSheet','Character':'Scout','ServerName':'Local','Timestamp':'2026-12-05 12:30:00Z',
                'Skills':{'Cooking':{'Level':40}},'RecipeCompletions':{'Butter':0,'SquashSoup':7,'TurkeyPotPie':-1,'Test':'?'}}").Replace('\'','"'));
            var ch=new Character("Scout","Local"){Report=sheet};
            var all=FieldGuide.Data.Recipes;var butter=all[1];var pie=all[1114];
            Verify(sheet.RecipeCompletions.Count==2 && CraftBook.Count(sheet,butter)==0 && CraftBook.Count(sheet,all[113])==7 &&
                CraftBook.Count(sheet,pie)==-1 && CraftBook.Count(null,pie)==-1,"zero, positive, invalid and unreported craft counts stay distinct");
            var vault=new GearReport();
            vault.Owned[5010]=8;vault.Owned[5001]=9;vault.Owned[12551]=2;
            var empty=new Dictionary<int,int>();
            Verify(CraftBook.Capacity(butter,empty,vault)==2 && CraftBook.Capacity(butter,empty,null)==-1 &&
                CraftBook.Capacity(new Recipe(),empty,vault)==99999,"capacity uses maximum consumption, unknown stock stays unknown and unlimited runs are capped");
            var profile=new CraftProfile();profile.Stars.Add(113);profile.Skills.Add("Cooking");
            var book=new CraftBook(new[]{butter,pie,all[113]},vault,ch);
            Verify(book.Find("bottle of milk",profile,new CraftFilter()).Single().Recipe==butter &&
                book.Find("butter",profile,new CraftFilter{Skill="Cooking"}).Count==2,"recipe search includes products and ingredients across skills");
            Verify(book.Find("",profile,new CraftFilter{Within=true,SkillStars=true}).Single().Recipe.Id==113 &&
                book.Find("",profile,new CraftFilter{Min=40,Max=45}).Single().Recipe==pie &&
                book.Find("",profile,new CraftFilter{Stars=true,History=1}).Single().Made==7,
                "combine favorite skills, required level range, current level and starred crafted filters");
            Verify(book.Find("",profile,new CraftFilter{History=2,Materials=1}).Single().Recipe==butter &&
                book.Find("",profile,new CraftFilter{History=3,Materials=2}).Single().Recipe==pie &&
                new CraftBook(new[]{pie},null,ch).Find("",profile,new CraftFilter{Materials=2}).Count==0,
                "first crafts, missing materials and unreported filters avoid assumptions without an export");
            Verify(book.Find("",profile,new CraftFilter{Sort=2}).First().Recipe==butter &&
                book.Find("",profile,new CraftFilter{Sort=3}).First().Recipe==butter &&
                book.Find("",profile,new CraftFilter{Sort=1}).Last().Recipe==pie &&
                book.Find("",profile,new CraftFilter{Sort=5}).First().Recipe==butter &&
                book.Find("",profile,new CraftFilter{Sort=4}).First().Recipe.BaseCost==new[]{butter,pie,all[113]}.Min(x=>x.BaseCost),
                "catalog sorts by missing, owned, level, skill and estimated material cost");
            var combined=CraftBook.Combined(new[]{new ShoppingList{Recipe=113,Quantity=4},new ShoppingList{Recipe=1114,Quantity=3}},vault);
            Verify(combined.Single(s=>s.Id==5011).Need==7 && combined.Single(s=>s.Id==5001).Used==4,
                "combined list merges shared ingredients and uses whole-craft quantities");
            var tool=all.Values.First(r=>r.Ingredients.Any(p=>p.Id>0 && p.Chance<=0 && p.Durability==0));
            var shared=tool.Ingredients.First(p=>p.Id>0 && p.Chance<=0 && p.Durability==0);
            Verify(CraftBook.Combined(new[]{new ShoppingList{Recipe=tool.Id},new ShoppingList{Recipe=tool.Id}},vault)
                .Single(s=>s.Id==shared.Id && s.Part.Chance<=0).Need==shared.Quantity,"combined reusable tools count once");
            var overlap=new Recipe();
            overlap.Ingredients.Add(new Material{Quantity=1,Chance=1,Options=new[]{1,2}});
            overlap.Ingredients.Add(new Material{Quantity=1,Chance=1,Options=new[]{1,3}});
            vault.Owned[1]=1;vault.Owned[2]=1;
            Verify(CraftBook.Capacity(overlap,empty,vault)==1 &&
                CraftBook.Capacity(overlap,new Dictionary<int,int>{{0,1}},vault)==0,
                "reserve a scarce alternative by moving the flexible ingredient to another stack");
            profile.Visit(-1);profile.Visit(1);profile.Visit(-1);
            Verify(profile.Recent.SequenceEqual(new[]{-1,1}),"recent recipes and items with matching IDs stay separate and move to the front");
        }
        static void GearTests(string directory){
            CraftTests();
            string logs=Path.Combine(directory,"ChatLogs"),reports=Path.Combine(directory,"Reports");
            Directory.CreateDirectory(logs);Directory.CreateDirectory(reports);
            var owner=new Character("Scout","Local");
            const string header="{'Report':'Storage','Timestamp':'2026-12-05 12:30:00Z','Character':'Scout','ServerName':'Local','Items':[";
            string json=(header+"{'TypeID':28107,'StackSize':3},"+
                "{'TypeID':41208,'Name':'Test leggings','Level':110,'Rarity':'Legendary','Slot':'Legs','Value':1150,"+
                "'Durability':0.2,'CraftPoints':0,'IsAugmented':true,'TSysPowers':["+
                "{'Power':'BlastAbilityRange','Tier':13},{'Power':'BardBoostNature','Tier':22},{'Power':'SongOfDiscordBoost','Tier':22}]},"+
                "{'TypeID':41208,'Slot':'Legs'},{'TypeID':28056,'TSysImbuePower':'CombatXPBoost','TSysImbuePowerTier':5}]}").Replace('\'','"');
            Verify(GearReport.Latest(logs,owner)==null && GearReport.Parse(json,new Character("Scout","Other"))==null,
                "missing reports and other servers cannot supply gear details");
            File.WriteAllText(Path.Combine(reports,"Scout_Local_items_2026-12-01-00-00-00Z.json"),json.Replace("Test leggings","Earlier"));
            File.WriteAllText(Path.Combine(reports,"Scout_Local_items_2026-12-05-12-30-00Z.json"),json);
            File.WriteAllText(Path.Combine(reports,"Scout_Local_items_2026-12-06-00-00-00Z.json"),json.Replace("Scout","Other"));
            string stamp=GearReport.Stamp(logs,owner);
            File.WriteAllText(Path.Combine(reports,"Other_Local_items_2026-12-10.json"),json.Replace("Scout","Other"));
            Verify(!String.IsNullOrEmpty(stamp) && GearReport.Stamp(logs,owner)==stamp,"storage polling ignores unrelated characters");
            File.WriteAllText(Path.Combine(reports,"Scout_Local_items_2026-12-07-00-00-00Z.json"),json);
            Verify(GearReport.Stamp(logs,owner)!=stamp,"a new matching storage export triggers a refresh");
            var report=GearReport.Latest(logs,owner);
            var gear=report.Items.First();var item=LootItem.Find(gear.TypeID);
            Verify(report.Count(28107)==3 && report.Count(41208)==2 && report.Places[28107].Values.Single()==3,
                "storage retains non-gear, stacks and locations separately from saved copies");
            var metrics=GearMetric.Compare(gear,report.Items[1]).ToList();
            Verify(metrics.Any(x=>x.Name=="Song of Discord Damage" && x.Left==29.5 && x.Right==0) &&
                metrics.Any(x=>x.Name=="Max Armor" && x.Left==x.Right) && !metrics.Any(x=>x.Name=="Durability"),
                "gear changes include augments and skip unknown durability");
            var guide=FieldGuide.Data;
            Verify(guide.Recipes.Count==5152 && guide.Making(5011).Any(x=>x.Yield(5011)==3) && guide.Sources.Count>1000,
                "load offline recipes, outputs and acquisition sources");
            var supply=Supply.List(guide.Recipes[1],3,new System.Collections.Generic.Dictionary<int,int>(),report);
            Verify(supply[0].Need==6 && supply[0].Missing==6 && supply[2].Need==3,"material list scales batches and optional consumption");
            var blend=new Recipe();
            blend.Ingredients.Add(new Material{Quantity=3,Chance=1,Options=new[]{28107,41208}});
            blend.Ingredients.Add(new Material{Quantity=2,Chance=1,Id=28107});
            blend.Ingredients.Add(new Material{Quantity=1,Chance=0,Id=41208});
            supply=Supply.List(blend,1,new System.Collections.Generic.Dictionary<int,int>(),report);
            Verify(supply[0].Missing==1 && supply[1].Missing==0 && supply[2].Missing==0 && supply[2].Part.Needed(7)==1,
                "pool alternatives only after reserving fixed stacks and reusable tools");
            Verify(gear.Name=="Test leggings" && report.Items.Count==3 && report.Items[1].Name==item.Name &&
                gear.Durability==.2 && gear.Value==1150 && gear.CraftPoints==0 && !report.Items[1].CraftPoints.HasValue,
                "latest matching storage export keeps distinct copies, zeroes and unknown values separate");
            Verify(item.Effects.Contains("101~Max Armor +105") && item.Effects.Contains("107~Nature Damage (Direct & Per-Tick) +24%") &&
                item.Effects.Contains("refresh~+110 Health") && item.Effects.Contains("refresh~+97 Power") && item.CraftPoints==120 &&
                item.Slot=="Leg Gear" && item.Level==110,"base attributes, combat refresh and gear metadata match the catalog");
            Verify(gear.Enchantments.Count()==2 && gear.Enchantments.First().Effects.Contains("Bard Blast-Ability Range +5") &&
                gear.Enchantments.Last().Effects.Contains("Indirect Nature Damage +52% when Bard skill active") &&
                gear.Augment.Effects.Contains("Song of Discord Damage +29.5%") && gear.Requirements(item)=="Bard Level 110",
                "power tiers preserve conditional stats, decimal modifiers, requirements and separate augment");
            Verify(report.Items[2].Augment.Power=="CombatXPBoost" && report.Items[1].Augment==null &&
                new GearPower{Power="FutureAbility",Tier=99}.Effects.Contains("Future Ability  (tier 99") && owner.Loot.Entries.Count==0,
                "standalone augments and unknown powers work without creating pickups");
        }
        static void LootTests(string dir){
            Directory.CreateDirectory(dir);
            var file=Path.Combine(dir,"Chat-26-12-05.log");
            var prefs=new Settings{Folder=dir};
            const string zone="*** Entering Area: Serbule";
            const string hit="[Combat] Tester: Cleave on Giant Rat #10! Dmg: 300 health. (FATALITY!)";
            const string item="[JSON:AddItem] {\"Name\":\"Great Phlogiston\",\"TypeId\":28107,\"Stack\":3,\"Flags\":[],\"FromName\":\"Giant Rat\",\"FromEntityId\":10}";
            Verify(LootItem.All.Count()==11600 && LootItem.Find(28107).Value==84 && LootItem.Find(10002).Value==0.2 &&
                LootItem.Find(44671).Effects.Contains("Max Armor +89") && LootItem.Find(44671).Needs=="Endurance Level 95" &&
                LootItem.Find(44671).Variable && LootItem.Find(44671).Icon==16115,"item catalog includes fractional prices, requirements, base stats and icon IDs");
            File.WriteAllText(file,L(Header)+L(zone)+X("Priest",230,false,1)+L(hit,1)+L(hit.Replace("#10","#11"),2)+
                L(item,4)+L(item,4)+L(hit.Replace("#10","#12"),7)+L(item.Replace("Rat","Bat"),8)+L(item.Replace(":10}",":13}"),8)+
                L(item.Replace("[]","[\"NO-RESELL\"]"),9)+L(hit.Replace("Tester","Friend").Replace("#10!","#14 (CRIT!)"),10)+
                L(item.Replace(":10}",":14}"),11)+L(zone,12)+L(item,13)+L("[JSON:AddItem] {\"FromName\":",14));
            var reader=new Reader(prefs);reader.Load();
            var data=reader.Data;var ch=data.Player;var book=ch.Loot;
            var stats=new LootStats(book.Entries.Where(x=>x.Verified),28107);
            Verify(reader.Issue==null && stats.Kills==4 && stats.Looted==2 && stats.Units==12 && stats.XP==230 &&
                stats.Longest==2 && stats.Dry==0,"verified loot groups repeated stacks by corpse and includes shared kills only on pickup");
            Verify(stats.Coins==756 && stats.Seconds==6 && stats.PerKill==189 && stats.PerHour==453600,"farm values exclude no-resell stacks and preserve fight time and XP");
            Verify(book.Entries.Count(x=>!x.Verified)==3,"name mismatch, unknown ID and a new zone cannot credit a kill");
            var remaining=new System.Collections.Generic.Dictionary<int,long>{{28107,24}};
            var estimate=FarmEstimate.Rank(book.Entries,remaining,false).Single();
            Verify(estimate.ExpectedXP==460 && estimate.Kills==8 && estimate.Seconds==12 && estimate.PerHour==7200,
                "planner projects kills, XP and observed time from verified receipts only");
            var period=FarmPeriod.Bins(ch.Journal,book.Entries,0,long.MaxValue,1).Single();
            Verify(period.XP==ch.Combined.Sessions[0].XP && period.Kills==4 && period.Units==12 && period.Value==756,
                "trends use all XP and distinct verified corpses");
            var sample=new Character("Tester","Example");
            sample.Journal.Add(new FieldGain{Area="A",Skill="One",XP=400,At=100,Visit=1});
            sample.Journal.Add(new FieldGain{Area="A",Skill="Two",XP=200,At=200,Visit=1});
            sample.Journal.Add(new FieldGain{Area="A",Skill="Three",XP=500,At=201,Visit=2});
            var intel=AreaIntel.Build(sample,"A",new LootGoal[0]);
            Verify(intel.Best==600 && intel.Loadout.SequenceEqual(new[]{"One","Two"}),"area loadouts use co-occurring skills without merging different visits");
            var bins=FarmPeriod.Bins(sample.Journal,book.Entries,101,100,2);
            Verify(bins[0].XP==200 && bins[1].XP==500,"charts handle the start and end of time intervals");
            var ticker=new System.Collections.Generic.List<TickerLine>();
            var pickup=book.Entries.First(x=>x.Verified && x.Pickup);
            TickerLine.Push(ticker,pickup,true,prefs.Field);TickerLine.Push(ticker,pickup,true,prefs.Field);
            prefs.Field.OnlyWishlist=true;TickerLine.Push(ticker,pickup,false,prefs.Field);
            Verify(ticker.Count==1 && ticker[0].Quantity==pickup.Quantity*2,"ticker combines consecutive pickups and respects wishlist-only filtering");
            prefs.Field.Window("Dashboard").Scale=118;prefs.Field.Rules.Add(new AlertRule{Kind="Specific item",Item=28107});
            prefs.Field.Shopping.Add(new ShoppingList{Player=ch.Key,Recipe=1,Quantity=4});
            var profile=prefs.Field.Profile(ch.Key);
            profile.Project=1;profile.Stars.Add(1);profile.Skills.Add("Cooking");profile.Visit(-1);
            profile.Quote(5011,12.25,new DateTime(2026,8,5));profile.Sources.Add(new SourceChoice{Item=5011,Recipe=1});
            profile.BreakDown=true;profile.PlanSkill="Tailoring";profile.PlanGoal=75;
            prefs.Field.ToolHeight=375;prefs.Field.ToolWidth=591;prefs.Field.OtherWidth=710;prefs.Field.EditorWidth=375;prefs.Field.LastSection="World Guide";
            profile.Filter=new CraftFilter{Skill="Tailoring",Min=15,Max=100,Sort=4,Materials=2,History=1,Stars=true};
            var goal=new LootGoal{Player=ch.Key,Type=28107,Amount=6,After=book.Last,Notify=true};
            prefs.LootGoals.Add(goal);
            var now=new DateTime(2026,12,5,17,1,15);
            Verify(data.NewSession(now,()=>true),"loot supports manual session boundaries");
            int notices=0;data.PickedUp+=(owner,row)=>notices++;
            File.AppendAllText(file,L(hit,16)+L(item,17));reader.Poll(true);reader.Poll(true);
            Verify(book.Count(goal)==3 && notices==1 && book.Select(ch.Sessions[0].AfterId,"Serbule",now.Date,true).Count()==2,
                "live pickup triggers once and respects session, area, date and goal start");
            var archive=new LootArchive(Path.Combine(dir,"history"));archive.Restore(reader);archive.Save(reader,true);
            var xml=Path.Combine(dir,"test.xml");prefs.Save(xml);
            File.AppendAllText(file,L(item,18));
            var replay=new Reader(Settings.Read(xml));replay.Load();archive.Restore(replay);
            var after=replay.Data.Player.Loot;
            var field=replay.Data.Options.Field;
            var saved=field.Profile(ch.Key);
            Verify(saved.PlanGoal==75 && saved.PlanSkill=="Tailoring" && saved.BreakDown && saved.Sources.Single().Recipe==1 &&
                new Market(saved).Unit(5011)==12.25 && !field.Profile("Other").Prices.Any() &&
                field.ToolHeight==375 && field.ToolWidth==591 && field.OtherWidth==710 && field.EditorWidth==375 && field.LastSection=="World Guide",
                "preserve prices, planner, shopping choices and panel sizes across restarts and separate characters");
            Verify(saved.Filter.Skill=="Tailoring" && saved.Filter.Min==15 && saved.Filter.Max==100 && saved.Filter.Sort==4 &&
                saved.Filter.Materials==2 && saved.Filter.History==1 && saved.Filter.Stars && saved.Project==1 &&
                saved.Stars.Single()==1 && saved.Skills.Single()=="Cooking" && saved.Recent.Single()==-1 &&
                field.Profile("Other").Project==0 && !field.Profile("Other").Filter.Active,
                "craft filters, favorites, recent views and projects persist per character");
            Verify(field.Window("Dashboard").Scale==118 && field.Rules.Single().Item==28107 && field.Shopping.Single().Quantity==4,
                "window options, shopping lists and custom rules survive restart");
            Verify(!archive.Failed && after.Count(replay.Data.Options.LootGoals.Single())==6 && after.Entries.Count==book.Entries.Count+1 &&
                after.Select(replay.Data.Player.Sessions[0].AfterId,null,null,true).Count()==3,
                "offline catch-up reconciles the archive without double counting after a restart");
            archive.Save(replay,true);
            File.WriteAllText(file,L(Header)+L(zone));
            var fresh=new Reader(prefs);fresh.Load();archive.Restore(fresh);
            Verify(!archive.Failed && fresh.Data.Player.Loot.Entries.Count==after.Entries.Count,"history survives removal of earlier log entries");
            Verify(fresh.Data.Player.Loot.Entries.Where(x=>x.Grants!=null).SelectMany(x=>x.Grants).Sum(g=>g.XP)==230,
                "archived enemies keep per-skill XP after original logs roll off");
            var legacy=Path.Combine(dir,"old");Directory.CreateDirectory(legacy);
            var path=Path.Combine(legacy,Path.GetFileName(Directory.GetFiles(Path.Combine(dir,"history"),"*.loot").Single()));
            using(var raw=File.Create(path))
            using(var gz=new System.IO.Compression.GZipStream(raw,System.IO.Compression.CompressionMode.Compress))
            using(var writer=new BinaryWriter(gz)){
                writer.Write("GP-Loot-1");writer.Write(1);
                writer.Write(pickup.Id);writer.Write(pickup.At);writer.Write(pickup.Session);writer.Write(pickup.Start);
                writer.Write(pickup.Source);writer.Write(pickup.XP);writer.Write(pickup.Seconds);
                writer.Write(pickup.Area);writer.Write(pickup.Mob);writer.Write(pickup.Type);writer.Write(pickup.Quantity);
                writer.Write(pickup.Name);writer.Write(pickup.Flags);writer.Write("End");
            }
            var migrated=new Reader(prefs);migrated.Load();
            var oldArchive=new LootArchive(legacy);oldArchive.Restore(migrated);
            Verify(!oldArchive.Failed && migrated.Data.Player.Loot.Entries.Single().Quantity==pickup.Quantity &&
                migrated.Data.Player.Loot.Entries.Single().Grants==null,"v1.18 archive loads without inventing missing skill awards");
            migrated.Data.Parse("[Combat] Tester: Bite on Wild Boar #13! Dmg: 25 health.",90000,"26-12-05 19:10:02");
            oldArchive.Save(migrated,true);
            var reader2=new Reader(prefs);reader2.Load();new LootArchive(legacy).Restore(reader2);
            Verify(File.Exists(path+".v1") && reader2.Data.Player.Loot.Sightings.Values.Single().Name=="Wild Boar" &&
                reader2.Data.Player.Loot.Entries.Count==1,"archive migration keeps a v1 backup and preserves nonfatal sightings without crediting kills");
            var isolated=new Reader(prefs);isolated.Data.Parse(Header.Replace("Local","Other"),1,"26-12-05 17:01:00");archive.Restore(isolated);
            Verify(isolated.Data.Player.Loot.Entries.Count==0,"archives are isolated by character and server");
            var late=new LootArchive(Path.Combine(dir,"history"));
            late.Restore(isolated);
            isolated.Data.Parse(Header,2,"26-12-05 18:00:00");late.Save(isolated,true);
            Verify(isolated.Data.Player.Loot.Entries.Count==after.Entries.Count,"live character switches restore archived history before saving");
            var latePickup=new LootStats(new[]{new LootEvent{Id=1,Source=1},new LootEvent{Id=2,Source=2},
                new LootEvent{Id=3,Source=1,Type=28107,Quantity=1}},28107);
            Verify(latePickup.Dry==0 && latePickup.Longest==1,"a delayed pickup resets the counter at collection time");
            var delay=new Ledger(prefs);delay.Parse(Header,1,"26-12-05 17:01:00");delay.Parse(hit,2,"26-12-05 17:01:04");
            delay.Parse(item,3,"26-12-05 17:11:05");delay.Parse(Header,4,"26-12-05 17:11:06");delay.Parse(item,5,"26-12-05 17:11:07");
            Verify(!delay.Player.Loot.Entries.Any(x=>x.Pickup && x.Verified),"stale IDs and prior logins never claim pickups");
        }
        static void ActivityTests(string dir){
            string folder=Path.Combine(dir,"ChatLogs"),cache=Path.Combine(dir,"events"),reports=Path.Combine(dir,"Reports");
            Directory.CreateDirectory(folder);Directory.CreateDirectory(reports);
            var file=Path.Combine(folder,"Chat-26-12-05.log");
            var q=Discovery.Data.Quests.First(x=>!x.Order && x.Id>0);
            var recipe=FieldGuide.Data.Recipes.Values.First(r=>Discovery.Data.ByRecipe.ContainsKey(r.Id) && Discovery.Data.ByRecipe[r.Id].Skill=="Cooking");
            string craft="[JSON:RecipeUsage] {\"RecipeName\":\"Sample\",\"RecipeId\":"+recipe.Id+",\"Completions\":1}";
            var logs=L(Header)+L("***** Entering Area: Serbule")+L("[Trade] Secret: localOnlyTest")+
                L("[Status] You earned 1,200 Combat Wisdom: Killed Cave Beast",1)+
                L("[Status] Dung Rat Gang Thief stole 97 Councils!",2)+L("[Status] You recovered 60 Councils stolen by Dung Rat Gang Thief.",3)+
                L("[Status] Your stall sold Fish for 24 Councils.",3)+L("[Status] You paid 6 Councils.",3)+
                L("[JSON:StartQuest] {\"QuestId\":"+q.Id+"}",4)+L("[JSON:DeltaFavor] {\"Npc\":\"NPC_Test\",\"Delta\":10}",5)+
                L(craft,6)+L("[JSON:EarnedXP] {\"Skill\":\"Cooking\",\"XP\":70,\"NewLevel\":22}",6)+L("[Status] You earned 70 XP in Cooking!",6)+
                L("[Combat] Bear #44: Strike on Tester! Dmg: 1 health",7)+L("[Combat] Wolf #51: Nip on Other! Dmg: 2 health. (FATALITY!)",10)+
                L("[Combat] Priest: Heal on Tester! Heal: 20 health",40)+L("[Combat] Rune: Healing Aura on Tester!",41)+
                L("[Combat] Guardian #79: Sword Smash on Tester (CRIT!) Dmg: 82 health, 16 armor. (FATALITY!)",42)+
                L("[JSON:CompleteQuest] {\"QuestId\":"+q.Id+"}",43)+L("[JSON:DeltaFavor] {broken",43);
            File.WriteAllText(file,logs+"26-12-05 17:01:50\t[Status] You earned 25 Combat");
            var settings=new Settings{Folder=folder};
            Func<Reader> load=()=>{var reader=new Reader(settings){CacheRoot=cache};reader.Load();return reader;};
            var cold=load();var owner=cold.Data.Player;var book=owner.Events;
            Verify(cold.Issue==null && cold.CachedFiles==0 && book.DailyWisdom.Single().Value==1200 &&
                book.Rows.First().Name=="Cave Beast" && book.Rows.First().Area=="Serbule","parse Wisdom by enemy and area without mixing it into skill XP");
            Verify(book.Rows.Where(x=>x.Kind=="Money").Sum(x=>x.Amount)==-19 && book.Rows.Single(x=>x.Name=="Stall").Description=="Fish",
                "council transactions keep theft, recovery, spending and stall receipts separate");
            var fatal=book.Rows.Single(e=>e.Kind=="Death");
            Verify(fatal.Hits.Count==3 && fatal.Hits[0].Healing==20 && fatal.Hits[1].Heal && fatal.Hits[1].Healing==0 &&
                fatal.Hits[2].Armor==16 && fatal.Name=="Guardian" && fatal.Description=="Sword Smash",
                "death buffer keeps only the player's last 30 seconds, with heals separate from unquantified casts");
            Verify(book.Rows.Single(x=>x.Kind=="Craft").XP==70 && book.LatestUse[recipe.Id].Count==1,
                "a recipe gains XP once when detailed and English awards agree");
            Verify(book.Partial.Completed.Contains(q.Key) && !book.Partial.Active.Contains(q.Key),"log-only quest state follows acceptance and completion");
            long origin=Skill.TimeCode("26-12-05 17:01:00");
            var sheet=new Sheet{At=new DateTime((origin+2)*TimeSpan.TicksPerSecond)};
            sheet.Balances.Add("GOLD",75);
            sheet.Journal.People["NPC_Test"]=new Contact{Level="Neutral",Key="NPC_Test",Favor=95};
            book.Attach(sheet);owner.Report=sheet;
            var opt=settings.Field.Adventure(owner.Key).Activity;
            Verify(sheet.Journal.People["NPC_Test"].Level=="Comfortable" && sheet.Journal.People["NPC_Test"].Favor==105 &&
                sheet.RecipeCompletions[recipe.Key]==1 && sheet.Journal.Completed.Contains(q.Key),"post-report favor, quest and recipe events update the sheet");
            Verify(opt.Snapshot(sheet) && !opt.Snapshot(sheet) && opt.Wallet.Count==1,"balance snapshots deduplicate and stay out of transactions");
            var shop=new Ledger(new Settings());shop.Parse(Header,1,"26-12-05 17:01:00");
            string sale="Fri Nov 27 18:15 - APlayer bought Royal Jelly x5 at a cost of 10000 per 1 = 50000";
            var report="[JSON:Book] {\"Title\":\"Tester's Shop Logs\",\"Body\":\""+sale+"\\n\\n"+sale+"\"}";
            shop.Parse(report,2,"26-12-05 17:01:00");shop.Parse(report,3,"26-12-05 17:01:30");
            shop.Parse(report.Replace("Tester's","Other's"),4,"26-12-05 17:01:45");
            Verify(shop.Player.Events.Rows.Count==2 && shop.Player.Events.Rows.All(r=>r.Kind=="Stall" && r.Count==5 && r.Amount==50000 && r.Name=="Royal Jelly")
                && !shop.ShopSummary(report,"26-12-05 17:01:00").Contains("APlayer"),"overlapping shop books preserve repeated sales without retaining buyers or counting them as collected money");
            string managed=report.Replace("Tester's","Merchant's").Replace("Fri Nov 27 18:15","Fri Nov 27 18:16")
                .Replace("Royal Jelly","Bread").Replace("\"Body\":\"","\"Body\":\"Fri Nov 27 18:17 - Tester collected 50000 Councils from customer purchases\\n");
            shop.Parse(managed,5,"26-12-05 17:01:50");
            Verify(shop.Player.Events.Rows.Count(r=>r.Name=="Bread")==2,"a shopkeeper title is accepted when the character collected the sale proceeds");
            var tasks=new List<Errand>{new Errand{Key=q.Key,Kind="Quest"},new Errand{Key=q.Key,Kind="NPC"}};
            Verify(opt.CompleteTasks(owner,tasks) && tasks[0].Done && !tasks[1].Done,"quest completion checks only corresponding To Do entries");
            var project=new ShoppingList{Player=owner.Key,Recipe=recipe.Id,Quantity=1};settings.Field.Shopping.Add(project);
            opt.AdvanceLists(owner,settings.Field,recipe.Id);
            Verify(project.Quantity==1,"tracking a new list never consumes previous recipe history");
            File.AppendAllText(file," Wisdom: Defeated Ogre\r\n"+L(craft,51)+L("[Guild] Secret: localOnlyTest",52));
            var warm=load();owner=warm.Data.Player;
            Verify(warm.CachedFiles==1 && warm.Issue==null && owner.Events.DailyWisdom.Single().Value==1225 &&
                owner.Events.Rows.Count==book.Rows.Count+2,"restart replays a cached day and finishes a partial line once");
            Verify(opt.AdvanceLists(owner,settings.Field,recipe.Id) && project.Quantity==0 && opt.Finished.Single().At>0 && !settings.Field.Shopping.Contains(project) &&
                !opt.AdvanceLists(load().Data.Player,settings.Field,recipe.Id),"project catch-up advances only tracked recipes, once across restarts");
            Verify(!Encoding.UTF8.GetString(File.ReadAllBytes(Directory.GetFiles(cache).Single())).Contains("localOnlyTest"),
                "channel messages are excluded from persistent history");
            int chats=0;warm.Data.ChatReceived=(ch,tag,line,at)=>chats++;
            int live=0;warm.Data.ActivityAdded=(ch,e)=>live++;
            File.AppendAllText(file,L("[Trade] Vendor: skill books",53)+L("[Tell] Secret: hidden",53)+L("[Status] You earned 2 Combat Wisdom: Killed Giant",53));
            warm.Poll(true);warm.Poll(true);
            Verify(chats==1 && live==1 && !warm.NeedReload,"only fresh public or group messages and new activity reach callbacks");
            opt.Words.Add("Shield");opt.Missing=opt.Books=opt.Groups=opt.Wish=true;
            var wish=new[]{"Copper Ore"};var missing=new[]{"Birch Stick"};
            Verify(opt.Watch("Trade","Smith: shield",wish,missing)==null,"chat monitoring defaults off");
            opt.Monitor=true;
            Verify(opt.Watch("Trade","Smith: shield",wish,missing)=="Shield" && opt.Watch("Global","Tank: LFG",wish,missing)=="Group" &&
                opt.Watch("Trade","Smith: Copper Ore",wish,missing)=="Wishlist" && opt.Watch("Trade","Wood: Birch Stick",wish,missing)=="Material" &&
                opt.Watch("Trade","Vendor: Skill Book",wish,missing)=="Skill book" && opt.Watch("Guild","Shield: hi",wish,missing)==null,
                "watchwords, trade needs and recruitment match message bodies");
            Verify(warm.Data.NewSession(new DateTime(2026,12,5,17,1,54),()=>true),"an activity-only session can reset without a relog");
            File.AppendAllText(file,L("[Status] You earned 8 Combat Wisdom: Killed Giant",55));warm.Poll(true);
            var split=load().Data.Player;
            Verify(split.Events.History("Wisdom",split.Sessions[0].AfterId).Sum(x=>x.Amount)==8 &&
                split.Events.DailyWisdom.Single().Value==1235,"manual session boundaries survive replay without clearing historical Wisdom");
            var day2=Path.Combine(folder,"Chat-26-12-06.log");File.WriteAllText(day2,L(Header));warm.Poll(true);
            File.AppendAllText(file,L(craft,54));warm.Poll(true);
            Verify(warm.NeedReload,"editing an older log triggers a rebuild");
            var rebuilt=load();File.Delete(file);rebuilt.Poll(true);
            Verify(rebuilt.NeedReload,"missing historical logs trigger a refresh");
            File.WriteAllBytes(Directory.GetFiles(cache).First(),new byte[]{1,2,3});
            Verify(load().Issue==null,"incomplete cache artifacts fall back to the source log");
            string gear=@"{'Report':'Storage','Character':'Alt','ServerName':'Local','Timestamp':'2026-12-05 17:00:00Z','InventoryCapacity':10,
                'Items':[{'TypeID':5011,'IsInInventory':true,'StackSize':2},{'TypeID':5011,'StorageVault':'Bank','StackSize':5}]}".Replace('\'','"');
            File.WriteAllText(Path.Combine(reports,"Alt_Local_items_A.json"),gear);
            File.WriteAllText(Path.Combine(reports,"Alt_Local_items_B.json"),gear.Replace("17:00","18:00").Replace("Size\":2","Size\":8"));
            File.WriteAllText(Path.Combine(reports,"Alt_Other_items_B.json"),gear.Replace("Local","Other"));
            var alt=GearReport.Account(folder,"Local").Single();
            Verify(alt.Count(5011)==13 && alt.Stacks[5011]==2 && alt.Capacity["Inventory"]-alt.UsedSlots["Inventory"]==9,
                "same-server storage uses the newest report, preserves stacks and respects reported capacity");
            var vendor=Discovery.Data.People.First(p=>p.Unlocks.Any(u=>u.StartsWith("Friends · ")));
            var friend=new Contact{Key=vendor.Key,Level="Comfortable",Favor=299};
            Verify(friend.Change(1).Any() && friend.Level=="Friends" && !friend.Change(1).Any(),"new services appear only on a matching favor rank crossing");
            var stops=new List<TripStop>{new TripStop{Area="Z",Title="First",Key="1",Hint="",Open=()=>{},Done=false},
                new TripStop{Area="Base"},new TripStop{Area="A"},new TripStop{Area="Z"}};
            var route=TripStop.Route(stops,"Base",new[]{"Z"});
            Verify(route[0].Area=="Base" && route[1].Via=="Teleport" && route[2].Area=="Z" && route[3].Via=="Route unknown",
                "trip planner groups work at the current stop and uses only selected teleports");
            string saved=Path.Combine(dir,"prefs.xml");
            Verify(settings.Save(saved) && Settings.Read(saved).Field.Adventure(owner.Key).Activity.Words.Single()=="Shield",
                "character alert preferences survive a settings round trip");
        }
        static void TrackingTests(string dir){
            var folder=Path.Combine(dir,"ChatLogs");Directory.CreateDirectory(folder);
            var path=Path.Combine(folder,"Chat-26-12-05.log");
            string attack=L("[Combat] Tester: Storm Kick on Ratkin #281! Dmg: 2000 health");
            using(var writer=new StreamWriter(path)){
                writer.Write(L(Header));
                for(int i=0;i<100000;i++){
                    writer.Write(attack);
                    if(i%100==0)writer.Write(X("Priest",12));
                }
            }
            var reader=new Reader(new Settings{Folder=folder});reader.Load();
            File.AppendAllText(path,X("Priest",15,false,1));reader.Poll(false);reader.Poll(false);
            Verify(reader.FilesRead==1 && reader.Data.Awards==1001 && reader.Data.Player.Skills["Priest"].LoginXP==12015 &&
                reader.Issue==null && !reader.NeedReload,"100,000 combat lines replay once and polling appends only new awards");
            var hunt=new Hunt();
            const string stamp="26-12-12 09:05:00",hit="Strike on Gloamroot #1314612! Dmg: 300 health. (FATALITY!)";
            hunt.Collect("Bard",100,false,stamp);hunt.Combat(hit,stamp);
            hunt.Collect("Bard",20,true,stamp);hunt.Combat(hit,stamp);
            hunt.Collect("Bard",40,true,stamp);hunt.Combat(hit,stamp);
            for(int i=0;i<10;i++){hunt.Collect("Sword",500+i,true,stamp);hunt.Combat(hit,stamp);}
            var rewards=hunt.Estimate("Gloamroot",new[]{"Bard"}).Gains;
            Verify(rewards.First().Skill=="Bard" && rewards.First().XP==30 && rewards.First().Samples==2 &&
                rewards.Last().Samples==8 && rewards.Last().XP==506,"active skill uses its own history after Prodigy unlock and ten kills with a different skill");
            var pace=new SkillPace();
            pace.Add(1010,120);pace.Add(1010,5);pace.Add(1020,75);pace.Add(1990,50);
            var wall=pace.Read(1000,2000,0,false);var active=pace.Read(1000,2000,0,true);
            Verify(wall.XP==250 && wall.Seconds==1000 && active.Seconds==90 && active.XP==250 &&
                active.Samples==3 && active.Quality=="Early estimate","per-skill idle cap preserves XP and groups bursts in one second");
            Verify(pace.Read(1000,2000,5,true).Seconds==70 && pace.Read(1000,2000,5,false).XP==50 &&
                pace.Read(1000,2051,5,true).Quality=="No recent gains" && pace.Read(1000,2290,5,true).XP==0,
                "rate window excludes its left boundary and distinguishes an idle skill");
            pace.Clear();
            for(int i=0;i<12;i++)pace.Add(2010+20*i,20);
            Verify(pace.Read(2000,2110,0,false).Quality=="Limited history" && pace.Read(2000,2230,0,true).Quality=="Established pace",
                "confidence uses distinct recent awards and time observed");
            var prices=new CraftProfile();prices.Quote(5011,42,DateTime.Now);
            var drop=new LootEvent{Id=1,Source=1,Type=5011,Quantity=3};
            Verify(drop.Worth(new Market(prices,true))==drop.Value,"loot keeps base prices until enabled");
            prices.LootPrices=true;var market=new Market(prices,true);
            var rows=Enumerable.Range(1,8).Select(i=>new LootEvent{Id=i,Source=i,Seconds=10}).ToList();
            rows.Add(drop);rows.Add(new LootEvent{Id=3,Source=3,Type=5011,Quantity=1});
            var stats=new LootStats(rows,5011,market);
            Verify(stats.Dry==5 && stats.AverageGap==2 && stats.Overdue && stats.Coins==168 && stats.PerHour==7560 &&
                LootStats.Evidence(5)=="Small sample" && LootStats.Evidence(20)=="Moderate sample" && LootStats.Evidence(500)=="Large sample",
                "dry streaks use distinct kills and loot rates honor personal prices");
            drop.Flags="NO-RESELL";
            Verify(drop.Worth(market)==0,"non-resellable loot stays excluded with personal prices");
            var stock=new GearReport();stock.Owned[5011]=6;stock.Owned[5010]=4;
            stock.Places[5011]=new Dictionary<string,long>{{"Inventory",3},{"Bank",3}};
            var orders=Delivery.For(Enumerable.Range(1,3).Select(i=>new GuideQuest{Id=i,Goods=new[]{5011},Units=3}),stock).ToArray();
            var available=Delivery.Available(stock,orders);
            Verify(orders[0].InBag && !orders[1].InBag && orders[1].Ready && orders[2].Missing==3 &&
                available.Count(5011)==0 && available.Count(5010)==4 && stock.Count(5011)==6,
                "bag, bank and missing orders allocate each unit once without changing inventory");
            string file=Path.Combine(dir,"settings.xml");
            var original=new Settings{ActiveRates=true,Alpha=76};
            var layout=new WindowLayout{Name="For testing",Width=355,Scale=90,Opacity=76,Rows=4};
            layout.Windows.Add(new WindowOption{Name="Dashboard",Visible=true,Pass=true,Scale=120,X=123});
            original.Field.Layouts.Add(layout);
            Verify(original.Save(file) && !Directory.Exists(LocalBackup.Folder(file)),"first save has no prior copy");
            original.Alpha=78;original.Save(file);original.Alpha=80;original.Save(file);
            var old=Settings.Read(Directory.GetFiles(LocalBackup.Folder(file),"*.bak").Single());
            var saved=old.Field.Layouts.Single().Windows.Single();
            Verify(old.ActiveRates && old.Alpha==76 && Settings.Read(file).Alpha==80 && saved.Pass && saved.Scale==120 && saved.X==123,
                "daily backup keeps the first previous settings and restores window layouts");
            foreach(int i in Enumerable.Range(1,9))File.Copy(file,Path.Combine(LocalBackup.Folder(file),"settings.xml.2000010"+i+".bak"));
            var second=Path.Combine(dir,"second.xml");File.Copy(file,second);LocalBackup.BeforeWrite(second);
            File.Delete(Directory.GetFiles(LocalBackup.Folder(file),"settings.xml.*.bak").OrderByDescending(x=>x).First());
            LocalBackup.BeforeWrite(file);
            Verify(Directory.GetFiles(LocalBackup.Folder(file),"settings.xml.*.bak").Length==7 &&
                Directory.GetFiles(LocalBackup.Folder(file),"second.xml.*.bak").Length==1,"backup retention is independent per file");
        }
        public static void Main(string[] args) {
            ActivityTests(Path.Combine(args[0],Guid.NewGuid().ToString()));
            TrackingTests(Path.Combine(args[0],Guid.NewGuid().ToString()));
            AdventureTests(Path.Combine(args[0],Guid.NewGuid().ToString()));
            GearTests(Path.Combine(args[0],Guid.NewGuid().ToString()));
            LootTests(Path.Combine(args[0],Guid.NewGuid().ToString(),"ChatLogs"));
            ListTests(Path.Combine(args[0],Guid.NewGuid().ToString()));
            FarmingTests(Path.Combine(args[0],Guid.NewGuid().ToString()));
            RunTests(Path.Combine(args[0],Guid.NewGuid().ToString(),"ChatLogs"));
            ManualSessionTests(Path.Combine(args[0],Guid.NewGuid().ToString(),"ChatLogs"));
            SessionTests(Path.Combine(args[0],Guid.NewGuid().ToString(),"ChatLogs"));
            UpdateTests(Path.Combine(args[0],Guid.NewGuid().ToString()));
            CombatTests(Path.Combine(args[0],Guid.NewGuid().ToString()));
            SignalTests(Path.Combine(args[0],Guid.NewGuid().ToString()));
            BasicChatTests(Path.Combine(args[0],Guid.NewGuid().ToString()));
            LevelTests(Path.Combine(args[0],Guid.NewGuid().ToString()));
            UnlockTests(Path.Combine(args[0],Guid.NewGuid().ToString()));
            EffectTests(Path.Combine(args[0],Guid.NewGuid().ToString()));
            Test(Path.Combine(args[0],Guid.NewGuid().ToString()));
            if(args.Length<2)return;
            var watch=Stopwatch.StartNew();var r=new Reader(new Settings());r.Load();
            Console.WriteLine("{0} ms / {1} awards / error {2} {3}",watch.ElapsedMilliseconds,r.Data.Awards,r.Issue,r.SheetIssue);
            var ch=r.Data.Player;
            Console.WriteLine("{0} skills for {1} in {2}",ch.Skills.Count,ch.Key,ch.Report==null?"?":ch.Report.Area);
            foreach(var sk in ch.Select(2,1))Console.WriteLine("{0,-20} {1,4} {2,4} {3,13} to {4,-13} {5} {6}",sk.Name,sk.Tokens,sk.SheetData==null?0:sk.SheetData.Level,sk.Low,sk.High,sk.Prefix,sk.Current);
            Verify(r.Issue==null && ch.Report!=null && r.Data.Awards>0,"local history and report recognized");
            Verify(ch.Report.Skills.Values.Where(x=>x.ProdigyReady).All(x=>ch.Skills.ContainsKey(x.Name) && !ch.Leveling(x.Name)) &&
                ch.Regular.Earned.Keys.All(name=>ch.Leveling(name)!=ch.Skills.ContainsKey(name)),
                "local skill bars are exclusive and include eligible caps before the first Prodigy award");
            var journal=ch.Report.Journal;
            var matched=journal.Active.Concat(journal.Orders).Count(k=>Journey.Quest(k)!=null);
            Console.WriteLine("Adventure   {0} quests, {1} orders, {2} catalog matches, {3} relationships, {4} vendor resets, {5} titles",
                journal.Active.Count,journal.Orders.Count,matched,journal.People.Count,journal.People.Values.Count(x=>x.Reset!=default(DateTime)),journal.Titles.Count);
            var snapshot=GearReport.Latest(r.Folder,ch);
            var deliveries=Delivery.For(journal.Orders.Select(Journey.Quest),snapshot).ToList();
            Console.WriteLine("Adventure   {0} matched orders, {1} councils, {2} NPCs with possible gifts in inventory",
                deliveries.Count,deliveries.Sum(x=>x.Quest.Pay),journal.People.Values.Count(x=>x.GiftIdeas(snapshot).Any()));
            if(snapshot!=null){
                Console.WriteLine("Saved equipment and augments   "+snapshot.Items.Count);
                Verify(snapshot.Items.All(g=>!String.IsNullOrWhiteSpace(g.Name) && g.Enchantments.All(p=>p.Effects.Length>0)
                    && (g.Augment==null || g.Augment.Effects.Length>0)),"local storage export resolves names, enchantments and augments");
            }
            var loot=new LootStats(ch.Loot.Entries.Where(x=>x.Verified));
            Console.WriteLine("Local loot totals   {0} kills / {1} looted / {2} units",loot.Kills,loot.Looted,loot.Units);
            Verify(loot.Looted<=loot.Kills && loot.Units>=loot.Looted && ch.Loot.Entries.Select(x=>x.Id).Distinct().Count()==ch.Loot.Entries.Count,
                "local loot totals reconcile with distinct source and receipt IDs");
            Verify(ch.Views.All(view=>view.Sessions.Count==ch.Sessions.Count) && ch.Sessions.Select((run,i)=>
                ch.Combined.Sessions[i].XP==run.XP+ch.Regular.Sessions[i].XP && ch.Combined.Sessions[i].Tokens==run.Tokens &&
                ch.Combined.Sessions[i].Start==run.Start && ch.Regular.Sessions[i].End==run.End).All(ok=>ok),
                "local history reconciles Prodigy, regular and combined XP at every session boundary");
            Console.WriteLine("Regular XP records {0} / skills {1} / XP {2}",r.Data.RegularAwards,
                ch.Regular.Earned.Values.Count(e=>e.Total>0),ch.Regular.Earned.Values.Sum(e=>e.Total));
            var fights=ch.Sessions.SelectMany(s=>s.Enemies(EnemySort.Kills)).ToList();
            Console.WriteLine("Enemy totals for {0} sessions / {1} matched kills / {2} timed",ch.Sessions.Count,
                fights.Sum(x=>x.Kills),fights.Sum(x=>x.Timed));
            Verify(ch.Sessions.All(s=>s.Enemies(EnemySort.PerMinute).Sum(x=>x.XP)<=s.XP) &&
                fights.All(x=>x.Timed<=x.Kills && x.TimedXP<=x.XP && x.Seconds>=x.Timed),
                "local enemy XP and timing reconcile with the session totals");
            DateTime measured=DateTime.Now;
            Console.WriteLine("Rate sample "+measured.ToString("yyyy-MM-dd HH:mm:ss"));
            foreach(var sk in ch.Select(0,4)) {
                var pace=sk.Measure(r.Data,measured,15);
                Console.WriteLine("{0} XP {1} seconds {2} XP/h {3} ETA {4}s",sk.Name,pace.XP,pace.Seconds,pace.PerHour,pace.EtaSeconds);
            }
            for(int i=0;i<8;i++){System.Threading.Thread.Sleep(330);r.Poll(false);}
            Console.WriteLine("Live tail (new lines only): "+r.Data.Awards);
        }
    }
}
