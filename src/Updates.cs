using System;
using System.Net;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
namespace Vibeport {
    internal static partial class Updates {
        internal static readonly string Repository="vibekiddie/vibeport";
        internal static bool ValidRepo(string s){
            return !String.IsNullOrEmpty(s) && Regex.IsMatch(s,@"\A[A-Za-z0-9][A-Za-z0-9-]{0,38}/[A-Za-z0-9_][A-Za-z0-9._-]{0,99}\z");
        }
        internal static bool Configured {get{return ValidRepo(Repository);}}
        internal static readonly Version Current=InstalledVersion();
        static Version InstalledVersion(){
            var v=typeof(Updates).Assembly.GetName().Version;
            return v;
        }
        [DataContract] internal sealed class Release{
            [DataMember] public string body {get;set;}
            [DataMember] public Asset[] assets {get;set;}
            [DataMember(IsRequired=true)] public string tag_name {get;set;}
            [DataMember(IsRequired=true)] public bool draft {get;set;}
            [DataMember(IsRequired=true)] public bool prerelease {get;set;}
        }
        internal static Version Parse(Stream stream){return VersionOf(ReadRelease(stream));}
        internal static Release ReadRelease(Stream stream){
            var r=(Release)new DataContractJsonSerializer(typeof(Release)).ReadObject(stream);
            VersionOf(r);
            return r;
        }
        internal static Version VersionOf(Release r){
            if(r==null || r.draft || r.prerelease || r.tag_name==null ||
                !Regex.IsMatch(r.tag_name,@"\A[vV]?[0-9]{1,5}(?:\.[0-9]{1,5}){2,3}\z"))throw new InvalidDataException();
            var v=new Version(r.tag_name.TrimStart('v','V'));
            if(v.Major>65534||v.Minor>65534||v.Build>65534||v.Revision>65534)throw new InvalidDataException();
            return v.Revision<0?new Version(v.Major,v.Minor,v.Build,0):v;
        }
        internal static async Task<Release> Latest(CancellationToken token){
            if(!Configured)throw new InvalidOperationException();
            var req=(HttpWebRequest)WebRequest.Create("https://api.github.com/repos/"+Repository+"/releases/latest");
            req.AllowAutoRedirect=false;req.UseDefaultCredentials=false;req.CookieContainer=null;req.UserAgent="Vibeport/"+Current;req.Accept="application/vnd.github+json";
            using(var limit=CancellationTokenSource.CreateLinkedTokenSource(token)){
                limit.CancelAfter(8500);
                using(limit.Token.Register(req.Abort))
                using(var response=(HttpWebResponse)await req.GetResponseAsync().ConfigureAwait(false)){
                    if(response.StatusCode!=HttpStatusCode.OK)throw new InvalidDataException();
                    using(var data=new MemoryStream())
                    using(var input=response.GetResponseStream()){
                        var buffer=new byte[8192];int n;
                        while((n=await input.ReadAsync(buffer,0,buffer.Length,limit.Token).ConfigureAwait(false))!=0){
                            if(data.Length+n>524288)throw new InvalidDataException();
                            data.Write(buffer,0,n);
                        }
                        data.Position=0;return ReadRelease(data);
                    }
                }
            }
        }
    }
}
