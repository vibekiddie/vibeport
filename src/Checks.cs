using System;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.IO;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Threading;
using Microsoft.Win32;

namespace Vibeport {
    // A DNS lookup and a verified TLS handshake exercise the same sockets as desktop apps.
    internal sealed class Health {
        internal const string DefaultHost="www.microsoft.com";
        internal bool Dns,Secure;
        internal string Via="Windows", Issue="";
        internal long Millis;
        internal bool ServicesOk=true;
        internal bool All {get{return Dns && Secure && ServicesOk;}}
        internal void Include(ServiceCheck services){
            ServicesOk=services.Complete;
            if(ServicesOk)return;
            string general=Dns && Secure?"Genel DNS/TLS başarılı":"Genel test · "+Issue;
            Issue=services.FailureSummary+"\n"+general;
        }
        internal static string Normalize(string text){
            text=(text??"").Trim();
            if(text.Length==0)return DefaultHost;
            if(text.EndsWith(".",StringComparison.Ordinal))text=text.Substring(0,text.Length-1);
            if(text.Length==0 || text.EndsWith(".",StringComparison.Ordinal))return null;
            try{text=new IdnMapping().GetAscii(text).ToLowerInvariant();}catch{return null;}
            if(text.Length>253 || !text.Contains(".") || Uri.CheckHostName(text)!=UriHostNameType.Dns ||
                text.Split('.').Any(x=>!Regex.IsMatch(x,@"^[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?$")))return null;
            return text;
        }
        internal static Task Handshake(SslStream ssl,string host){
            return ssl.AuthenticateAsClientAsync(host,null,System.Security.Authentication.SslProtocols.None,false);
        }
        static string Connect(string host,IPAddress ip,CancellationToken token){
            bool tcp=false,certificateRejected=false;
            try{
                using(var c=new TcpClient(ip.AddressFamily))
                using(token.Register(()=>c.Close())){
                    if(!c.ConnectAsync(ip,443).Wait(3700))return "TCP zaman aşımı";
                    tcp=true;
                    using(var ssl=new SslStream(c.GetStream(),false,(sender,cert,chain,errors)=>{
                        certificateRejected=cert==null || errors!=SslPolicyErrors.None;
                        return !certificateRejected;
                    })){
                        if(!Handshake(ssl,host).Wait(4700))return "TLS zaman aşımı";
                        return ssl.IsAuthenticated && ssl.IsEncrypted?null:"TLS doğrulanamadı";
                    }
                }
            }catch(Exception ex){
                if(certificateRejected)return "TLS sertifika doğrulaması başarısız";
                var root=ex.GetBaseException();
                var socket=root as SocketException;
                if(socket!=null)return (tcp?"TLS":"TCP")+" bağlantı hatası ("+socket.ErrorCode+")";
                if(root is System.Security.Authentication.AuthenticationException)return "TLS el sıkışması başarısız";
                if(root is ArgumentException)return "TLS sürüm ayarı desteklenmiyor";
                return (tcp?"TLS":"TCP")+" hatası ("+root.HResult.ToString("X8")+")";
            }
        }
        internal static async Task<Health> Test(Resolver resolver,bool encrypted,string host,CancellationToken cancel){
            var result=new Health();
            try{
                // Private suffixes must stay on the local resolver even for manual health checks.
                encrypted=encrypted && Resolver.CanProbe(host);
                Task<bool> probe=encrypted?Task.Run(()=>resolver.Probe(host)):Task.FromResult(true);
                var lookup=DnsLookup(host);
                if(await Task.WhenAny(lookup,Task.Delay(6000,cancel))!=lookup) {result.Issue="DNS zaman aşımı";return result;}
                var ips=(await lookup).Where(x=>!IPAddress.IsLoopback(x)).ToList();
                if(ips.Count==0){result.Issue="Adres bulunamadı";return result;}
                result.Dns=true;
                var first=ips[0];
                var alternate=ips.FirstOrDefault(a=>a.AddressFamily!=first.AddressFamily)??ips.Skip(1).FirstOrDefault();
                using(var stop=CancellationTokenSource.CreateLinkedTokenSource(cancel)){
                    var sw=Stopwatch.StartNew();
                    var connectToken=stop.Token;
                    var all=new[]{first,alternate}.Where(a=>a!=null).Select(a=>Task.Run(()=>Connect(host,a,connectToken),connectToken)).ToList();
                    while(all.Count>0 && !cancel.IsCancellationRequested){
                        var done=await Task.WhenAny(all);
                        string reason=await done;
                        if(reason==null){result.Secure=true;result.Issue="";result.Millis=sw.ElapsedMilliseconds;break;}
                        if(result.Issue.Length==0 || reason.StartsWith("TLS"))result.Issue=reason;
                        all.Remove(done);
                    }
                    stop.Cancel();
                }
                if(encrypted){
                    bool good=await probe;
                    result.Via=good?(resolver.Primary==0?"Cloudflare":"Google"):"Sistem yedeği";
                    if(!good)result.Dns=false;
                }
                if(!result.Secure && result.Issue=="")result.Issue="TLS bağlantısı kurulamadı";
                else if(!result.Dns && result.Secure)result.Issue="Şifreli DNS yanıt vermedi";
            }catch(OperationCanceledException){result.Secure=false;result.Issue="Test süresi doldu";}
            catch{result.Secure=false;result.Issue=result.Dns?"Bağlantı testi tamamlanamadı":"Alan adı çözülemedi";}
            return result;
        }
        static Task<IPAddress[]> DnsLookup(string h){return System.Net.Dns.GetHostAddressesAsync(h);}
    }
    // A single wall-clock budget covers both parallel checks and all retries.
    internal sealed class CheckSession {
        internal const int LimitSeconds=30;
        int displayLimit=LimitSeconds;
        readonly Stopwatch clock=Stopwatch.StartNew();
        internal Health General;
        internal ServiceCheck Services;
        internal CheckSession(bool services){if(services)Services=new ServiceCheck();}
        internal string Progress {
            get {
                string phase=Services==null?"DNS ve TLS kontrol ediliyor":Services.Progress;
                return phase+"  ·  "+Math.Min(displayLimit,(int)clock.Elapsed.TotalSeconds)+" / "+displayLimit+" sn";
            }
        }
        internal async Task Run(Func<CancellationToken,Task<Health>> general,
            Func<ServiceCheck,CancellationToken,Task> check,CancellationToken cancel,int limitMs=LimitSeconds*1000,int graceMs=6000){
            using(var stop=CancellationTokenSource.CreateLinkedTokenSource(cancel)){
                var token=stop.Token;
                var active=Services;
                var basic=Task.Run(()=>general(token),token);
                var targets=active==null?Task.FromResult(true):Task.Run(()=>check(active,token),token);
                var work=WaitForBoth(basic,targets);
                var timer=Task.Delay(limitMs,token);
                var finished=await Task.WhenAny(work,timer);
                // Allow one in-flight final check to finish. Never reuse a prior success.
                if(finished==timer && !cancel.IsCancellationRequested && active!=null && !targets.IsCompleted &&
                    basic.Status==TaskStatus.RanToCompletion && basic.Result.All && graceMs>0 &&
                    active.Passed==active.Results.Length-1 && active.Results.Any(r=>r=="bekliyor" || ServiceCheck.Transient(r))){
                    displayLimit=(limitMs+graceMs+999)/1000;
                    timer=Task.Delay(graceMs,token);
                    finished=await Task.WhenAny(work,timer);
                }
                bool expired=finished==timer;
                stop.Cancel();
                cancel.ThrowIfCancellationRequested();
                General=basic.Status==TaskStatus.RanToCompletion?basic.Result:
                    new Health{Via="—",Issue=expired?"Test süresi doldu":"Test tamamlanamadı"};
                if(active!=null){
                    Services=active.Snapshot(expired?"süre":"istemci");
                    General.Include(Services);
                    if(Services.Complete && targets.IsFaulted){
                        General.ServicesOk=false;
                        General.Issue="Bağlantı testi tamamlanamadı";
                    }
                }
            }
        }
        static async Task WaitForBoth(Task basic,Task targets){
            // Observe late failures even after a timeout. Run reports each incomplete check separately.
            try{await Task.WhenAll(basic,targets).ConfigureAwait(false);}catch{}
        }
    }
    internal static class Preferences {
        const string Key=@"Software\vibeport";
        internal static string Command(string path){return "\""+path+"\" --login";}
        internal static string Exe {get{return System.Windows.Forms.Application.ExecutablePath;}}
        internal static bool LoadOptions(string[] names,bool[] values){
            try{using(var key=Registry.CurrentUser.OpenSubKey(Key)){
                if(key==null)return false;
                for(int i=0;i<names.Length;i++){
                    if(names[i]=="Startup")continue;
                    try{values[i]=Flag(key.GetValue(names[i]),values[i]);}
                    catch(IOException){}catch(UnauthorizedAccessException){}catch(System.Security.SecurityException){}
                }
                return Flag(key.GetValue("Welcomed"),false);
            }}catch(IOException){}catch(UnauthorizedAccessException){}catch(System.Security.SecurityException){}
            return false;
        }
        internal static bool Read(string name,bool fallback) {
            try {using(var k=Registry.CurrentUser.OpenSubKey(Key))return k==null?fallback:Flag(k.GetValue(name),fallback);}
            catch{return fallback;}
        }
        internal static bool Flag(object value,bool fallback){
            if(value is int && ((int)value==0 || (int)value==1))return (int)value==1;
            if(value is string && ((string)value=="0" || (string)value=="1"))return (string)value=="1";
            return fallback;
        }
        internal static void Save(string name,bool on) {
            using(var key=Registry.CurrentUser.CreateSubKey(Key))key.SetValue(name,on?1:0,RegistryValueKind.DWord);
        }
        // A highest-privilege logon task starts without a UAC prompt. The program is copied
        // under Program Files first, so that only an administrator can replace what it runs.
        static string Home {get{return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"vibeport");}}
        static int Tasks(string args,out string output) {
            var info=new System.Diagnostics.ProcessStartInfo(System.IO.Path.Combine(Environment.SystemDirectory,"schtasks.exe"),args){
                UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,RedirectStandardOutput=true};
            using(var p=System.Diagnostics.Process.Start(info)){
                p.StandardInput.Close();
                var text=p.StandardOutput.ReadToEndAsync();
                if(!p.WaitForExit(5000)){
                    try{p.Kill();}catch(InvalidOperationException){}
                    throw new IOException("Görev Zamanlayıcı yanıt vermedi.");
                }
                output=text.GetAwaiter().GetResult();
                return p.ExitCode;
            }
        }
        internal static string TaskXml(string exe,string user) {
            Func<string,string> x=System.Security.SecurityElement.Escape;
            return "<?xml version=\"1.0\" encoding=\"UTF-16\"?>"+
                "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">"+
                "<Triggers><LogonTrigger><UserId>"+x(user)+"</UserId></LogonTrigger></Triggers>"+
                "<Principals><Principal id=\"a\"><UserId>"+x(user)+"</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>"+
                "<Settings><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><ExecutionTimeLimit>PT0S</ExecutionTimeLimit></Settings>"+
                "<Actions Context=\"a\"><Exec><Command>"+x(exe)+"</Command><Arguments>--login</Arguments></Exec></Actions></Task>";
        }
        internal static bool OwnTask(string xml,string path){
            if(String.IsNullOrEmpty(xml)||String.IsNullOrEmpty(path))return false;
            try{
                var doc=new System.Xml.XmlDocument{XmlResolver=null};
                using(var reader=System.Xml.XmlReader.Create(new StringReader(xml),new System.Xml.XmlReaderSettings{
                    DtdProcessing=System.Xml.DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=262144})){
                    doc.Load(reader);
                }
                var ns=new System.Xml.XmlNamespaceManager(doc.NameTable);
                ns.AddNamespace("t","http://schemas.microsoft.com/windows/2004/02/mit/task");
                var actions=doc.SelectNodes("/t:Task/t:Actions/*",ns);
                if(actions.Count!=1 || actions[0].LocalName!="Exec" || actions[0].NamespaceURI!=ns.LookupNamespace("t")
                    || actions[0].SelectNodes("*",ns).Count!=2)return false;
                var triggers=doc.SelectNodes("/t:Task/t:Triggers/*",ns);
                var owners=doc.SelectNodes("/t:Task/t:Principals/t:Principal/t:UserId",ns);
                var logons=doc.SelectNodes("/t:Task/t:Triggers/t:LogonTrigger/t:UserId",ns);
                if(triggers.Count!=1 || owners.Count!=1 || logons.Count!=1)return false;
                using(var user=System.Security.Principal.WindowsIdentity.GetCurrent()){
                    foreach(string value in new[]{owners[0].InnerText,logons[0].InnerText})
                        if(!String.Equals(value,user.Name,StringComparison.OrdinalIgnoreCase)
                           && !String.Equals(value,user.User.Value,StringComparison.OrdinalIgnoreCase))return false;
                }
                var cmd=actions[0].SelectSingleNode("t:Command",ns);
                var args=actions[0].SelectSingleNode("t:Arguments",ns);
                return cmd!=null && args!=null && args.InnerText=="--login" &&
                    String.Equals(cmd.InnerText,path,StringComparison.OrdinalIgnoreCase);
            }catch(System.Xml.XmlException){return false;}
        }
        static void NoLink(string path){
            if((File.Exists(path) || Directory.Exists(path)) && (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
                throw new IOException("Başlangıç dizininde bağlantı bulundu.");
        }
        internal static bool RunningAny(params string[] names){
            var processes=Process.GetProcesses();
            try{
                foreach(var process in processes){
                    string name;
                    try{name=process.ProcessName;}catch(InvalidOperationException){continue;}
                    foreach(var wanted in names)
                        if(String.Equals(name,wanted,StringComparison.OrdinalIgnoreCase))return true;
                }
                return false;
            }finally{foreach(var process in processes)process.Dispose();}
        }
        internal static bool Running(string name){
            var processes=Process.GetProcessesByName(name);
            foreach(var p in processes)p.Dispose();
            return processes.Length!=0;
        }
        internal static bool SameFile(string left,string right){
            using(var sha=System.Security.Cryptography.SHA256.Create())
            using(var a=File.OpenRead(left))
            using(var b=File.OpenRead(right))return sha.ComputeHash(a).SequenceEqual(sha.ComputeHash(b));
        }
        const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
        internal static bool PortableStartup(){
            string xml;
            try{return Tasks("/query /tn vibeport /xml",out xml)==0 && OwnTask(xml,Path.Combine(Home,"vibeport.exe"));}
            catch(System.ComponentModel.Win32Exception){return false;}
            catch(IOException){return false;}
        }
        internal static bool Startup {
            get{
                if(ServiceHost.ClientMode)
                    using(var k=Registry.CurrentUser.OpenSubKey(RunKey))
                        return k!=null && String.Equals(k.GetValue("vibeport") as string,Command(Exe),StringComparison.OrdinalIgnoreCase);
                return PortableStartup();
            }
            set{
                if(ServiceHost.ClientMode){
                    using(var k=Registry.CurrentUser.CreateSubKey(RunKey)){
                        object saved=k.GetValue("vibeport");
                        if(saved!=null&&!String.Equals(saved as string,Command(Exe),StringComparison.OrdinalIgnoreCase))
                            throw new IOException("Başka bir başlangıç kaydı var.");
                        if(value)k.SetValue("vibeport",Command(Exe));else k.DeleteValue("vibeport",false);
                    }
                    return;
                }
                string output;
                string target=Path.Combine(Home,"vibeport.exe");
                bool exists=Tasks("/query /tn vibeport /xml",out output)==0;
                if(exists && !OwnTask(output,target))throw new IOException("Aynı adla başka bir başlangıç görevi var.");
                if(!value){
                    if(exists && Tasks("/delete /tn vibeport /f",out output)!=0)throw new IOException("Başlangıç görevi silinemedi.");
                    return;
                }
                if(File.Exists(Path.Combine(Home,"VibeportService.exe"))||File.Exists(Path.Combine(Home,"Remove.exe")))
                    throw new IOException("Önce Program Files içindeki farklı sürümü kaldır.");
                NoLink(Home);Directory.CreateDirectory(Home);
                NoLink(target);NoLink(Path.Combine(Home,"WinDivert.dll"));NoLink(Path.Combine(Home,"WinDivert64.sys"));
                if(!String.Equals(Exe,target,StringComparison.OrdinalIgnoreCase)){
                    string source=Path.GetDirectoryName(Exe);
                    string[] files={"WinDivert.dll","WinDivert64.sys","LICENSE-windivert.txt","vibeport.exe"};
                    foreach(string name in files){
                        string from=Path.Combine(source,name),to=Path.Combine(Home,name);
                        NoLink(from);NoLink(to);
                        if(!File.Exists(from))throw new IOException(name+" bulunamadı. Klasörü birlikte taşı.");
                        if(File.Exists(to) && !SameFile(from,to))
                            throw new IOException("Önce Program Files içindeki farklı sürümü kaldır.");
                    }
                    foreach(string name in files){
                        string to=Path.Combine(Home,name);
                        if(!File.Exists(to))File.Copy(Path.Combine(source,name),to,false);
                    }
                }
                Native.Validate(Home);
                if(exists)return;
                string file=Path.Combine(Home,Guid.NewGuid().ToString("N")+".xml");
                try{
                    using(var user=System.Security.Principal.WindowsIdentity.GetCurrent())
                    using(var outputFile=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    using(var writer=new StreamWriter(outputFile,System.Text.Encoding.Unicode))writer.Write(TaskXml(target,user.User.Value));
                    if(Tasks("/create /tn vibeport /xml \""+file+"\"",out output)!=0)throw new IOException("Başlangıç görevi oluşturulamadı.");
                } finally {System.IO.File.Delete(file);}
            }
        }
    }
}
