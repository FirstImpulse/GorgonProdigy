using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace GorgonProdigy {
    public sealed partial class Reader {
        // Each day is independent. Preserve byte offsets, even when the file ends mid-line,
        // so manual session splits and XP sync markers survive a warm start.
        internal string CacheRoot,CacheIssue;
        internal int CachedFiles;
        readonly Dictionary<string,Tuple<long,long>> known=new Dictionary<string,Tuple<long,long>>(StringComparer.OrdinalIgnoreCase);
        static readonly string[] jsonEvents={"[JSON:EarnedXP]","[JSON:ParagonXP]","[JSON:AddItem]","[JSON:StartQuest]","[JSON:CompleteQuest]","[JSON:DeltaFavor]","[JSON:RecipeUsage]"};
        static readonly string[] channels={"Trade","Global","Guild","Party","Nearby","Help","LookingForGroup","LFG"};
        bool loaded,broken;
        BinaryWriter writing;
        byte[] head;
        static byte[] Bytes(FileStream s,long at,int count){
            s.Position=at;byte[] result=new byte[count];
            for(int i=0;i<count;){
                int n=s.Read(result,i,count-i);
                if(n==0)throw new EndOfStreamException();
                i+=n;
            }
            return result;
        }
        void RememberFile(string path){
            known[path]=Tuple.Create(position,File.GetLastWriteTimeUtc(path).Ticks);
        }
        bool Replaced(FileStream s){
            Tuple<long,long> info;
            if(!known.TryGetValue(FilePath,out info))return false;
            if(s.Length==position)return DateTime.UtcNow>=discover && File.GetLastWriteTimeUtc(FilePath).Ticks!=info.Item2;
            return head!=null && !Bytes(s,0,head.Length).SequenceEqual(head);
        }
        bool HistoryChanged(string[] paths){
            if(known.Count>paths.Length)return true;
            foreach(var path in paths){
                if(StringComparer.OrdinalIgnoreCase.Compare(path,FilePath)>=0)continue;
                Tuple<long,long> info;
                var f=new FileInfo(path);
                if(!known.TryGetValue(path,out info) || info.Item1!=f.Length || info.Item2!=f.LastWriteTimeUtc.Ticks)return true;
            }
            return paths.Take(known.Count).Any(p=>!known.ContainsKey(p));
        }
        static byte[] Digest(byte[] bytes,int len){
            using(var sha=SHA256.Create())return sha.ComputeHash(bytes,0,len);
        }
        string CachePath(string path){
            var raw=Encoding.UTF8.GetBytes(Path.GetFullPath(path).ToUpperInvariant());
            return Path.Combine(CacheRoot,BitConverter.ToString(Digest(raw,raw.Length)).Replace("-","")+".events");
        }
        static byte[] Fingerprint(FileStream stream,long size){
            // Check both boundaries and the middle of a growing file, with no full-file scan.
            int count=(int)Math.Min(512,size);
            byte[] sample=Bytes(stream,0,count).Concat(Bytes(stream,(size-count)/2,count)).Concat(Bytes(stream,size-count,count)).ToArray();
            return Digest(sample,sample.Length);
        }
        const int Schema=12504;
        const int MaxDay=64*1024*1024;
        byte[] RestoreDay(string file,FileStream stream,string owner,long modified,out long resume){
            resume=0;
            try{
                if(!File.Exists(file) || new FileInfo(file).Length>MaxDay)return null;
                var bytes=File.ReadAllBytes(file);
                int end=bytes.Length-32;
                if(end<24 || !Digest(bytes,end).SequenceEqual(bytes.Skip(end)))return null;
                using(var r=new BinaryReader(new MemoryStream(bytes,0,end))){
                    if(r.ReadInt32()!=Schema || r.ReadString()!=owner)return null;
                    long size=r.ReadInt64(),written=r.ReadInt64(),complete=r.ReadInt64();
                    if(size<0 || size>stream.Length || complete<0 || complete>size ||
                        (size==stream.Length && modified!=written))return null;
                    var sample=Fingerprint(stream,size);
                    if(!sample.SequenceEqual(r.ReadBytes(sample.Length)))return null;
                    resume=complete;
                    return r.ReadBytes(end-(int)r.BaseStream.Position);
                }
            }catch(IOException){return null;}catch(UnauthorizedAccessException){return null;}
        }
        void StoreDay(string path,FileStream stream,string owner,long modified,MemoryStream journal){
            string temp=Path.Combine(CacheRoot,Guid.NewGuid().ToString("N")+".tmp");
            try{
                if(journal.Length>MaxDay)return;
                Directory.CreateDirectory(CacheRoot);
                using(var bytes=new MemoryStream())
                using(var w=new BinaryWriter(bytes)){
                    w.Write(Schema);w.Write(owner);w.Write(position);w.Write(modified);w.Write(position-partial.Length);
                    w.Write(Fingerprint(stream,position));journal.WriteTo(bytes);w.Flush();
                    w.Write(Digest(bytes.GetBuffer(),(int)bytes.Length));w.Flush();
                    using(var output=File.Create(temp))bytes.WriteTo(output);
                }
                if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
            }catch(IOException ex){CacheIssue="Cache unavailable ("+ex.HResult+"). Reading logs directly.";}
             catch(UnauthorizedAccessException){CacheIssue="Cannot save cache. Reading logs directly.";}
            finally{try{if(File.Exists(temp))File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}}
        }
        void ReadHistory(string path){
            if(CacheRoot==null){StartFile(path);return;}
            FilePath=path;day=long.Parse(Path.GetFileName(path).Substring(5,8).Replace("-",""))*10000000000L;
            tail=new byte[0];partial.SetLength(0);position=0;broken=false;
            var owner=Data.Online && Data.Player!=null?Data.Player.Key:"";
            string file=CachePath(path);
            using(var stream=Open(path))
            using(var journal=new MemoryStream()){
                long modified=File.GetLastWriteTimeUtc(path).Ticks,resume;
                var previous=RestoreDay(file,stream,owner,modified,out resume);
                if(previous!=null){
                    using(var r=new BinaryReader(new MemoryStream(previous))){
                        while(r.BaseStream.Position<previous.Length){
                            long offset=r.ReadInt64();
                            if(offset==0){if(Data.Player!=null)Data.Player.Hunt.Break();continue;}
                            string stamp=r.ReadString(),body=r.ReadString();
                            Data.Parse(body,day+offset,stamp);
                        }
                    }
                    CachedFiles++;
                    if(stream.Length!=resume)journal.Write(previous,0,previous.Length);
                }
                stream.Position=resume;
                using(var writer=new BinaryWriter(journal,Encoding.UTF8,true)){
                    writing=writer;
                    try{Read(stream);}finally{writing=null;}
                }
                if(previous==null || resume!=position)StoreDay(file,stream,owner,modified,journal);
                head=Bytes(stream,0,(int)Math.Min(128,position));
                known[path]=Tuple.Create(position,modified);
            }
            FilesRead++;
        }
        void Dispatch(string body,long end,string stamp){
            if(writing!=null && writing.BaseStream.Length<MaxDay){writing.Write(end);writing.Write(stamp);writing.Write(body);}
            broken=false;Data.Parse(body,day+end,stamp);
        }
        void BreakBatch(){
            if(broken)return;
            broken=true;Data.Player.Hunt.Break();
            if(writing!=null && writing.BaseStream.Length<MaxDay)writing.Write(0L);
        }
        static bool Same(byte[] src,int start,int last,byte[] bytes,int count){
            if(last-start<count)return false;
            for(int j=0;j<count;j++)if(src[start+j]!=bytes[j])return false;
            return true;
        }
        void FilterLine(byte[] src,int p,int last,int offset,long end){
            if(src[p]=='*'){
                string header=Encoding.UTF8.GetString(src,p,last-p);
                if(header.Contains("Logged In As ") || header.Contains("Logged Out") || header.Contains("Entering Area: "))
                    Dispatch(header,end,Stamp(src,offset));
                return;
            }
            if(!Data.Online || src[p]!='[' || last-p<7)return;
            if(src[p+1]=='C' && last-p>9 && src[p+2]=='o' && src[p+3]=='m' && src[p+4]=='b' && src[p+5]=='a' && src[p+6]=='t' && src[p+7]==']'){
                bool fatal=src[last-1]==')' && last-p>=11 && src[last-11]=='(' && src[last-10]=='F';
                bool own=Same(src,p,last,Data.CombatPrefix,Data.CombatPrefix.Length);
                bool incoming=false;
                for(int n=p+9;!fatal && n<last;){
                    int k=Array.IndexOf(src,(byte)'o',n,last-n);if(k<0)break;
                    if(Same(src,k-1,last,Data.Recipient,Data.Recipient.Length-1)){incoming=true;break;}
                    n=k+1;
                }
                if(!fatal && !incoming && !own){BreakBatch();return;}
                Dispatch(Encoding.UTF8.GetString(src,p,last-p),end,Stamp(src,offset));return;
            }
            if(last-p>12 && last-p<=524288 && src[p+1]=='J' && src[p+6]=='B'){
                var summary=Data.ShopSummary(Encoding.UTF8.GetString(src,p,last-p),Stamp(src,offset));
                if(summary!=null)Dispatch(summary,end,Stamp(src,offset));
                return;
            }
            if(last-p>8192)return;
            if(src[p+1]=='J' || src[p+1]=='S'){
                var line=Encoding.UTF8.GetString(src,p,last-p);
                if(line.StartsWith("[Status] ",StringComparison.Ordinal)){
                    if(line.StartsWith("[Status] You earned ",StringComparison.Ordinal) || line.IndexOf("council",StringComparison.OrdinalIgnoreCase)>=0)
                        Dispatch(line,end,Stamp(src,offset));
                    return;
                }
                if(jsonEvents.Any(key=>line.StartsWith(key,StringComparison.Ordinal))){Dispatch(line,end,Stamp(src,offset));return;}
            }
            if(!loaded || Data.ChatReceived==null || last-p>2048)return;
            int close=Array.IndexOf(src,(byte)']',p,Math.Min(last-p,23));
            if(close<p+2)return;
            string tag=Encoding.ASCII.GetString(src,p+1,close-p-1);
            if(channels.Contains(tag))Data.ChatReceived(Data.Player,tag,Encoding.UTF8.GetString(src,close+1,last-close-1).Trim(),Skill.TimeCode(Stamp(src,offset)));
        }
    }
}
