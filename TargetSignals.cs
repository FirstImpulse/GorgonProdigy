using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace GorgonProdigy {
    // Only look at new UseAbility entries written during foreground gameplay.
    // These identify attempts, including ones that never cause a damage event.
    internal sealed class AbilityFeed {
        static readonly Regex Target=new Regex(@"^\[(\d\d):(\d\d):(\d\d)\] UseAbility\(Ability\(.+?\)\): unusableCode = (\w+), target =\s*(?:Selectable\((.{1,100}), ID(\d+)\))?\s*$",RegexOptions.Compiled);
        const int Limit=262144;
        long offset=-1,until,nextCheck;
        string enemy,id,path;
        public void Clear(){offset=-1;enemy=id=null;nextCheck=until=0;}
        public void Poll(string folder,Hunt hunt,string player,DateTime utc,long ms){
            if(ms<nextCheck)return;
            try {
                var file=Path.Combine(Path.GetDirectoryName(folder.TrimEnd('\\','/')),"Player.log");
                if(path!=file){path=file;Clear();}
                using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
                    long end=stream.Length;
                    if(offset<0 || end<offset || end-offset>Limit){Clear();offset=end;return;}
                    if(offset==end)return;
                    stream.Position=offset;
                    byte[] chunk=new byte[(int)(end-offset)];
                    int read=stream.Read(chunk,0,chunk.Length),start=0;
                    for(int i=0;i<read;i++){
                        if(chunk[i]!=10)continue;
                        int length=i-start;
                        if(length>=40 && length<=512 && chunk[start]=='[' && chunk[start+11]=='U')
                            Accept(Encoding.UTF8.GetString(chunk,start,length),hunt,player,utc,ms);
                        start=i+1;
                    }
                    offset+=start;
                }
            } catch(Exception){Clear();nextCheck=ms+2000;}
        }
        internal void Accept(string line,Hunt hunt,string player,DateTime utc,long ms){
            var match=Target.Match(line);
            if(!match.Success)return;
            var part=match.Groups;
            int seconds=Int32.Parse(part[1].Value)*3600+Int32.Parse(part[2].Value)*60+Int32.Parse(part[3].Value);
            int age=((int)utc.TimeOfDay.TotalSeconds-seconds+86400)%86400;
            if(age>6 && age<86398)return;
            string state=part[4].Value;
            if(state=="NoTarget" || state=="InvalidTarget"){enemy=id=null;return;}
            if(state!="Usable" && state!="Cooldown" && state!="GlobalCooldown" && state!="TooFarAway")return;
            var name=part[5].Value;
            if(!part[6].Success || String.Equals(name,player,StringComparison.OrdinalIgnoreCase) || !hunt.KnownEnemy(name))return;
            enemy=name;id=part[6].Value;until=ms+8000-(age<=6?age*1000:0);
        }
        public string Recent(Hunt hunt,long ms){
            if(ms>=until || (hunt.LastKill!=null && id==hunt.LastKill.Id))enemy=id=null;
            return enemy;
        }
    }

    // One active scan plus room for one replacement if Windows stops responding.
    // A late completion can never unlock or overwrite its replacement.
    internal sealed class ScanGate {
        int serial,active,ignoreThrough,pending;
        long started;
        public int Begin(long now,out bool timedOut) {
            timedOut=active!=0 && now-started>=3200;
            if((active!=0 && !timedOut) || pending>=2)return 0;
            started=now;pending++;
            return active=++serial;
        }
        public bool Valid(int token){return token!=0 && token==active;}
        public void Finish(int token){if(token>ignoreThrough)pending--;if(Valid(token))active=0;}
        public bool Cancel(){bool busy=active!=0;active=0;return busy;}
        public void Restart(){active=pending=0;ignoreThrough=serial;}
    }
}
