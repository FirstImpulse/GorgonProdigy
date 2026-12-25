using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Linq;
namespace GorgonProdigy {
    public static class Checks {
        static string Header="**************** Logged In As Tester. Server Local. Timezone Offset -05:00:00.";
        static string L(string body,int second=0){return "26-12-05 17:01:"+second.ToString("00")+"\t"+body+"\r\n";}
        static string X(string skill,long amount,bool token=false,int sec=0){return L("[Status] You earned "+amount+" Prodigy XP in "+skill+(token?" and gained a Prodigy Token":"")+".",sec);}
        static void Verify(bool ok,string label) { if(!ok)throw new Exception(label);Console.WriteLine("PASS "+label); }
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
            loaded.RateMinutes=0;
            Verify(loaded.Save(file) && Settings.Read(file).RateMinutes==0,"full login preference survives restart");
        }
        static void Test(string root) {
            string logs=Path.Combine(root,"ChatLogs"),reports=Path.Combine(root,"Reports");
            Directory.CreateDirectory(logs);Directory.CreateDirectory(reports);
            RateTests(root);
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
        public static void Main(string[] args) {
            Test(Path.Combine(args[0],Guid.NewGuid().ToString()));
            if(args.Length<2)return;
            var watch=Stopwatch.StartNew();var r=new Reader(new Settings());r.Load();
            Console.WriteLine("{0} ms / {1} awards / error {2} {3}",watch.ElapsedMilliseconds,r.Data.Awards,r.Issue,r.SheetIssue);
            var ch=r.Data.Player;
            Console.WriteLine("{0} skills for {1} in {2}",ch.Skills.Count,ch.Key,ch.Report==null?"?":ch.Report.Area);
            foreach(var sk in ch.Select(2,1))Console.WriteLine("{0,-20} {1,4} {2,4} {3,13} to {4,-13} {5} {6}",sk.Name,sk.Tokens,sk.SheetData==null?0:sk.SheetData.Level,sk.Low,sk.High,sk.Prefix,sk.Current);
            Verify(r.Issue==null && ch.Report!=null && r.Data.Awards>0,"local history and report recognized");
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
