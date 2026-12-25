using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;

namespace GorgonProdigy {
    public sealed partial class Overlay {
        ReleaseInfo latest;
        bool startupChecked,checking;
        Func<Task<ReleaseInfo>> queryRelease=()=>ReleaseInfo.CheckAsync(ReleaseInfo.Installed);
        Action<string> launchBrowser=url=>{
            using(var process=Process.Start(new ProcessStartInfo(url){UseShellExecute=true})){
                // The default browser owns the download. Never start an executable here.
            }
        };
        void SetupUpdates(){
            Tx("InstalledVersion").Text="Gorgon Prodigy "+ReleaseInfo.Label(ReleaseInfo.Installed);
            Tx("UpdateStatus").Text="Updates open in your browser.";
            On("CheckNow",CheckForUpdates);
            On("UpdateLater",()=>ShowNotice(false));
            On("UpdateNow",()=>OpenRelease(true));
            On("GetRelease",()=>OpenRelease(true));
            On("ReleasePage",()=>OpenRelease(false));
        }
        void CheckOnStartup(){
            if(startupChecked || !prefs.CheckUpdatesAtStartup)return;
            startupChecked=true;
            CheckForUpdates();
        }
        async void CheckForUpdates(){
            if(checking || closed)return;
            checking=true;
            Btn("CheckNow").IsEnabled=false;
            Btn("CheckNow").Content="Checking…";
            Tx("UpdateStatus").Foreground=dim;
            Tx("UpdateStatus").Text="Checking GitHub for updates…";
            ReleaseInfo result=null;
            try {
                // Keep DNS, proxies, JSON parsing and network timeouts off the WPF thread.
                result=await Task.Run(queryRelease);
            } catch(Exception) {
                // A failed check must never interrupt the tracker or prevent startup.
            }
            if(closed)return;
            checking=false;
            Btn("CheckNow").IsEnabled=true;
            Btn("CheckNow").Content="Check now";
            DisplayRelease(result);
        }
        void ShowNotice(bool visible){
            Vis("UpdateBanner",visible);
            Layout();
        }
        void DisplayRelease(ReleaseInfo result){
            var status=Tx("UpdateStatus");
            if(result==null){
                status.Foreground=dim;
                status.Text="Couldn’t check GitHub. Try again or open the releases page.";
                return;
            }
            latest=result;
            bool offer=result.Newer, direct=result.Download!=null;
            string caption=result.Tag+" available";
            Tx("UpdateTitle").Text=caption;
            Tx("UpdateTitle").ToolTip=caption;
            Btn("UpdateNow").Content=direct?"Download":"View release";
            Btn("GetRelease").Content="Download "+result.Tag;
            Btn("ReleasePage").Content=offer?"Release notes":"View releases";
            Btn("UpdateNow").ToolTip=offer && direct?"Download from GitHub in your browser. Close this copy before opening the new EXE.":"Open the release on GitHub.";
            Btn("GetRelease").ToolTip=Btn("UpdateNow").ToolTip;
            status.Foreground=offer?gold:green;
            status.Text=!offer?"You’re up to date.":direct?
                result.Tag+" is available. Close this copy before running the new EXE.":
                result.Tag+" is available. Check the release page for files.";
            Vis("GetRelease",offer && direct);
            ShowNotice(offer);
        }
        void OpenRelease(bool download){
            if(download && (latest==null || !latest.Newer))return;
            string url=latest!=null && latest.Newer?latest.Page:ReleaseInfo.LatestPage;
            bool direct=download && latest!=null && latest.Download!=null;
            if(direct)url=latest.Download;
            try{
                launchBrowser(url);
                if(direct){
                    ShowNotice(false);
                    Tx("UpdateStatus").Foreground=dim;
                    Tx("UpdateStatus").Text="Check your browser’s downloads. Close this copy before starting "+latest.Tag+".";
                }
            }catch(Exception){
                if(page!=2)OpenOptions();
                Tx("UpdateStatus").Foreground=gold;
                Tx("UpdateStatus").Text="Couldn’t open a browser. Visit github.com/FirstImpulse/GorgonProdigy/releases";
            }
        }
    }
}
