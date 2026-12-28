using System;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace GorgonProdigy {
    internal sealed class ReleaseInfo {
        const string Repository="FirstImpulse/GorgonProdigy";
        const string Api="https://api.github.com/repos/"+Repository+"/releases/latest";
        const string Releases="https://github.com/"+Repository+"/releases";
        internal const int Limit=512*1024;
        internal static readonly Version Installed=Assembly.GetExecutingAssembly().GetName().Version;
        internal static string Label(Version version){
            return "v"+version.ToString(version.Revision>0?4:version.Build>0?3:2);
        }

        public string Tag {get;private set;}
        public string Download {get;private set;}
        public string Page {get{return Releases+"/tag/"+Tag;}}
        public bool Newer {get;private set;}
        public Version Target {get;private set;}
        internal const int MaxExeBytes=32*1024*1024;
        internal long Size {get;private set;}
        string digest;
        const string HeldDigest="26932e6a4e119c10c4960d7558c63dc834f43df50100d83f82a882042a9b78bf";
        public bool UnderReview {get{return Target==new Version(1,25,0,0) ||
            String.Equals(digest,HeldDigest,StringComparison.OrdinalIgnoreCase);}}
        public bool CanInstall {get{return !UnderReview && Newer && Download!=null && digest!=null && Size>0 && Size<=MaxExeBytes;}}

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
            public string digest {get;set;}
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
            var info=new ReleaseInfo {Tag=tag,Target=Normalize(version),Newer=Normalize(version)>Normalize(current)};
            if(release.assets!=null){
                foreach(string filename in new[]{"GorgonProdigy-v"+number+".exe","GorgonProdigy.exe"}){
                    string expected=Releases+"/download/"+tag+"/"+filename;
                    foreach(var asset in release.assets){
                        if(asset!=null && asset.name==filename && asset.state=="uploaded" && asset.size>0 &&
                           String.Equals(asset.browser_download_url,expected,StringComparison.Ordinal)){
                            info.Download=expected;
                            info.Size=asset.size;
                            if(asset.digest!=null && Regex.IsMatch(asset.digest,@"\Asha256:[a-fA-F0-9]{64}\z"))
                                info.digest=asset.digest.Substring(7);
                            return info;
                        }
                    }
                }
            }
            return info;
        }
        static HttpClient Client(Version current,long limit,int seconds){
            var handler=new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false,UseDefaultCredentials=false,
                SslProtocols=SslProtocols.Tls12};
            var client=new HttpClient(handler){Timeout=TimeSpan.FromSeconds(seconds),MaxResponseContentBufferSize=limit};
            client.DefaultRequestHeaders.UserAgent.ParseAdd("GorgonProdigy/"+current.ToString(2));
            return client;
        }
        internal static async Task<ReleaseInfo> CheckAsync(Version current){
            using(var client=Client(current,Limit,8)){
                client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
                using(var response=await client.GetAsync(Api).ConfigureAwait(false)){
                    if(!response.IsSuccessStatusCode)return null;
                    string json=await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    return Parse(json,current);
                }
            }
        }
        internal static bool AssetHost(Uri uri){
            return uri!=null && uri.IsAbsoluteUri && uri.Scheme==Uri.UriSchemeHttps && uri.IsDefaultPort &&
                uri.UserInfo.Length==0 && uri.Fragment.Length==0 &&
                (uri.Host=="release-assets.githubusercontent.com" || uri.Host=="objects.githubusercontent.com" ||
                 uri.Host=="github-releases.githubusercontent.com");
        }
        internal void Verify(Stream input){
            if(!CanInstall || input.Length!=Size)throw new InvalidDataException("Unexpected download size.");
            input.Position=0;
            using(var sha=SHA256.Create()){
                string actual=BitConverter.ToString(sha.ComputeHash(input)).Replace("-","");
                if(!String.Equals(actual,digest,StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("The download did not match the GitHub checksum.");
            }
        }
        internal async Task<byte[]> DownloadAsync(CancellationToken cancel){
            if(!CanInstall || !ReleaseTrust.Available)throw new InvalidDataException("In-app installation requires a trusted publisher.");
            var uri=new Uri(Download);
            using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancel))
            using(var client=Client(Installed,MaxExeBytes,45)){
                timeout.CancelAfter(TimeSpan.FromSeconds(45));
                for(int redirect=0;redirect<=3;redirect++){
                    using(var response=await client.GetAsync(uri,timeout.Token).ConfigureAwait(false)){
                        int code=(int)response.StatusCode;
                        if(code==301 || code==302 || code==303 || code==307 || code==308){
                            uri=response.Headers.Location;
                            if(!AssetHost(uri))throw new InvalidDataException("Unexpected download site.");
                            continue;
                        }
                        if(code!=200)throw new HttpRequestException("The release file is unavailable.");
                        byte[] data=await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                        using(var input=new MemoryStream(data,false))Verify(input);
                        return data;
                    }
                }
            }
            throw new InvalidDataException("Too many redirects.");
        }
    }
}
