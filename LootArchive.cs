using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace GorgonProdigy {
    // Store parsed facts only. A folder and a character/server pair have their own archive.
    // Current log records win on replay, including manual session boundaries.
    internal sealed class LootArchive {
        readonly string directory;
        readonly HashSet<string> damaged=new HashSet<string>();
        readonly HashSet<Character> loaded=new HashSet<Character>();
        readonly Dictionary<string,int> saved=new Dictionary<string,int>();
        Task pending;
        bool restored;
        DateTime next;
        internal volatile bool Failed;
        internal LootArchive(string path){directory=path;}
        string FileFor(string folder,string player){
            string key=Path.GetFullPath(folder).TrimEnd('\\','/').ToUpperInvariant()+"\0"+player.ToUpperInvariant();
            using(var hash=SHA256.Create()){
                return Path.Combine(directory,BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(key))).Replace("-","")+".loot");
            }
        }
        internal void Restore(Reader reader){
            if(reader.NeedReload)return;
            restored=true;
            foreach(var ch in reader.Data.Players.Values){
                if(!loaded.Add(ch))continue;
                string file=FileFor(reader.Folder,ch.Key);
                if(!File.Exists(file))continue;
                var live=ch.Loot.Entries;
                try{
                    var ids=new HashSet<long>(live.Select(x=>x.Id));
                    var extra=new List<LootEvent>();
                    using(var b=new BinaryReader(new GZipStream(File.OpenRead(file),CompressionMode.Decompress))){
                        if(b.ReadString()!="GP-Loot-1")throw new InvalidDataException();
                        int count=b.ReadInt32();
                        if(count<0 || count>20000000)throw new InvalidDataException();
                        for(int i=0;i<count;i++){
                            var x=new LootEvent{Id=b.ReadInt64(),At=b.ReadInt64(),Session=b.ReadInt64(),Start=b.ReadInt64(),
                                Source=b.ReadInt64(),XP=b.ReadInt64(),Seconds=b.ReadInt64(),Area=b.ReadString(),Mob=b.ReadString(),
                                Type=b.ReadInt32(),Quantity=b.ReadInt32(),Name=b.ReadString(),Flags=b.ReadString()};
                            if(x.At<=0 || x.At>DateTime.MaxValue.Ticks/TimeSpan.TicksPerSecond)throw new InvalidDataException();
                            if(ids.Add(x.Id))extra.Add(x);
                        }
                        if(b.ReadString()!="End")throw new InvalidDataException();
                    }
                    if(extra.Count!=0){
                        live.AddRange(extra);live.Sort((a,b)=>a.Id.CompareTo(b.Id));reader.Data.LootRevision++;
                    }
                }catch(Exception){Failed=true;damaged.Add(file);}
            }
        }
        void Write(string file,LootEvent[] rows){
            string temp=file+".tmp";
            try{
                Directory.CreateDirectory(directory);
                using(var b=new BinaryWriter(new GZipStream(File.Create(temp),CompressionMode.Compress))){
                    b.Write("GP-Loot-1");b.Write(rows.Length);
                    foreach(var x in rows){
                        b.Write(x.Id);b.Write(x.At);b.Write(x.Session);b.Write(x.Start);b.Write(x.Source);b.Write(x.XP);
                        b.Write(x.Seconds);b.Write(x.Area);b.Write(x.Mob);b.Write(x.Type);b.Write(x.Quantity);b.Write(x.Name);b.Write(x.Flags);
                    }
                    b.Write("End");
                }
                if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);
            }catch(Exception){Failed=true;}
        }
        internal void Save(Reader reader,bool finish){
            // A character can appear for the first time after replay has finished.
            if(reader!=null && restored && loaded.Count!=reader.Data.Players.Count)Restore(reader);
            if(pending!=null && !pending.IsCompleted){
                if(!finish)return;
                pending.Wait();
            }
            if(reader==null || !restored || (!finish && (reader.NeedReload || DateTime.UtcNow<next)))return;
            next=DateTime.UtcNow.AddMinutes(1);
            var snapshots=new Dictionary<string,LootEvent[]>();
            foreach(var ch in reader.Data.Players.Values){
                if(!loaded.Contains(ch))continue;
                string file=FileFor(reader.Folder,ch.Key);
                var rows=ch.Loot.Entries;
                int count;
                if(rows.Count==0 || damaged.Contains(file) || (!Failed && saved.TryGetValue(file,out count) && count==rows.Count))continue;
                snapshots[file]=rows.ToArray();saved[file]=rows.Count;
            }
            if(snapshots.Count==0)return;
            pending=Task.Run(()=>{foreach(var pair in snapshots)Write(pair.Key,pair.Value);});
            if(finish)pending.Wait();
        }
    }
}
