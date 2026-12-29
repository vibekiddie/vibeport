using System;
using System.Linq;
using System.IO;
using System.Text;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Collections.Generic;
using Microsoft.Win32;

namespace Vibeport {
    internal enum Transport { Default, Normal, Ordered, Compatible, Simple, Fake, Fake3, DecoyOnly, Auto, Wrong }
    internal enum CheckPhase { Standard, Alternate, Fallback, Recheck }

    // Only these application health checks are supported. No traffic history.
    internal enum ProbeKind { Json, DesktopTls, Socket }
    internal sealed class ServiceTarget {
        internal readonly string Host,Url,Label,Field;
        internal readonly ProbeKind Kind;
        internal readonly byte[] Query;
        internal ServiceTarget(string label,string host,string path,string field,ProbeKind kind=ProbeKind.Json) {
            Label=label;Field=field;Kind=kind;
            Host=host;
            Url=(kind==ProbeKind.Socket?"wss://":"https://")+host+path;
            Query=Resolver.ProbeQuery(host);
        }
        internal bool Matches(byte[] bytes,int at,int count) {
            if(at<0 || count!=Host.Length || at>bytes.Length-count)return false;
            for(int i=0;i<count;i++){
                int c=bytes[at+i];
                if(c>=65 && c<=90)c+=32;
                if(c!=Host[i])return false;
            }
            return true;
        }
    }
    internal sealed class Routes {
        internal static readonly ServiceTarget[] Targets={
            new ServiceTarget("Sürüm","clientsettingscdn.roblox.com","/v2/client-version/WindowsPlayer","version"),
            new ServiceTarget("Medya","thumbnails.roblox.com","/v1/games/icons?universeIds=994732206&size=150x150&format=Png&isCircular=false","data"),
            new ServiceTarget("API","apis.roblox.com","/universes/v1/places/2753915549/universe","universeId"),
            new ServiceTarget("Katalog","games.roblox.com","/v1/games?universeIds=994732206","data"),
            new ServiceTarget("Başlangıç","www.roblox.com","","",ProbeKind.DesktopTls),
            new ServiceTarget("Ağ geçidi","discord.com","/api/v10/gateway","url"),
            new ServiceTarget("Güncelleme","updates.discord.com","","",ProbeKind.DesktopTls),
            new ServiceTarget("WebSocket","gateway.discord.gg","/?v=10&encoding=json","",ProbeKind.Socket)
        };
        internal const int Client=0,Gateway=5,Updater=6,Socket=7;
        static bool Under(string name,string domain){
            return name.Equals(domain,StringComparison.OrdinalIgnoreCase) ||
                name.EndsWith("."+domain,StringComparison.OrdinalIgnoreCase);
        }
        internal static int Family(string name){
            if(Under(name,"roblox.com") || Under(name,"rbxcdn.com"))return Client;
            if(Under(name,"dl2.discordapp.net") || Under(name,"dl.discordapp.net"))return Updater;
            if(Under(name,"discord.gg"))return Socket;
            if(Under(name,"discord.com") || Under(name,"discordapp.com") || Under(name,"discordapp.net") ||
                Under(name,"discordcdn.com"))return Gateway;
            return -1;
        }
        // An in-progress check only affects its own exact host. Aliases inherit
        // the last verified setting, never a speculative one.
        readonly int[] modes=new int[Targets.Length];
        readonly object gate=new object();
        readonly object[] trials=new object[Targets.Length];
        readonly int[] confirmed=new int[Targets.Length];
        internal static int TargetForDns(byte[] q,int end) {
            if(q==null || end<17 || end>q.Length)return -1;
            for(int i=0;i<Targets.Length;i++){
                var probe=Targets[i].Query;
                if(end!=probe.Length)continue;
                bool match=true;
                for(int j=12;j<end-4;j++){
                    int c=q[j];if(c>=65 && c<=90)c+=32;
                    if(c!=probe[j]){match=false;break;}
                }
                if(match)return i;
            }
            return -1;
        }
        internal static int AliasForDns(byte[] q,int end){
            if(q==null || end<18 || end>q.Length || end>271)return -1;
            int pos=12;
            var name=new StringBuilder();
            while(pos<end-5){
                int len=q[pos++];
                if(len<1 || len>63 || pos+len>end-5)return -1;
                if(name.Length>0)name.Append('.');
                name.Append(Encoding.ASCII.GetString(q,pos,len));
                pos+=len;
            }
            return pos==end-5 && q[pos]==0?Family(name.ToString()):-1;
        }
        internal Transport ForPacket(Packet p) {
            int n;int at=p.NameStart(out n);
            if(at<0)return Transport.Default;
            for(int i=0;i<Targets.Length;i++)if(Targets[i].Matches(p.Data,at,n))return Mode(i);
            var name=Encoding.ASCII.GetString(p.Data,at,n).TrimEnd('.');
            int family=Family(name);
            return family<0?Transport.Default:Verified(family);
        }
        internal Transport Mode(int i){return (Transport)Volatile.Read(ref modes[i]);}
        internal void Import(int i,int mode){Volatile.Write(ref confirmed[i],mode);}
        internal Transport Verified(int i){return (Transport)Volatile.Read(ref confirmed[i]);}
        internal bool Begin(int i,object owner,CancellationToken token){
            lock(gate){
                if(token.IsCancellationRequested)return false;
                trials[i]=owner;
                return true;
            }
        }
        internal bool TryMode(int i,object owner,Transport mode){
            lock(gate){
                if(trials[i]!=owner)return false;
                Volatile.Write(ref modes[i],(int)mode);
                return true;
            }
        }
        internal void Finish(int i,object owner,bool commit){
            lock(gate){
                if(trials[i]!=owner)return;
                if(commit)Volatile.Write(ref confirmed[i],(int)Mode(i));
                else Volatile.Write(ref modes[i],(int)Verified(i));
                trials[i]=null;
            }
        }
        internal void Clear(){
            lock(gate)for(int i=0;i<modes.Length;i++){
                trials[i]=null;
                Volatile.Write(ref confirmed[i],0);
                Volatile.Write(ref modes[i],0);
            }
        }
    }

    internal sealed class ServiceCheck {
        internal Diag Log=new Diag();
        internal readonly string[] Results=Enumerable.Repeat("bekliyor",Routes.Targets.Length).ToArray();
        readonly string[] recent=new string[Routes.Targets.Length];
        internal int Recovering;
        internal bool HasTransientFailure {get{return Results.Any(Transient);}}
        internal int Passed {get{return Results.Count(x=>x=="OK");}}
        internal bool Complete {get{return Passed==Results.Length;}}
        internal volatile bool Extended;
        internal string Summary {get{return Passed+"/"+Results.Length+" hizmet doğrulandı";}}
        internal string FailureSummary {
            get{
                var failed=Enumerable.Range(0,Results.Length).Where(i=>Results[i]!="OK").ToArray();
                var first=failed.Take(2).Select(i=>Routes.Targets[i].Label+" · "+
                    (Results[i]=="WS-bağlantı"?"bağlanamadı":Results[i]=="WS-yanıt"?"geçersiz yanıt":
                    Results[i]=="süre"?"zaman aşımı":Results[i]));
                return Summary+"  ·  "+String.Join(" / ",first)+(failed.Length>2?"  +"+(failed.Length-2):"");
            }
        }
        internal string Progress {
            get {
                int passed=0;
                for(int i=0;i<Results.Length;i++)if(Volatile.Read(ref Results[i])=="OK")passed++;
                string action=Volatile.Read(ref Recovering)>0?"Tekrar sınanıyor":Extended?"Uyumluluk testi":"Sınanıyor";
                return action+"  ·  "+passed+"/"+Results.Length+" hizmet doğrulandı";
            }
        }
        internal ServiceCheck Snapshot(string unfinished){
            var copy=new ServiceCheck{Log=Log,Extended=Extended};
            for(int i=0;i<Results.Length;i++){
                string code=Volatile.Read(ref Results[i]);
                string last=Volatile.Read(ref recent[i]);
                copy.Results[i]=code=="bekliyor" || code=="iptal" ? unfinished+(last==null?"":" ("+last+")") : code;
            }
            return copy;
        }
        internal static string Request(int i,CancellationToken cancel,out int? exit,bool shortAttempt){
            exit=null;
            if(cancel.IsCancellationRequested)return "iptal";
            var target=Routes.Targets[i];
            if(target.Kind!=ProbeKind.Json)return DesktopProbe.Run(target,cancel,shortAttempt);
            var limits=shortAttempt?"--connect-timeout 1.5 --max-time 2":"--connect-timeout 3 --max-time 5";
            var args="-q --silent --show-error --noproxy * --proto =https "+limits+" --max-filesize 98304 "+
                "-w \"\\n%{http_code}|%{time_appconnect}|%{remote_ip}\" \""+target.Url+"\"";
            try{
                using(var proc=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"curl.exe"),args){
                    UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=Environment.SystemDirectory
                }))
                using(cancel.Register(()=>{try{if(!proc.HasExited)proc.Kill();}catch{}})){
                    var body=proc.StandardOutput.ReadToEndAsync();
                    var diagnostic=proc.StandardError.ReadToEndAsync();
                    if(!proc.WaitForExit(6500)){try{proc.Kill();}catch{}return "süre";}
                    if(cancel.IsCancellationRequested)return "iptal";
                    exit=proc.ExitCode;
                    return FromCurl(i,exit.Value,body.GetAwaiter().GetResult(),diagnostic.GetAwaiter().GetResult());
                }
            }catch{return "istemci";}
        }
        // Never store raw curl output, addresses, response data or localized error strings.
        internal static string FromCurl(int i,int code,string data,string diagnostic=""){
            int split=data.LastIndexOf('\n');
            var fields=split<0?new string[0]:data.Substring(split+1).Trim().Split('|');
            string result=Classify(i,code,fields.Length==3?data.Substring(0,split+1)+fields[0]:data);
            if(code!=35 && code!=56)return result;
            double elapsed;
            if(code==56 && fields.Length==3 && Double.TryParse(fields[1],System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,out elapsed) && elapsed>0)result="veri-56";
            IPAddress ip;
            if(fields.Length==3 && IPAddress.TryParse(fields[2],out ip))
                result+=ip.AddressFamily==System.Net.Sockets.AddressFamily.InterNetworkV6?"·v6":"·v4";
            var status=System.Text.RegularExpressions.Regex.Match(diagnostic,@"\b0[xX](8009[0-9a-fA-F]{4})\b");
            if(status.Success)result+="·"+status.Groups[1].Value.ToUpperInvariant();
            else if(diagnostic.IndexOf("connection reset",StringComparison.OrdinalIgnoreCase)>=0)result+="·RST";
            return result;
        }
        internal static string Classify(int i,int code,string data){
            if(code!=0){
                switch(code){
                    case 6:return "DNS";
                    case 7:return "TCP";
                    case 28:return "süre";
                    case 35:return "TLS-35";
                    case 56:return "alım-56";
                    case 60:case 77:return "sertifika";
                    default:return "istek-"+code;
                }
            }
            int split=data.LastIndexOf('\n'),status;
            if(split<0 || !int.TryParse(data.Substring(split+1),out status))return "yanıt";
            if(status!=200)return "HTTP-"+status;
            var json=data.Substring(0,split).Trim();
            if(!json.StartsWith("{") || !json.EndsWith("}"))return "içerik";
            return DesktopProbe.ValidBody(Routes.Targets[i],json)?"OK":"içerik";
        }
        internal static bool CanRetry(string code){
            return code=="TLS" || code=="WS-bağlantı" || code=="TCP" || code=="süre" || code=="DNS" || code=="sertifika" ||
                code.StartsWith("TLS-35",StringComparison.Ordinal) || code.StartsWith("alım-56",StringComparison.Ordinal) ||
                code.StartsWith("veri-56",StringComparison.Ordinal);
        }
        internal static bool NeedsFallback(string code){
            return CanRetry(code) && code!="DNS" && code!="sertifika" && code!="TCP";
        }
        internal static bool Transient(string code){
            return code!=null && ((CanRetry(code) && code!="sertifika") || code.StartsWith("süre (",StringComparison.Ordinal));
        }
        // A transient failure breaks the success streak. Never count a previous
        // check as a new success, even if its connection setting is still valid.
        internal static string Confirm(Func<string> check,bool twice,bool allowRetry,CancellationToken token,Action<int> wait){
            int streak=0,failures=0;
            while(!token.IsCancellationRequested){
                string result=check();
                if(token.IsCancellationRequested)return "iptal";
                if(result=="OK"){
                    if(!twice || ++streak==2)return "OK";
                    continue;
                }
                if(!allowRetry || !NeedsFallback(result) || ++failures>1)return result;
                streak=0;
                wait(300);
            }
            return "iptal";
        }
        internal static string Select(Routes routes,int i,Transport standard,Func<string> check,CancellationToken token,bool adapt,
            Action prepare=null,CheckPhase phase=CheckPhase.Standard,Action<int> wait=null,Transport candidate=Transport.Default){
            if(!adapt && phase!=CheckPhase.Standard)return "iptal";
            object owner=new object();
            if(!routes.Begin(i,owner,token))return "iptal";
            Transport before=routes.Verified(i);
            var selected=before==Transport.Default?standard:before;
            bool socket=i==Routes.Socket;
            var options=phase!=CheckPhase.Fallback?
                (socket || phase==CheckPhase.Alternate?new[]{selected}:new[]{selected,standard,Transport.Ordered,Transport.Normal,Transport.Compatible,Transport.Simple,Transport.Fake}.Distinct().ToArray()):
                new[]{Transport.Auto,Transport.Fake3,Transport.DecoyOnly,Transport.Wrong}.Where(m=>m!=selected).ToArray();
            if(socket && phase==CheckPhase.Fallback){
                var gateway=routes.Verified(Routes.Gateway);
                options=new[]{gateway,Transport.Auto,standard}.Where(m=>m!=Transport.Default && m!=selected).Distinct().Take(2).ToArray();
            }
            if(phase==CheckPhase.Recheck)options=new[]{candidate==Transport.Default?selected:candidate};
            string error="iptal"; bool won=false;
            try{
                foreach(var option in options){
                    if(token.IsCancellationRequested)return "iptal";
                    if(option==Transport.Auto && prepare!=null){
                        prepare();
                        prepare=null;
                        if(token.IsCancellationRequested)return "iptal";
                    }
                    if(!routes.TryMode(i,owner,option))return "iptal";
                    bool twice=i==0 || option!=selected || phase==CheckPhase.Fallback || phase==CheckPhase.Recheck;
                    bool stable=before!=Transport.Default && option==before;
                    bool retryHere=phase==CheckPhase.Recheck || (stable && phase==CheckPhase.Standard) ||
                        (phase==CheckPhase.Fallback && option==options[0]);
                    error=Confirm(check,twice,adapt && wait!=null && retryHere,token,wait);
                    if(token.IsCancellationRequested)return "iptal";
                    if(error=="OK"){won=true;return "OK";}
                    if(!adapt || !CanRetry(error) || error=="sertifika" || error=="DNS")break;
                }
                return error;
            }finally{
                routes.Finish(i,owner,won && !token.IsCancellationRequested);
            }
        }
        internal async Task RetryPending(Func<int,Task> probe,Func<int,CancellationToken,Task> pause,CancellationToken token){
            foreach(int backoff in new[]{600,1500}){
                token.ThrowIfCancellationRequested();
                var pending=Enumerable.Range(0,Results.Length).Where(i=>Transient(Results[i])).ToArray();
                if(pending.Length==0)return;
                Interlocked.Increment(ref Recovering);
                try{
                    await pause(backoff,token).ConfigureAwait(false);
                    token.ThrowIfCancellationRequested();
                    foreach(int i in pending){
                        Volatile.Write(ref recent[i],Results[i]);
                        Volatile.Write(ref Results[i],"bekliyor");
                    }
                    await Task.WhenAll(pending.Select(probe)).ConfigureAwait(false);
                }finally{Interlocked.Decrement(ref Recovering);}
            }
        }
        // Synchronous process and socket waits must not occupy the pool needed by DNS and TLS continuations.
        internal static Task ProbeWorker(Action work,CancellationToken token){
            return Task.Factory.StartNew(work,token,TaskCreationOptions.LongRunning,TaskScheduler.Default);
        }
        internal async Task Run(Engine e,bool dns,bool adapt,CancellationToken token) {
            if(e.Link!=null){await e.Link.Check(this,token).ConfigureAwait(false);return;}
            Log.Context(e.TcpPreference,Interlocked.Increment(ref e.CheckNumber));
            Transport standard=e.Extra?(e.Compatibility?Transport.Compatible:Transport.Ordered):Transport.Default;
            var candidates=new Transport[Results.Length];
            Func<int,CheckPhase,Task> test=(i,phase)=>ProbeWorker(()=>{
                bool confirming=false,retrying=false;
                var code=Select(e.Routes,i,standard,()=>{
                    int? exit;var mode=e.Routes.Mode(i);
                    bool shortAttempt=!confirming && !retrying && phase!=CheckPhase.Recheck &&
                        Volatile.Read(ref recent[i])!=null && mode!=e.Routes.Verified(i);
                    string attempt=Request(i,token,out exit,shortAttempt);
                    confirming=attempt=="OK";
                    if(confirming)candidates[i]=mode;
                    else if(phase==CheckPhase.Fallback && candidates[i]==Transport.Default && e.Routes.Verified(i)==Transport.Default)
                        candidates[i]=mode;
                    retrying=false;
                    Log.Record(i,mode,exit,attempt,phase);
                    if(attempt!="OK" && attempt!="iptal")Volatile.Write(ref recent[i],attempt);
                    return attempt;
                },token,adapt,()=>e.PrepareTarget(i,token),phase,ms=>{
                    retrying=true;
                    Interlocked.Increment(ref Recovering);
                    try{Task.Delay(ms,token).GetAwaiter().GetResult();}finally{Interlocked.Decrement(ref Recovering);}
                },candidates[i]);
                Volatile.Write(ref Results[i],code);
            },token);
            var indices=Enumerable.Range(0,Results.Length).ToArray();
            await Task.WhenAll(indices.Select(async i=>{
                if(i>0)await Task.Delay(i*60,token).ConfigureAwait(false);
                await test(i,CheckPhase.Standard).ConfigureAwait(false);
            }));
            token.ThrowIfCancellationRequested();
            if(adapt && dns){
                var failed=indices.Where(i=>CanRetry(Results[i]) && Results[i]!="sertifika").ToArray();
                if(failed.Length!=0){
                    foreach(int i in failed)Volatile.Write(ref Results[i],"bekliyor");
                    foreach(int i in failed)e.Resolver.TryAlternate(i);
                    Native.DnsFlushResolverCache();
                    await Task.Delay(350,token);
                    await Task.WhenAll(failed.Select(i=>test(i,CheckPhase.Alternate)));
                }
            }
            token.ThrowIfCancellationRequested();
            if(adapt){
                var failed=Enumerable.Range(0,Results.Length).Where(i=>NeedsFallback(Results[i])).ToArray();
                if(failed.Length>0){
                    Extended=true;
                    foreach(int i in failed)Volatile.Write(ref Results[i],"bekliyor");
                    await Task.WhenAll(failed.Select(i=>test(i,CheckPhase.Fallback)));
                }
                await RetryPending(i=>test(i,CheckPhase.Recheck),Task.Delay,token);
            }
            token.ThrowIfCancellationRequested();
            if(adapt)e.PrepareDesktop(token);
        }
        internal void Save(Engine e){
            if(!Log.Enabled)return;
            Log.Save(e,Passed);
            // No packet data, requested URLs, IPs, cookies or response bodies are saved.
            try {
                using(var k=Registry.CurrentUser.CreateSubKey(@"Software\vibeport")){
                    string[] events=Enumerable.Range(0,Results.Length).Select(i=>Results[i]+"/"+e.Routes.Verified(i)+"/"+e.Resolver.ForTarget(i)).ToArray();
                    k.SetValue("LastCheck",DateTime.UtcNow.ToString("s")+"Z "+String.Join(" ",events)+" send="+e.SendFailures+" fallback="+e.Resolver.Fallback+" error="+e.Errors+"/"+(e.LastError??"-"));
                }
            }catch{}
        }
    }
}
