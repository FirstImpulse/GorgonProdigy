using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        void SourceLine(string name,string state,string hint,bool ok){
            var box=new StackPanel();
            box.Children.Add(Pair(CardLabel(name,13.5,Surface("TextInk"),true),CardLabel(state,12.5,ok?green:gold,true)));
            box.Children.Add(LootLine(hint,12,HintInk));
            LootRows.Children.Add(Tile(box));
        }
        void DiagnosticsPage(){
            Navigate("Diagnostics",()=>{
                var data=feed==null?null:feed.Data;
                bool live=data!=null && !feed.NeedReload && feed.Issue==null && active!=null;
                LootAction("Refresh",false,()=>{
                    if(feed!=null && !testing){feed.CheckSheet(true);ReadInventory();}
                    DrawTool(false);
                });
                LootAction("Log settings",false,()=>OptionsSection("Logs"));
                LootHeading(active==null?"Waiting for a character":active.Name+"   ·   "+active.Server,
                    live && data.Online?"Logged in":"Waiting for live messages");
                bool reading=feed!=null && !feed.NeedReload && feed.Issue==null && feed.FilePath!=null;
                SourceLine("Daily chat logs",reading?"Reading":loading?"Loading":"Check logs",
                    feed==null?"Reading history…":feed.Issue??(feed.NeedReload?"Waiting to reload logs.":feed.FilePath==null?
                    "Enable chat logging and log in again.":Path.GetFileName(feed.FilePath)+"   ·   "+feed.FilesRead+" files loaded"),reading);
                if(feed!=null)SourceLine("History cache",feed.CachedFiles+" reused",feed.CacheIssue??"Only game events are cached. Chat messages stay out of the cache.",feed.CacheIssue==null);
                bool xp=live && data.LoginAwards+data.LoginRegular>0;
                SourceLine("XP messages",xp?"Detected":"Waiting",xp?Num(data.LoginAwards)+" Prodigy   ·   "+Num(data.LoginRegular)+" regular gains this login":
                    "Enable XP status messages. Basic tracking works without VIP.",xp);
                bool combat=live && data.HasCombat;
                SourceLine("Combat log",combat?"Detected":"Waiting",combat?"Combat entries found. Only matched kills give target estimates.":
                    "Enable combat logging and use an ability.",combat);
                string state=feed==null?"Waiting":feed.ClientStatus;
                SourceLine("Player.log",state,"Optional client records improve the combat timer.",state=="Reading");
                bool report=active!=null && active.Report!=null && feed!=null && feed.SheetIssue==null;
                SourceLine("Character sheet",report?"Loaded":"Optional",report?Snapshot(false):
                    (feed==null?null:feed.SheetIssue)??"Export a character sheet for quests, levels and favor.",report);
                SourceLine("Storage report",storage==null?"Optional":DateTime.Now-storage.At>=TimeSpan.FromHours(1)?"Check age":"Loaded",
                    StorageLabel,storage!=null && DateTime.Now-storage.At<TimeSpan.FromHours(1));
                bool failure=archive!=null && archive.Failed;
                SourceLine("Loot history",failure?"Read or write issue":active==null?"Waiting":"Loaded",
                    failure?"Check local file access. Damaged files are left untouched.":active==null?"Waiting for a login.":
                    Num(active.Loot.Entries.Count(x=>x.Pickup && x.Verified))+" verified pickups. Detailed receipts need non-combat logging.",!failure && active!=null);
                Section("Local backups");
                var root=Path.GetDirectoryName(Settings.FileName);
                string error=saveError?"Settings could not be saved.":LocalBackup.LastError;
                if(error!=null)Detail(error,gold);
                Detail("Before the first change each day, the tracker saves a copy. It keeps seven copies per file. Close the tracker before restoring.");
                if(!testing){
                    foreach(string folder in new[]{Path.Combine(root,"Backups"),Path.Combine(root,"Loot","Backups")}){
                        try{
                            var last=Directory.Exists(folder)?Directory.GetFiles(folder,"*.bak").OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault():null;
                            Detail((folder==Path.Combine(root,"Backups")?"Settings":"Loot")+"   ·   "+
                                (last==null?"Waiting for a saved change":File.GetLastWriteTime(last).ToString("MMM d, HH:mm",US)));
                        }catch(Exception){Detail("Cannot inspect this backup folder.",gold);}
                    }
                    LootRows.Children.Add(Chip("Open local data folder",false,()=>{
                        try{System.Diagnostics.Process.Start("explorer.exe","\""+root+"\"");}
                        catch(Exception){Foot(root);}
                    }));
                }
                Foot("Reports are snapshots. Export again after inventory changes. Nothing on this page is uploaded.");
            });
        }
    }
}
