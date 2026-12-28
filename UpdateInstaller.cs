using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

namespace GorgonProdigy {
    // A single-file update. Only the running application's path can be replaced.
    internal static class UpdateInstaller {
        const string RestartFlag="--after-update";
        const string SignalPrefix=@"Local\GorgonProdigy.Update.";
        const int PrepareTimeout=20000;
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern bool MoveFileEx(string existing,string destination,int flags);
        const int ReplaceExisting=1,WriteThrough=8;
        // Assembly.Location keeps the launch path after a Windows file rename.
        // Use the new path for another update during this same process.
        internal static string Executable {get;private set;}
        internal static bool RenameFailed {get;private set;}
        static UpdateInstaller(){Executable=Assembly.GetEntryAssembly().Location;}
        internal static string VersionedName(Version version){
            return "GorgonProdigy-"+ReleaseInfo.Label(version)+".exe";
        }

        // Older installers start the new process at the original filename. Move
        // only after the handoff, when the old process can no longer roll back.
        static void FinishRename(){
            string name=VersionedName(ReleaseInfo.Installed);
            string directory=Path.GetDirectoryName(Executable);
            for(int attempt=0;attempt<4;attempt++){
                try{
                    if((File.GetAttributes(Executable)&FileAttributes.ReparsePoint)!=0 ||
                       AssemblyName.GetAssemblyName(Executable).FullName!=Assembly.GetEntryAssembly().FullName)break;
                    for(int copy=1;copy<=100;copy++){
                        string file=copy==1?name:Path.GetFileNameWithoutExtension(name)+" ("+
                            copy.ToString(CultureInfo.InvariantCulture)+").exe";
                        string target=Path.Combine(directory,file);
                        if(String.Equals(target,Executable,StringComparison.OrdinalIgnoreCase))return;
                        // Never replace a different download, even if it appeared
                        // between checking the destination and moving our file.
                        if(File.Exists(target) || Directory.Exists(target))continue;
                        try{File.Move(Executable,target);}
                        catch(IOException){
                            if(File.Exists(target) || Directory.Exists(target))continue;
                            throw;
                        }
                        Executable=target;
                        return;
                    }
                    break;
                }
                catch(UnauthorizedAccessException){}
                catch(IOException){}
                catch(BadImageFormatException){break;}
                catch(System.Security.SecurityException){break;}
                if(attempt<3)Thread.Sleep(100*(attempt+1));
            }
            // Keep the current name if the destination is locked.
            RenameFailed=true;
        }
        static string Backup(string exe,string ticket){
            return Path.Combine(Path.GetDirectoryName(exe),"GorgonProdigy-"+ticket+".bak");
        }
        internal static void VerifyFile(string path,ReleaseInfo release){
            using(var input=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
                release.Verify(input);
                ReleaseTrust.RequirePublisher(input);
                var identity=AssemblyName.GetAssemblyName(path);
                if(identity.Name!="GorgonProdigy" || identity.Version!=release.Target ||
                   FileVersionInfo.GetVersionInfo(path).ProductName!="Gorgon Prodigy")
                    throw new InvalidDataException("This file is not the expected version of Gorgon Prodigy.");
            }
        }
        static void RemoveTemporary(string path){
            try{File.Delete(path);}
            catch(IOException){}
            catch(UnauthorizedAccessException){}
        }

        // Run on a worker. On success the main window must close normally so the
        // new process can take over the single-instance mutex and global shortcut.
        internal static void Apply(ReleaseInfo release,byte[] data){
            if(!release.CanInstall || release.Target<=ReleaseInfo.Installed || !ReleaseTrust.Available)
                throw new InvalidDataException("A newer verified release is required.");
            string exe=Executable;
            var current=Assembly.GetEntryAssembly().GetName();
            if(current.Name!="GorgonProdigy" || AssemblyName.GetAssemblyName(exe).FullName!=current.FullName ||
               (File.GetAttributes(exe)&(FileAttributes.ReadOnly|FileAttributes.ReparsePoint))!=0)
                throw new UnauthorizedAccessException();
            using(var bytes=new MemoryStream(data,false))release.Verify(bytes);

            string ticket=Guid.NewGuid().ToString("N");
            string backup=Backup(exe,ticket),pending=backup+".tmp";
            bool created=false;
            try{
                using(var output=new FileStream(pending,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    created=true;
                    output.Write(data,0,data.Length);
                    output.Flush(true);
                }
                VerifyFile(pending,release);
                using(var ready=new EventWaitHandle(false,EventResetMode.ManualReset,SignalPrefix+ticket+".ready"))
                using(var proceed=new EventWaitHandle(false,EventResetMode.ManualReset,SignalPrefix+ticket+".go")){
                    try{
                        File.Replace(pending,exe,backup);
                        created=false;
                        Process child;
                        using(var parent=Process.GetCurrentProcess())
                        using(var guard=File.Open(exe,FileMode.Open,FileAccess.Read,FileShare.Read)){
                            release.Verify(guard);
                            var start=new ProcessStartInfo(exe){
                                UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(exe),
                                Arguments=RestartFlag+" "+parent.Id.ToString(CultureInfo.InvariantCulture)+" "+ticket
                            };
                            child=Process.Start(start);
                        }
                        using(child){
                            if(child==null)throw new IOException("Could not open the new version.");
                            var timer=Stopwatch.StartNew();
                            while(!ready.WaitOne(100)){
                                if(child.HasExited || timer.ElapsedMilliseconds>PrepareTimeout)
                                    throw new IOException("The new version could not start.");
                            }
                            if(child.HasExited || !proceed.Set())throw new IOException("Could not restart.");
                        }
                    }catch(Exception){
                        // ReplaceFile may have moved the old file before reporting an error.
                        if(File.Exists(backup)){
                            // The backup is still mapped by this process. ReplaceFile needs
                            // write access to its source, but a same-volume rename does not.
                            if(!MoveFileEx(backup,exe,ReplaceExisting|WriteThrough))
                                throw new RecoveryException(backup,new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error()));
                        }
                        throw;
                    }
                }
            }finally{
                if(created)RemoveTemporary(pending);
            }
        }

        internal sealed class RecoveryException : IOException {
            internal RecoveryException(string backup,Exception cause)
                : base("Could not restore the previous EXE. The backup is at "+backup,cause){}
        }

        internal static bool IsRestart(string[] args){
            return args.Length>0 && args[0]==RestartFlag;
        }

        // No file names or download URLs are accepted on the command line.
        internal static bool AcceptRestart(string[] args,Action prepare){
            int id; Guid ticketId;
            if(!IsRestart(args) || args.Length!=3 ||
               !Int32.TryParse(args[1],NumberStyles.None,CultureInfo.InvariantCulture,out id) ||
               !Guid.TryParseExact(args[2],"N",out ticketId))return false;
            string ticket=ticketId.ToString("N"),backup=Backup(Executable,ticket);
            try{
                using(var parent=Process.GetProcessById(id))
                using(var ready=EventWaitHandle.OpenExisting(SignalPrefix+ticket+".ready"))
                using(var proceed=EventWaitHandle.OpenExisting(SignalPrefix+ticket+".go")){
                    if(parent.HasExited || !File.Exists(backup))return false;
                    var previous=AssemblyName.GetAssemblyName(backup);
                    if(previous.Name!="GorgonProdigy" || previous.Version>=ReleaseInfo.Installed)return false;
                    prepare();
                    if(!ready.Set() || !proceed.WaitOne(PrepareTimeout+5000))return false;
                    if(!parent.WaitForExit(30000))return false;
                }
                RemoveTemporary(backup);
                FinishRename();
                return true;
            }catch(Exception){
                // The previous process monitors readiness and handles rollback.
                return false;
            }
        }
    }
}
