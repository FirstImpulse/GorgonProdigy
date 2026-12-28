using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        ReleaseInfo latest;
        bool startupChecked,checking,publisherReady;
        Func<bool> checkPublisher=()=>ReleaseTrust.Available;
        bool installing;
        CancellationTokenSource downloading;
        Func<ReleaseInfo,CancellationToken,Task<byte[]>> fetchUpdate=(release,token)=>release.DownloadAsync(token);
        Action<ReleaseInfo,byte[]> installUpdate=UpdateInstaller.Apply;
        Func<Task<ReleaseInfo>> queryRelease=()=>ReleaseInfo.CheckAsync(ReleaseInfo.Installed);
        Action<string> launchBrowser=url=>{
            using(var process=Process.Start(new ProcessStartInfo(url){UseShellExecute=true})){}
        };
        void ShowInstalledFile(){
            string path=UpdateInstaller.Executable;
            Tx("InstalledFile").Text=Path.GetFileName(path);
            Tx("InstalledFile").ToolTip=path;
            Vis("RenameWarning",UpdateInstaller.RenameFailed);
        }
        void SetupUpdates(){
            Tx("InstalledVersion").Text="Gorgon Prodigy "+ReleaseInfo.Label(ReleaseInfo.Installed);
            ShowInstalledFile();
            // On update, the window is prepared before the old version exits.
            win.Loaded+=delegate{ShowInstalledFile();};
            Tx("UpdateStatus").Text="Check for a newer version on GitHub.";
            win.Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){
                if(installing)e.Cancel=true;
                else if(downloading!=null)downloading.Cancel();
            };
            On("CheckNow",CheckForUpdates);
            On("UpdateLater",()=>ShowNotice(false));
            On("UpdateNow",DownloadAndRestart);
            On("GetRelease",DownloadAndRestart);
            On("ReleasePage",OpenRelease);
        }
        void CheckOnStartup(){
            if(startupChecked || !prefs.CheckUpdatesAtStartup)return;
            startupChecked=true;
            CheckForUpdates();
        }
        async void CheckForUpdates(){
            if(checking || closed || downloading!=null)return;
            checking=true;
            Btn("CheckNow").IsEnabled=Btn("UpdateNow").IsEnabled=Btn("GetRelease").IsEnabled=false;
            Btn("CheckNow").Content="Checking…";
            Tx("UpdateStatus").Foreground=dim;
            Tx("UpdateStatus").Text="Checking GitHub for updates…";
            publisherReady=false;
            ReleaseInfo result=null;
            try {
                // Keep DNS, proxies, JSON parsing and network timeouts off the WPF thread.
                result=await Task.Run(queryRelease);
                publisherReady=result!=null && result.CanInstall && await Task.Run(checkPublisher);
            } catch(Exception) {
                // A failed check must never interrupt the tracker or prevent startup.
            }
            if(closed)return;
            checking=false;
            Btn("CheckNow").IsEnabled=Btn("UpdateNow").IsEnabled=Btn("GetRelease").IsEnabled=true;
            Btn("CheckNow").Content="Check now";
            DisplayRelease(result);
        }
        void ShowNotice(bool visible){
            Vis("UpdateBanner",visible);
            Layout();
        }
        void DisplayRelease(ReleaseInfo result){
            var status=Tx("UpdateStatus");
            latest=result;
            if(result==null || result.UnderReview){
                Vis("UpdateDot",false);
                Vis("GetRelease",false);
                Vis("ReleasePage",false);
                ShowNotice(false);
                if(result!=null){
                    status.Foreground=result.Newer?gold:green;
                    status.Text=result.Newer?"This update is on hold.":"You’re up to date.";
                    return;
                }
                status.Foreground=dim;
                status.Text="Couldn’t check GitHub. Try again later.";
                return;
            }
            bool offer=result.Newer, direct=result.CanInstall && publisherReady;
            Vis("ReleasePage",offer);
            Vis("UpdateDot",offer);
            string caption=result.Tag+" available";
            Tx("UpdateTitle").Text=caption;
            Tx("UpdateTitle").ToolTip=caption;
            Btn("UpdateNow").Content=direct?"Download & restart":"View release";
            Btn("GetRelease").Content="Download & restart";
            Btn("ReleasePage").Content=offer?"Release notes":"View releases";
            string filename=UpdateInstaller.VersionedName(result.Target);
            Btn("UpdateNow").ToolTip=offer && direct?"Verify and restart as "+filename+" in this folder.":"Open the release on GitHub.";
            Btn("GetRelease").ToolTip=Btn("UpdateNow").ToolTip;
            status.Foreground=offer?gold:green;
            status.Text=!offer?"You’re up to date.":direct?
                result.Tag+" is available. The tracker will restart as "+filename+" in this folder. Shortcuts may need updating.":
                result.Tag+" is available. Review the release notes on GitHub.";
            Vis("GetRelease",offer && direct);
            ShowNotice(offer);
        }
        void OpenRelease(){
            if(latest==null || !latest.Newer || latest.UnderReview)return;
            string url=latest.Page;
            try{
                launchBrowser(url);
            }catch(Exception){
                if(page!=2)OpenOptions();
                SettingsTab("Updates");
                Tx("UpdateStatus").Foreground=gold;
                Tx("UpdateStatus").Text="Couldn’t open a browser. Visit github.com/FirstImpulse/GorgonProdigy/releases";
            }
        }
        void Updating(bool busy){
            foreach(string name in new[]{"CheckNow","GetRelease","ReleasePage","UpdateNow","UpdateLater"})
                Btn(name).IsEnabled=!busy;
            Vis("UpdateLater",!busy);
        }
        void ProgressText(string title,string detail){
            Tx("UpdateTitle").Text=title;
            Tx("UpdateTitle").ToolTip=detail;
            Tx("UpdateStatus").Text=detail;
            Tx("UpdateStatus").Foreground=gold;
        }
        async void DownloadAndRestart(){
            if(checking || downloading!=null || closed || latest==null || !latest.Newer)return;
            var release=latest;
            if(release.UnderReview)return;
            if(!publisherReady || !release.CanInstall){OpenRelease();return;}
            string problem=null;
            downloading=new CancellationTokenSource();
            var token=downloading.Token;
            Updating(true);
            Btn("UpdateNow").Content=Btn("GetRelease").Content="Downloading…";
            ProgressText(release.Tag,"Downloading and verifying "+release.Tag+" from GitHub…");
            bool restart=false;
            try{
                byte[] data=await Task.Run(()=>fetchUpdate(release,token),token);
                if(closed || token.IsCancellationRequested)return;
                Remember();
                if(saveError){
                    problem="Couldn’t save your settings. Check the settings folder before updating.";
                }else{
                    installing=true;
                    ticker.Stop();
                    win.IsEnabled=false;
                    Btn("UpdateNow").Content=Btn("GetRelease").Content="Restarting…";
                    ProgressText(release.Tag,"Installing the update. The tracker will reopen automatically.");
                    await Task.Run(()=>installUpdate(release,data));
                    restart=true;
                }
            }catch(UpdateInstaller.RecoveryException ex){
                problem=ex.Message;
            }catch(UnauthorizedAccessException){
                problem="The EXE or its folder is read-only. Download manually from Release notes or run the tracker from a writable folder.";
            }catch(InvalidDataException){
                problem="File or publisher verification failed. Your tracker was not replaced.";
            }catch(BadImageFormatException){
                problem="The downloaded file is not a valid tracker. Open Release notes.";
            }catch(Exception){
                problem=installing?"Couldn’t replace or start the new EXE. Close other copies and try again, or open Release notes.":
                    "Couldn’t download the update. Check your connection and try again.";
            }finally{
                if(installing && !closed && !restart)ticker.Start();
                installing=false;
                downloading.Dispose();downloading=null;
                if(!closed && !restart){
                    win.IsEnabled=true;
                    Updating(false);
                }
            }
            if(closed)return;
            if(restart){win.Close();return;}
            if(page!=2)OpenOptions();
            SettingsTab("Updates");
            Btn("UpdateNow").Content=Btn("GetRelease").Content="Retry update";
            ProgressText("Update failed",problem);
            ShowNotice(true);
        }
    }
}
