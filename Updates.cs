using System;
using System.Net.Http;
using System.Reflection;
using System.Security.Authentication;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace GorgonProdigy {
    internal sealed class ReleaseInfo {
        const string Repository="FirstImpulse/GorgonProdigy";
        const string Api="https://api.github.com/repos/"+Repository+"/releases/latest";
        const string Releases="https://github.com/"+Repository+"/releases";
        internal const string LatestPage=Releases+"/latest";
        internal const int Limit=512*1024;
        internal static readonly Version Installed=Assembly.GetExecutingAssembly().GetName().Version;
        internal static string Label(Version version){
            return "v"+version.ToString(version.Revision>0?4:version.Build>0?3:2);
        }

        public string Tag {get;private set;}
        public string Download {get;private set;}
        public string Page {get{return Releases+"/tag/"+Tag;}}
        public bool Newer {get;private set;}

        // Only read release metadata. Never use a server-provided URL as a shell target.
        sealed class Release {
            public string tag_name {get;set;}
            public bool? draft {get;set;}
            public bool? prerelease {get;set;}
            public Asset[] assets {get;set;}
        }
        sealed class Asset {
            public string name {get;set;}
            public string state {get;set;}
            public long size {get;set;}
            public string browser_download_url {get;set;}
        }
        static Version Normalize(Version value){
            return new Version(value.Major,value.Minor,Math.Max(0,value.Build),Math.Max(0,value.Revision));
        }
        internal static ReleaseInfo Parse(string json,Version current){
            if(String.IsNullOrWhiteSpace(json) || json.Length>Limit)return null;
            var parser=new JavaScriptSerializer {MaxJsonLength=Limit,RecursionLimit=24};
            Release release;
            try {release=parser.Deserialize<Release>(json);}
            catch(ArgumentException){return null;}
            catch(InvalidOperationException){return null;}
            catch(FormatException){return null;}
            catch(OverflowException){return null;}
            if(release==null || release.draft!=false || release.prerelease!=false)return null;
            string tag=release.tag_name;
            if(tag==null || tag.Length>26 || !Regex.IsMatch(tag,@"\Av?[0-9]{1,5}(?:\.[0-9]{1,5}){1,3}\z"))return null;
            string number=tag.TrimStart('v');
            Version version;
            if(!Version.TryParse(number,out version))return null;
            var info=new ReleaseInfo {Tag=tag,Newer=Normalize(version)>Normalize(current)};
            if(release.assets!=null){
                foreach(string filename in new[]{"GorgonProdigy-v"+number+".exe","GorgonProdigy.exe"}){
                    string expected=Releases+"/download/"+tag+"/"+filename;
                    foreach(var asset in release.assets){
                        if(asset!=null && asset.name==filename && asset.state=="uploaded" && asset.size>0 &&
                           String.Equals(asset.browser_download_url,expected,StringComparison.Ordinal)){
                            info.Download=expected;
                            return info;
                        }
                    }
                }
            }
            return info;
        }
        internal static async Task<ReleaseInfo> CheckAsync(Version current){
            using(var handler=new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseDefaultCredentials=false,
                SslProtocols=SslProtocols.Tls12})
            using(var client=new HttpClient(handler)){
                client.Timeout=TimeSpan.FromSeconds(8);
                client.MaxResponseContentBufferSize=Limit;
                client.DefaultRequestHeaders.UserAgent.ParseAdd("GorgonProdigy/"+current.ToString(2));
                client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
                using(var response=await client.GetAsync(Api).ConfigureAwait(false)){
                    if(!response.IsSuccessStatusCode)return null;
                    string json=await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    return Parse(json,current);
                }
            }
        }
    }
}
