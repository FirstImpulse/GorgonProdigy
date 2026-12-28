using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;

namespace GorgonProdigy {
    // GitHub's digest authenticates neither the publisher nor the build host.
    // Get the leaf from the exact signature Windows accepted, while the file is locked.
    internal static class ReleaseTrust {
        static readonly Lazy<byte[]> local=new Lazy<byte[]>(ReadInstalled);
        internal static bool Available {get{return local.Value!=null;}}
        static byte[] ReadInstalled(){
            try{
                using(var file=File.Open(UpdateInstaller.Executable,FileMode.Open,FileAccess.Read,FileShare.Read))
                    return VerifiedLeaf(file);
            }catch(Exception){return null;}
        }
        internal static void RequirePublisher(FileStream candidate){
            if(!Available || !Matches(local.Value,VerifiedLeaf(candidate)))
                throw new InvalidDataException("The update publisher could not be verified.");
        }
        internal static bool Matches(byte[] current,byte[] next){
            return current!=null && current.Length!=0 && next!=null && current.SequenceEqual(next);
        }

        [StructLayout(LayoutKind.Sequential)]
        struct FileInfoNative {
            public uint Size;
            public IntPtr Path,Handle,Subject;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct TrustData {
            public uint Size;
            public IntPtr Policy,Client;
            public uint UI,Revocation,Choice;
            public IntPtr File;
            public uint Action;
            public IntPtr State,Url;
            public uint Flags,Context;
            public IntPtr SignatureSettings;
        }
        [StructLayout(LayoutKind.Sequential)]
        struct CertHeader {
            public uint Size;
            public IntPtr Context;
        }
        [DllImport("wintrust.dll",ExactSpelling=true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern int WinVerifyTrust(IntPtr window,ref Guid action,ref TrustData data);
        [DllImport("wintrust.dll",ExactSpelling=true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern IntPtr WTHelperProvDataFromStateData(IntPtr state);
        [DllImport("wintrust.dll",ExactSpelling=true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern IntPtr WTHelperGetProvSignerFromChain(IntPtr data,uint signer,int counterSigner,uint counterIndex);
        [DllImport("wintrust.dll",ExactSpelling=true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        static extern IntPtr WTHelperGetProvCertFromChain(IntPtr signer,uint index);

        const uint NoUI=2,WholeChain=1,FileChoice=1,Verify=1,Close=2;
        const uint CheckChainExceptRoot=0x80,DisableMD2MD4=0x2000;
        internal static byte[] VerifiedLeaf(FileStream stream){
            var action=new Guid("00AAC56B-CD44-11D0-8CC2-00C04FC295EE");
            var data=new TrustData{Size=(uint)Marshal.SizeOf(typeof(TrustData)),UI=NoUI,
                Choice=FileChoice,Action=Verify,Revocation=WholeChain,Flags=CheckChainExceptRoot|DisableMD2MD4};
            var info=new FileInfoNative{Size=(uint)Marshal.SizeOf(typeof(FileInfoNative))};
            var window=new IntPtr(-1);
            try{
                info.Path=Marshal.StringToCoTaskMemUni(stream.Name);
                info.Handle=stream.SafeFileHandle.DangerousGetHandle();
                data.File=Marshal.AllocCoTaskMem((int)info.Size);
                Marshal.StructureToPtr(info,data.File,false);
                if(WinVerifyTrust(window,ref action,ref data)!=0 || data.State==IntPtr.Zero)return null;
                var provider=WTHelperProvDataFromStateData(data.State);
                if(provider==IntPtr.Zero)return null;
                var signer=WTHelperGetProvSignerFromChain(provider,0,0,0);
                if(signer==IntPtr.Zero)return null;
                var certificate=WTHelperGetProvCertFromChain(signer,0);
                if(certificate==IntPtr.Zero)return null;
                var header=(CertHeader)Marshal.PtrToStructure(certificate,typeof(CertHeader));
                if(header.Size<Marshal.SizeOf(typeof(CertHeader)) || header.Context==IntPtr.Zero)return null;
                using(var cert=new X509Certificate2(header.Context))return cert.RawData;
            }catch(Exception){return null;}
            finally{
                try{
                    if(data.State!=IntPtr.Zero){
                        data.Action=Close;
                        WinVerifyTrust(window,ref action,ref data);
                    }
                }finally{
                    Marshal.FreeCoTaskMem(data.File);
                    Marshal.FreeCoTaskMem(info.Path);
                    GC.KeepAlive(stream);
                }
            }
        }
    }
}
