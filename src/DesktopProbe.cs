using System;
using System.IO;
using System.Net.WebSockets;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Vibeport {
    internal static class DesktopProbe {
        [DataContract] sealed class Reply {
            [DataMember] public string version {get;set;}
            [DataMember] public long? universeId {get;set;}
            [DataMember] public Item[] data {get;set;}
            [DataMember] public string url {get;set;}
            [DataMember] public int? op {get;set;}
            [DataMember] public Hello d {get;set;}
        }
        [DataContract] sealed class Item {
            [DataMember] public long? id {get;set;}
            [DataMember] public long? targetId {get;set;}
            [DataMember] public string imageUrl {get;set;}
        }
        [DataContract] sealed class Hello {
            [DataMember] public int heartbeat_interval {get;set;}
        }
        internal static bool ValidBody(ServiceTarget target,string json){
            if(String.IsNullOrEmpty(json) || json.Length>98304)return false;
            try{
                using(var input=new MemoryStream(Encoding.UTF8.GetBytes(json))){
                    var result=(Reply)new DataContractJsonSerializer(typeof(Reply)).ReadObject(input);
                    if(result==null)return false;
                    if(target.Kind==ProbeKind.Socket)
                        return result.op==10 && result.d!=null && result.d.heartbeat_interval>0;
                    switch(target.Field){
                        case "version":return !String.IsNullOrWhiteSpace(result.version);
                        case "universeId":return result.universeId>0;
                        case "data":
                            if(result.data==null || result.data.Length==0 || result.data[0]==null)return false;
                            var item=result.data[0];
                            if(target.Host=="games.roblox.com")return item.id==994732206;
                            Uri image;
                            return item.targetId==994732206 && Uri.TryCreate(item.imageUrl,UriKind.Absolute,out image)
                                && image.Scheme==Uri.UriSchemeHttps && image.UserInfo.Length==0;
                        case "url":
                            Uri u;
                            return Uri.TryCreate(result.url,UriKind.Absolute,out u) && u.Scheme=="wss" &&
                                u.Host=="gateway.discord.gg" && u.UserInfo.Length==0 && u.IsDefaultPort;
                        default:return false;
                    }
                }
            }catch{return false;}
        }
        // No account, cookie, Identify or heartbeat is sent. Only read the public Hello.
        static async Task<string> SocketHello(ServiceTarget target,CancellationToken token){
            using(var socket=new ClientWebSocket()){
                socket.Options.Proxy=null;
                using(token.Register(()=>socket.Abort())){
                    await socket.ConnectAsync(new Uri(target.Url),token).ConfigureAwait(false);
                    var data=new byte[8192];int used=0;
                    while(used<data.Length){
                        var part=await socket.ReceiveAsync(new ArraySegment<byte>(data,used,data.Length-used),token).ConfigureAwait(false);
                        if(part.MessageType!=WebSocketMessageType.Text)return "WS-yanıt";
                        used+=part.Count;
                        if(part.EndOfMessage){
                            bool hello=ValidBody(target,Encoding.UTF8.GetString(data,0,used));
                            try{await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure,"",token).ConfigureAwait(false);}catch{}
                            return hello?"OK":"WS-yanıt";
                        }
                    }
                    return "WS-yanıt";
                }
            }
        }
        internal static string Run(ServiceTarget target,CancellationToken cancel,bool retry){
            using(var stop=CancellationTokenSource.CreateLinkedTokenSource(cancel)){
                stop.CancelAfter(retry?2100:4500);
                try{
                    if(target.Kind==ProbeKind.Socket)return SocketHello(target,stop.Token).GetAwaiter().GetResult();
                    var test=Health.Test(null,false,target.Host,stop.Token).GetAwaiter().GetResult();
                    if(stop.IsCancellationRequested)return cancel.IsCancellationRequested?"iptal":"süre";
                    if(test.All)return "OK";
                    if(!test.Dns)return "DNS";
                    if(test.Issue.Contains("sertifika"))return "sertifika";
                    if(test.Issue.Contains("zaman aşımı"))return "süre";
                    return test.Issue.StartsWith("TCP",StringComparison.Ordinal)?"TCP":"TLS";
                }catch(Exception ex){
                    if(cancel.IsCancellationRequested)return "iptal";
                    if(stop.IsCancellationRequested)return "süre";
                    if(ex.GetBaseException() is System.Security.Authentication.AuthenticationException)return "sertifika";
                    return target.Kind==ProbeKind.Socket?"WS-bağlantı":"istemci";
                }
            }
        }
    }
}
