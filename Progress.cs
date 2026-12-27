using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace GorgonProdigy {
    // One point per earning second. The prefix sums let a rolling window
    // skip idle intervals without scanning a long login on every redraw.
    internal sealed class SkillPace {
        struct Point {internal long At,XP,Active;}
        readonly List<Point> points=new List<Point>();
        internal void Clear(){points.Clear();}
        internal void Add(long at,long xp){
            int last=points.Count-1;
            Point p=last<0?new Point{At=at}:points[last];
            p.XP+=xp;
            if(last>=0 && at<=p.At){points[last]=p;return;}
            p.Active+=Math.Min(60,at-p.At);p.At=at;points.Add(p);
        }
        int After(long at){
            int a=0,b=points.Count;
            while(a<b){int i=a+(b-a)/2;if(points[i].At<=at)a=i+1;else b=i;}
            return a;
        }
        internal Pace Read(long login,long now,int minutes,bool active){
            long elapsed=Math.Max(1,now-login);
            long span=minutes==0?elapsed:Math.Min(elapsed,60L*minutes);
            long from=now-span;
            int i=minutes==0 || elapsed<60L*minutes?0:After(from),j=After(now)-1;
            var result=new Pace{Seconds=span};
            if(j<i)return result;
            Point first=points[i],last=points[j];
            result.XP=last.XP-(i>0?points[i-1].XP:0);
            result.Samples=j-i+1;
            result.Age=now-last.At;
            result.Observed=last.At-first.At;
            if(active){
                // Allow up to a minute to earn the first award, between
                // consecutive awards and since the last award in the window.
                result.Seconds=Math.Max(1,Math.Min(span,Math.Max(0,Math.Min(60,first.At-from))+
                    last.Active-first.Active+Math.Min(60,result.Age)));
            }
            return result;
        }
    }

    internal static class LocalBackup {
        internal static string Folder(string file){return Path.Combine(Path.GetDirectoryName(file),"Backups");}
        internal static string LastError;
        // Retain the first previous copy on each of the last seven change days.
        // Settings and each character archive rotate independently.
        internal static void BeforeWrite(string file){
            if(!File.Exists(file))return;
            try{
                string directory=Folder(file),prefix=Path.GetFileName(file)+".";
                string target=Path.Combine(directory,prefix+DateTime.Now.ToString("yyyyMMdd",System.Globalization.CultureInfo.InvariantCulture)+".bak");
                if(File.Exists(target))return;
                Directory.CreateDirectory(directory);
                string temp=target+".tmp";
                File.Copy(file,temp,true);
                File.Move(temp,target);
                foreach(string path in Directory.GetFiles(directory,prefix+"????????.bak")
                    .Where(p=>Path.GetFileName(p).Substring(prefix.Length,8).All(Char.IsDigit))
                    .OrderByDescending(p=>p,StringComparer.Ordinal).Skip(7))File.Delete(path);
            }catch(Exception ex){LastError=ex.Message;}
        }
    }
}
