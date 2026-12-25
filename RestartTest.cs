// Separate test binaries compiled in a fresh fixture directory. Never part of the tracker.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;

[assembly:AssemblyProduct("Gorgon Prodigy")]
#if NEXT_BUILD
[assembly:AssemblyVersion("1.11.0.0")]
#else
[assembly:AssemblyVersion("1.10.0.0")]
#endif

namespace GorgonProdigy {
    static class RestartTest {
        static string exe=Assembly.GetEntryAssembly().Location;
        static string dir=Path.GetDirectoryName(exe);
        static string FileInTest(string name){return Path.Combine(dir,name);}
        static string Digest(byte[] data){
            using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(data)).Replace("-","").ToLowerInvariant();
        }
        static ReleaseInfo Example(byte[] data,string version){
            string json=@"{'tag_name':'vVERSION','draft':false,'prerelease':false,'assets':[
                {'name':'GorgonProdigy-vVERSION.exe','size':SIZE,'state':'uploaded','digest':'sha256:HASH',
                'browser_download_url':'https://github.com/FirstImpulse/GorgonProdigy/releases/download/vVERSION/GorgonProdigy-vVERSION.exe'}]}";
            return ReleaseInfo.Parse(json.Replace('\'','"').Replace("VERSION",version)
                .Replace("SIZE",data.Length.ToString()).Replace("HASH",Digest(data)),ReleaseInfo.Installed);
        }
        static void ExpectFailure(Action test,string label){
            string previous=Digest(File.ReadAllBytes(exe));
            bool failed=false;
            try{test();}catch(UpdateInstaller.RecoveryException){throw;}catch(InvalidDataException){failed=true;}catch(IOException){failed=true;}catch(UnauthorizedAccessException){failed=true;}
            if(!failed || Digest(File.ReadAllBytes(exe))!=previous || Directory.GetFiles(dir,"GorgonProdigy-*.bak*").Length!=0)
                throw new Exception("Failed to preserve original in "+label);
            Console.WriteLine("PASS "+label);
        }
        static int Main(string[] args){
            try{
#if NEXT_BUILD
                if(!UpdateInstaller.AcceptRestart(args,()=>{
                    if(File.Exists(FileInTest("simulate-failure")))throw new Exception("Simulated startup failure");
                }))return 4;
                File.WriteAllText(FileInTest("restarted.txt"),exe+"|"+ReleaseInfo.Installed);
#else
                string next=FileInTest("candidate.bin");
                if(!File.Exists(next) || !File.Exists(FileInTest("fixture-only")))return 2;
                byte[] data=File.ReadAllBytes(next);
                var release=Example(data,"1.11");
                ExpectFailure(()=>UpdateInstaller.Apply(release,data.Take(data.Length-1).ToArray()),"incomplete update rejected");
                var corrupt=(byte[])data.Clone();corrupt[corrupt.Length-2]^=1;
                ExpectFailure(()=>UpdateInstaller.Apply(release,corrupt),"checksum mismatch rejected");
                ExpectFailure(()=>UpdateInstaller.Apply(Example(data,"1.12"),data),"incorrect assembly version rejected");
                ExpectFailure(()=>UpdateInstaller.Apply(Example(data,"1.9"),data),"downgrade rejected");
                using(var locked=File.Open(exe,FileMode.Open,FileAccess.Read,FileShare.Read)){
                    ExpectFailure(()=>UpdateInstaller.Apply(release,data),"locked EXE left in place");
                }
                File.WriteAllText(FileInTest("simulate-failure"),"");
                ExpectFailure(()=>UpdateInstaller.Apply(release,data),"failed startup restores original and removes temporary files");
                File.Delete(FileInTest("simulate-failure"));
                UpdateInstaller.Apply(release,data);
                if(File.Exists(FileInTest("restarted.txt")))throw new Exception("Second instance started early");
                Console.WriteLine("PASS child waits for parent exit");
#endif
                return 0;
            }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        }
    }
}
