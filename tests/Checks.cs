using System;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Vibeport {
    internal static class Checks {
        static int count;
        static void Assert(bool success,string title) {
            if(!success) throw new Exception("FAIL "+title);
            Console.WriteLine((++count)+" PASS "+title);
        }
        static byte[] Frame(bool six,int port,byte[] bytes) {
            int t=six?40:20,h=port==53?8:20;
            var b=new byte[t+h+bytes.Length];
            b[0]=(byte)(six?0x60:0x45);
            b[six?7:8]=64;
            Packet.Word(b,six?4:2,six?b.Length-40:b.Length);
            b[six?6:9]=(byte)(port==53?17:6);
            b[six?8:12]=32;
            b[six?24:16]=33;
            Packet.Word(b,t,55000);Packet.Word(b,t+2,port);
            if(port==53) Packet.Word(b,t+4,bytes.Length+8);
            else { b[t+12]=80;b[t+13]=24;Packet.Word(b,t+4,65535);Packet.Word(b,t+6,65535); }
            Buffer.BlockCopy(bytes,0,b,t+h,bytes.Length);
            return b;
        }
        static byte[] Hello() {
            byte[] b=new byte[72];
            b[0]=22;b[1]=3;b[2]=1;b[4]=67;b[5]=1;b[8]=63;
            b[45]=2;b[48]=1;b[51]=20;b[55]=16;b[57]=14;b[60]=11;
            Buffer.BlockCopy(Encoding.ASCII.GetBytes("example.net"),0,b,61,11);
            return b;
        }
        static byte[] Positive(byte[] q) {
            byte[] r=q.Concat(new byte[]{192,12,0,1,0,1,0,0,0,35,0,4,192,0,2,10}).ToArray();
            r[2]=129; r[3]=128; r[7]=1;return r;
        }
        class Fake : Resolver {
            public int Available=1;
            public int DelayMs=0;
            internal override byte[] Fetch(int server,byte[] q) {
                if(server==0 && DelayMs>0)System.Threading.Thread.Sleep(DelayMs);
                if(Available<0) return null;
                if(Available==server) return Positive(q);
                var r=(byte[])q.Clone();
                r[2]=129;r[3]=128;
                return r;
            }
        }
        static byte[] Query(string name) {
            var b=Resolver.ProbeQuery().Take(12).ToList();
            foreach(string label in name.Split('.')) { b.Add((byte)label.Length); b.AddRange(Encoding.ASCII.GetBytes(label)); }
            b.AddRange(new byte[]{0,0,1,0,1});return b.ToArray();
        }
        static byte[] NamedHello(string name){
            var label=Encoding.ASCII.GetBytes(name);
            var b=Hello().Take(61).Concat(label).ToArray();
            Packet.Word(b,3,b.Length-5);Packet.Word(b,7,b.Length-9);
            Packet.Word(b,50,label.Length+9);Packet.Word(b,54,label.Length+5);
            Packet.Word(b,56,label.Length+3);Packet.Word(b,59,label.Length);
            return b;
        }
        static void CompatibilityChecks(){
            var addresses=new[]{System.Net.IPAddress.Parse("33.0.0.0"),System.Net.IPAddress.Parse("2100::")};
            foreach(bool sample in new[]{false,true})Native.ValidateFilter(Engine.TargetWatch.Filter(addresses,sample));
            Assert(!Engine.TargetWatch.Public(System.Net.IPAddress.Loopback) && !Engine.TargetWatch.Public(System.Net.IPAddress.Parse("192.168.1.1")) &&
                !Engine.TargetWatch.Public(System.Net.IPAddress.IPv6Loopback),"watch filter compilation and local traffic exclusion");
            var counts=new Counters();
            foreach(bool v6 in new[]{false,true}){
                var addr=new byte[80];addr[10]=(byte)(v6?18:2);
                int ttl=v6?7:8;
                var plain=NamedHello(Routes.Targets[0].Host);
                var original=Frame(v6,443,plain);
                var packet=Packet.Parse((byte[])original.Clone());
                int t=packet.Transport,n;
                Assert(Native.WinDivertHelperEvalFilter(Engine.TargetWatch.Filter(addresses,false),original,(uint)original.Length,addr),
                    "target outbound filter "+v6);
                var incoming=Frame(v6,443,new byte[0]);
                incoming[t+13]=18;
                Packet.Word(incoming,t,443);Packet.Word(incoming,t+2,55000);
                incoming[v6?8:12]=33;incoming[v6?24:16]=32;
                Assert(Native.WinDivertHelperEvalFilter(Engine.TargetWatch.Filter(addresses,true),incoming,(uint)incoming.Length,Engine.Incoming(addr))
                    && Engine.TargetWatch.Flow(incoming,true)==Engine.TargetWatch.Flow(original,false),"SYN ACK flow matching "+v6);
                Assert(packet.Decoy()[ttl]==5 && packet.Decoy(3,false)[ttl]==3 && packet.Decoy(-1,false)==null &&
                    packet.Decoy(256,false)==null && Packet.Parse(Frame(v6,443,new byte[10])).Decoy(3,false)==null,
                    "legacy and short hop profiles "+v6);
                var synthetic=Packet.Parse(packet.Decoy(3,false));
                int offset=synthetic.NameStart(out n);
                Assert(offset>0 && Encoding.ASCII.GetString(synthetic.Data,offset,n)=="www.example.com" &&
                    !Encoding.ASCII.GetString(synthetic.Data).Contains(Routes.Targets[0].Host),"independent sample record "+v6);
                var sent=new List<byte[]>();
                Func<byte[],byte[],bool> send=(b,a)=>{sent.Add(b);return true;};
                Assert(!Engine.SendDecoy(packet,Transport.Auto,0,addr,send,counts) && sent.Count==0 &&
                    Engine.SendDecoy(packet,Transport.Auto,6,addr,send,counts) && sent.Count==1 && sent[0][ttl]==6,
                    "unknown distance skips automatic sample "+v6);
                sent.Clear();
                Assert(Engine.SendDecoy(packet,Transport.Wrong,0,addr,send,counts) && sent.Count==2 &&
                    Packet.Dword(sent[0],t+4)==Packet.Dword(original,t+4) &&
                    Packet.Dword(sent[1],t+4)==unchecked(Packet.Dword(original,t+4)-10000u) &&
                    Packet.Dword(sent[1],t+8)==unchecked(Packet.Dword(original,t+8)-66000u),"pair ordering and 32-bit rollover "+v6);
                for(int j=0;j<2;j++){
                    var copy=(byte[])sent[j].Clone();
                    Assert(Native.WinDivertHelperCalcChecksums(copy,(uint)copy.Length,(byte[])addr.Clone(),0) &&
                        copy.SequenceEqual(sent[j])==(j==1),"separate checksum behavior "+v6+" "+j);
                }
                Assert(original.SequenceEqual(packet.Data) && !Engine.SendDecoy(packet,Transport.DecoyOnly,0,addr,(b,a)=>false,counts),
                    "failed sample send leaves original untouched "+v6);
                bool valid=true;
                for(int split=1;split<plain.Length;split++){
                    var head=Packet.Parse(Frame(v6,443,plain.Take(split).ToArray()));
                    var tail=Packet.Parse(Frame(v6,443,plain.Skip(split).ToArray()));
                    Packet.Dword(tail.Data,t+4,unchecked(Packet.Dword(head.Data,t+4)+(uint)split));
                    var joined=head.Join(tail);
                    valid &= head.PartialHello && joined!=null && joined.Data.SequenceEqual(original) && joined.NameStart(out n)>0;
                    tail.Data[t+7]++;
                    valid &= head.Join(tail)==null;
                    tail.Data[t+7]--;tail.Data[t]++;
                    valid &= head.Join(tail)==null;
                }
                Assert(valid,"two-part hello at every split, sequence gaps and unrelated sockets "+v6);
            }
            Assert(Engine.TargetWatch.Estimate(64)==0 && Engine.TargetWatch.Estimate(62)==0 &&
                Engine.TargetWatch.Estimate(119)==5 && Engine.TargetWatch.Estimate(44)==10,"distance bounds");
            var r=new Routes();var token=CancellationToken.None;
            var alias=Packet.Parse(Frame(false,443,NamedHello("img.RBXCDN.com")));
            var exact=Packet.Parse(Frame(false,443,NamedHello(Routes.Targets[0].Host)));
            var unrelated=Packet.Parse(Frame(false,443,NamedHello("notroblox.com")));
            var calls=new List<Transport>();int preparations=0;
            Func<string> probe=()=>{
                var mode=r.ForPacket(exact);calls.Add(mode);
                if(r.ForPacket(alias)!=Transport.Default || r.ForPacket(unrelated)!=Transport.Default)throw new Exception("unconfirmed mode propagated");
                return mode==Transport.Wrong?"OK":"TLS-35";
            };
            string result=ServiceCheck.Select(r,0,Transport.Compatible,probe,token,true,()=>preparations++);
            Assert(ServiceCheck.NeedsFallback(result) && preparations==0 && calls.Count==5 &&
                !ServiceCheck.NeedsFallback("DNS") && !ServiceCheck.NeedsFallback("TCP") && !ServiceCheck.NeedsFallback("sertifika") &&
                !ServiceCheck.NeedsFallback("HTTP-429") && ServiceCheck.NeedsFallback("veri-56·v6"),
                "only unresolved TLS, receive or timeout failures trigger the last phase");
            result=ServiceCheck.Select(r,0,Transport.Compatible,probe,token,true,()=>preparations++,CheckPhase.Fallback);
            Assert(result=="OK" && calls.SequenceEqual(new[]{Transport.Compatible,Transport.Ordered,Transport.Normal,Transport.Simple,
                Transport.Fake,Transport.Auto,Transport.Fake3,Transport.DecoyOnly,Transport.Wrong,Transport.Wrong}) && preparations==1,
                "all original modes precede fallback and new choice requires two successes");
            Assert(r.ForPacket(alias)==Transport.Wrong && r.ForPacket(unrelated)==Transport.Default && r.Verified(1)==Transport.Default,
                "only committed choice applies to aliases");
            r.Clear();
            foreach(var reason in new[]{"OK","DNS","sertifika","HTTP-403","içerik"}){
                preparations=0;
                ServiceCheck.Select(r,1,Transport.Compatible,()=>reason,token,true,()=>preparations++);
                Assert(preparations==0,"no fallback after "+reason);
            }
            r.Clear();
            using(var stop=new CancellationTokenSource()){
                ServiceCheck.Select(r,0,Transport.Compatible,()=>{
                    if(r.Mode(0)==Transport.Fake3)stop.Cancel();
                    return "TLS-35";
                },stop.Token,true,null,CheckPhase.Fallback);
                Assert(stop.IsCancellationRequested && r.Mode(0)==Transport.Default && r.Verified(0)==Transport.Default,"canceled fallback rolls back");
            }
            var log=new Diag();
            log.Record(0,Transport.Fake3,35,"TLS-35·v4 192.0.2.1 secret.example");
            var text=log.Report(counts,0,0,0,0,2);
            Assert(text.Contains("curl=35") && text.Contains("Wrong captured=0 decoy=4") &&
                !text.Contains("192.0.2.1") && !text.Contains("secret.example") && !text.Contains("roblox"),
                "support report keeps numeric counters without raw text, domains or IPs");
        }
        static void DesktopChecks(){
            var healthy=new ServiceCheck();
            for(int i=0;i<3;i++)healthy.Results[i]="OK";
            var h=new Health{Dns=true,Secure=true};
            h.Include(healthy);
            Assert(!h.All && healthy.Passed==3 && h.Issue.Contains("3/8"),"three old probes cannot declare desktop health");
            Assert(ServiceCheck.Classify(3,0,"{\"data\":[{\"id\":994732206,\"description\":\"text\"}]}\n200")=="OK" &&
                ServiceCheck.Classify(3,0,"{\"data\":[]}\n200")=="içerik" &&
                ServiceCheck.Classify(3,0,"{\"data\":[{\"id\":1}]}\n200")=="içerik","check specific public catalog response");
            Assert(ServiceCheck.Classify(Routes.Gateway,0,"{\"url\":\"wss://gateway.discord.gg/\"}\n200")=="OK" &&
                ServiceCheck.Classify(Routes.Gateway,0,"{\"url\":\"ws://gateway.discord.gg\"}\n200")=="içerik" &&
                ServiceCheck.Classify(Routes.Gateway,0,"{\"url\":\"wss://gateway.discord.gg.other.test\"}\n200")=="içerik",
                "secure gateway response and exact host");
            var socket=Routes.Targets[Routes.Socket];
            Assert(DesktopProbe.ValidBody(socket,"{\"op\":10,\"d\":{\"heartbeat_interval\":41250},\"s\":null,\"t\":null}") &&
                !DesktopProbe.ValidBody(socket,"{\"op\":10,\"d\":{}}") && !DesktopProbe.ValidBody(socket,"{\"op\":1,\"d\":{\"heartbeat_interval\":1}}") &&
                !DesktopProbe.ValidBody(socket,"<html/>"),"require WebSocket Hello and positive heartbeat interval");
            Assert(ServiceCheck.NeedsFallback("WS-bağlantı") && !ServiceCheck.NeedsFallback("WS-yanıt") &&
                !ServiceCheck.NeedsFallback("sertifika"),"do not treat invalid content or certificates as successful connections");
            using(var stop=new CancellationTokenSource()){
                stop.Cancel();
                int? exit;
                Assert(ServiceCheck.Request(Routes.Socket,stop.Token,out exit,false)=="iptal" && exit==null &&
                    ServiceCheck.Request(Routes.Updater,stop.Token,out exit,false)=="iptal","cancellation before starting desktop probes");
            }
            var routes=new Routes();var none=CancellationToken.None;
            var successful=new ServiceCheck();
            for(int i=0;i<Routes.Targets.Length;i++){
                var order=new List<Transport>();
                int prepare=0;
                Func<string> response=()=>{
                    Transport mode=routes.Mode(i);
                    order.Add(mode);
                    if(mode==Transport.Auto)return "OK";
                    if(mode==Transport.Normal || (i!=0 && (mode==Transport.Ordered || mode==Transport.Simple)))return "süre";
                    return "TLS-35·v4";
                };
                string err=ServiceCheck.Select(routes,i,Transport.Compatible,response,none,true,()=>prepare++);
                int attempts=order.Count;
                if(ServiceCheck.CanRetry(err))
                    err=ServiceCheck.Select(routes,i,Transport.Compatible,response,none,true,()=>prepare++,CheckPhase.Alternate);
                if(ServiceCheck.NeedsFallback(err))
                    err=ServiceCheck.Select(routes,i,Transport.Compatible,response,none,true,()=>prepare++,CheckPhase.Fallback);
                Assert(err=="OK" && prepare==1 && routes.Verified(i)==Transport.Auto && order.Count==attempts+3 &&
                    order.Skip(attempts+1).SequenceEqual(new[]{Transport.Auto,Transport.Auto}),"replayed TLS failures, timeouts and verified recovery "+(i+1));
                successful.Results[i]=err;
            }
            Assert(successful.Complete && successful.Passed==8,"all desktop checks required");
            foreach(var domain in new[]{"auth.roblox.com","users.roblox.com","assetdelivery.roblox.com","setup.rbxcdn.com",
                "stable.dl2.discordapp.net","cdn.discordapp.com","gateway-us-east1-c.discord.gg","remote-auth-gateway.discord.gg"}){
                byte[] q=Query(domain);
                Assert(Routes.AliasForDns(q,q.Length)==Routes.Family(domain) &&
                    routes.ForPacket(Packet.Parse(Frame(false,443,NamedHello(domain.ToUpperInvariant()))))==Transport.Auto,
                    "consistent DNS and TLS family "+domain);
            }
            foreach(var index in new[]{Routes.Client,Routes.Gateway,Routes.Updater,Routes.Socket}){
                Assert(Engine.Related(index).All(host=>Routes.Family(host)==index),"preparation stays in its service family "+index);
            }
            Assert(Routes.Family("notdiscord.com")==-1 && Routes.Family("discord.gg.example.org")==-1 &&
                Routes.Family("badroblox.com")==-1 && Routes.Family("discordapp.net.example.org")==-1 &&
                Routes.Family("example.net")==-1,"reject lookalike and unrelated domains");
            byte[] query=Query("auth.roblox.com");
            var reply=Positive(query);
            Assert(Resolver.AnswerAddresses(query,query.Length,reply).Length==1 &&
                Resolver.AnswerAddresses(query,query.Length,reply.Take(reply.Length-1).ToArray()).Length==0,
                "accept complete A record and reject truncated data");
            reply[reply.Length-4]=10;
            Assert(Resolver.AnswerAddresses(query,query.Length,reply).Length==0,"private reply excluded");
            var q6=(byte[])query.Clone();Packet.Word(q6,q6.Length-4,28);
            var reply6=q6.Concat(new byte[]{192,12,0,28,0,1,0,0,0,35,0,16}).Concat(System.Net.IPAddress.Parse("2001:db8::23").GetAddressBytes()).ToArray();
            reply6[2]=129;reply6[3]=128;reply6[7]=1;
            Assert(Resolver.AnswerAddresses(q6,q6.Length,reply6).Length==1,"complete AAAA answer");
            var dns=new Fake{ActiveRoutes=routes};dns.TryAlternate(Routes.Client);
            Assert(dns.Lookup(query,query.Length)!=null && dns.Google==1 && dns.Primary==0,"verified family resolver leaves general DNS unchanged");
            routes.Clear();
            Assert(routes.ForPacket(Packet.Parse(Frame(false,443,NamedHello("cdn.discordapp.com"))))==Transport.Default,
                "network change removes desktop selection");
            var log=new Diag();log.Record(Routes.Socket,Transport.Auto,null,"WS-bağlantı");
            var text=log.Report(new Counters(),7,0,0,0,0);
            Assert(text.Contains("passed=7/8") && text.Contains("kind=Socket") && text.Contains("result=ws-connect") &&
                !text.Contains("discord") && !text.Contains("roblox"),"desktop result diagnostics without hostnames");
            var folder=Path.Combine(Path.GetTempPath(),"vibeport-tests-"+Guid.NewGuid().ToString("N"));
            var filename=Path.Combine(folder,"vibeport-tani.txt");
            Directory.CreateDirectory(folder);
            try{
                var counters=new Counters();
                Assert(log.Write(folder,counters,7,0,0,0,0) && File.Exists(filename),"create diagnostics in isolated folder");
                counters.Capture(Transport.Auto);
                counters.Unmeasured++;
                Assert(log.Write(folder,counters,7,0,0,0,0) && File.ReadAllText(filename).Contains("Auto captured=0") &&
                    File.ReadAllText(filename).Contains("Auto captured=1") && File.ReadAllText(filename).Contains("noSample=1"),
                    "report keeps original counters and updated session totals");
                File.WriteAllText(filename,"vibeport notes");
                Assert(!log.Write(folder,counters,7,0,0,0,0) && File.ReadAllText(filename)=="vibeport notes",
                    "prefix alone never authorizes overwriting personal notes");
                var off=new Diag{Enabled=false};
                File.Delete(filename);
                Assert(!off.Write(folder,counters,7,0,0,0,0) && !File.Exists(filename),"disabled logging cannot write a report");
                File.WriteAllText(filename,"unrelated data");
                Assert(!log.Write(folder,counters,7,0,0,0,0) && File.ReadAllText(filename)=="unrelated data",
                    "leave unrelated file alone");
            }finally{File.Delete(filename);Directory.Delete(folder);}
        }
        static void RecoveryChecks(){
            var none=CancellationToken.None;
            var log=new Diag();
            var workers=Enumerable.Range(0,8).Select(i=>ServiceCheck.ProbeWorker(()=>{
                log.Record(i,Transport.Default,null,i==0?"TLS":"OK");
                log.Record(i,Transport.Default,null,"OK");
            },none)).ToArray();
            Task.WaitAll(workers);
            Assert(log.Report(new Counters(),8,0,0,0,0).Contains("firstAttempt=7/8 recorded=8"),"eight probes distinguish retries from first success");
            var cancelledWorker=ServiceCheck.ProbeWorker(()=>{throw new Exception();},new CancellationToken(true));
            try{cancelledWorker.GetAwaiter().GetResult();}catch(OperationCanceledException){}
            Assert(cancelledWorker.IsCanceled,"cancelled probe never starts");
            const string tls="TLS-35·v4";
            foreach(int count in new[]{1,2,3}){
                var checks=new ServiceCheck();
                for(int i=0;i<8;i++)checks.Results[i]=i<count?tls:"OK";
                var initial=new Health{Dns=true,Secure=true};initial.Include(checks);
                Assert(!initial.All && initial.Issue.Contains((8-count)+"/8") && initial.Issue.Contains("Sürüm") &&
                    (count<2 || initial.Issue.Contains("Medya")) && checks.HasTransientFailure,
                    "partial result with healthy DNS and TLS "+(8-count)+"/8");
                var calls=new int[8];
                var waits=new List<int>();
                checks.RetryPending(i=>{
                    calls[i]++;
                    checks.Results[i]=(i==0 && calls[i]==1)?tls:"OK";
                    return Task.FromResult(true);
                },(delay,ct)=>{
                    if(!checks.Progress.Contains("Tekrar"))throw new Exception("retry progress");
                    waits.Add(delay);return Task.FromResult(true);
                },none).GetAwaiter().GetResult();
                var after=new Health{Dns=true,Secure=true};after.Include(checks);
                Assert(after.All && checks.Passed==8 && calls[0]==2 && calls.Skip(1).Take(count-1).All(n=>n==1) &&
                    calls.Skip(count).All(n=>n==0) && waits.SequenceEqual(new[]{600,1500}) && checks.Recovering==0,
                    "only transient failures repeated to 8/8 from "+(8-count)+"/8");
            }
            var permanent=new ServiceCheck();
            foreach(string code in new[]{"DNS","TCP"}){
                var one=new ServiceCheck();
                for(int i=0;i<8;i++)one.Results[i]=i==3?code:"OK";
                one.RetryPending(i=>{
                    if(i!=3)throw new Exception("healthy service retried");
                    one.Results[i]="OK";return Task.FromResult(true);
                },(ms,ct)=>Task.FromResult(true),none).GetAwaiter().GetResult();
                Assert(one.Complete,"single pending "+code+" check recovers");
            }
            var fixedErrors=new[]{"sertifika","HTTP-403","HTTP-429","içerik","WS-yanıt","yanıt","istemci","OK"};
            Array.Copy(fixedErrors,permanent.Results,8);
            permanent.RetryPending(i=>{throw new Exception("permanent retry");},
                (ms,ct)=>{throw new Exception("unwanted delay");},none).GetAwaiter().GetResult();
            Assert(!permanent.HasTransientFailure && !permanent.Complete && permanent.Passed==1,
                "do not retry or relabel certificate, application or access errors");
            var late=new ServiceCheck();
            for(int i=0;i<8;i++)late.Results[i]=i==1?tls:"OK";
            int attempts=0;
            late.RetryPending(i=>{attempts++;late.Results[i]=tls;return Task.FromResult(true);},
                (ms,ct)=>Task.FromResult(true),none).GetAwaiter().GetResult();
            Assert(attempts==2 && late.Passed==7 && !late.Complete,"bounded failure stays at 7/8");
            using(var stop=new CancellationTokenSource()){
                var pending=late.RetryPending(i=>{throw new Exception("late probe");},(ms,ct)=>{
                    stop.Cancel();return Task.FromResult(true);
                },stop.Token);
                try{pending.GetAwaiter().GetResult();}catch(OperationCanceledException){}
                Assert(pending.IsCanceled && late.Recovering==0 && late.Passed==7,"cancel while waiting for recheck");
            }
            var samples=new Queue<string>(new[]{"OK",tls,"OK","OK"});
            int pauses=0;
            Assert(ServiceCheck.Confirm(()=>samples.Dequeue(),true,true,none,ms=>pauses++)=="OK" &&
                samples.Count==0 && pauses==1,"two fresh consecutive successes after a TLS interruption");
            samples=new Queue<string>(new[]{"OK",tls,"OK",tls});
            Assert(ServiceCheck.Confirm(()=>samples.Dequeue(),true,true,none,ms=>{})==tls && samples.Count==0,
                "isolated successes cannot hide a recurring failure");
            var routes=new Routes();
            var first=ServiceCheck.Select(routes,0,Transport.Compatible,()=>"OK",none,true,null,CheckPhase.Fallback);
            samples=new Queue<string>(new[]{"OK",tls,"OK","OK"});
            Assert(ServiceCheck.Select(routes,0,Transport.Compatible,()=>samples.Dequeue(),none,true,null,
                CheckPhase.Recheck,ms=>{})=="OK" && samples.Count==0,"recheck needs two fresh successes after TLS interruption");
            samples=new Queue<string>(new[]{tls,"OK","OK"});
            var next=ServiceCheck.Select(routes,0,Transport.Compatible,()=>{
                if(routes.Mode(0)!=Transport.Auto)throw new Exception("abandoned verified setting");
                return samples.Dequeue();
            },none,true,null,CheckPhase.Standard,ms=>{});
            Assert(first=="OK" && next=="OK" && routes.Verified(0)==Transport.Auto && samples.Count==0,
                "known good service recovers without restarting unrelated trials");
            Assert(new[]{1,2,3,4,100}.Select(MainWindow.CheckDelay).SequenceEqual(new[]{3,8,18,45,45}) &&
                MainWindow.CheckDelay(0)==45,"partial failures back off without an endless rapid loop");
            Assert(Engine.IdleAge(30000,0,false)==30000 && Engine.IdleAge(29999,0,false)<0 &&
                Engine.IdleAge(40000,0,true)<0 && Engine.IdleAge(100,101,false)<0 &&
                Engine.IdleAge(int.MinValue+30000,int.MaxValue,false)==30001,
                "idle release protects busy, buffered and recently used groups across tick rollover");
            var diag=new Diag();
            diag.Context(true,1);
            var totals=new Counters{Capacity=9,Unmeasured=30,Released=4};
            var saved=diag.Report(totals,8,0,0,0,135);
            diag.Context(false,2);
            Assert(saved.Contains("tcpPreference=on check=1") && saved.Contains("noSample=30 capacityLimit=9 idleReleased=4") &&
                diag.Report(totals,8,0,0,0,135).Contains("tcpPreference=off check=2"),
                "diagnostic context distinguishes TCP preference and checks after restart");
        }
        static void CheckDiagnostics(){
            string handshake=ServiceCheck.FromCurl(0,35,"\n000|0.000000|2001:db8::1");
            string receive=ServiceCheck.FromCurl(1,56,"\n000|0.000000|192.0.2.1");
            string data=ServiceCheck.FromCurl(2,56,"private\n200|0.203000|192.0.2.2");
            Assert(handshake=="TLS-35·v6" && receive=="alım-56·v4" && data=="veri-56·v4",
                "separate handshake, receive and post-handshake errors without storing addresses");
            Assert(new[]{handshake,receive,data}.All(ServiceCheck.CanRetry) && !ServiceCheck.CanRetry("HTTP-403"),
                "detailed network codes retain retry behavior");
            Assert(ServiceCheck.FromCurl(0,35,"")=="TLS-35" && ServiceCheck.FromCurl(2,56,"\n000||")=="alım-56",
                "handle missing curl details");
            Assert(ServiceCheck.FromCurl(0,35,"\n000|0.0|192.0.2.1","schannel (0x8009030f) private-text")=="TLS-35·v4·8009030F" &&
                ServiceCheck.FromCurl(1,56,"","Recv failure: Connection reset by peer")=="alım-56·RST" &&
                ServiceCheck.FromCurl(0,35,"","private-text 192.0.2.1 0x12345678")=="TLS-35",
                "only recognized status codes or reset markers reach the display");
            Assert(ServiceCheck.FromCurl(0,0,"{\"version\":\"1\"}\n200|0.020000|192.0.2.1")=="OK" &&
                ServiceCheck.FromCurl(0,60,"\n000|0.000000|192.0.2.1")=="sertifika" &&
                ServiceCheck.FromCurl(0,0,"<html/>\n200|0.030000|192.0.2.1")=="içerik",
                "curl metadata preserves content and certificate checks");
            Func<CancellationToken,Task<Health>> good=ct=>Task.FromResult(new Health{Dns=true,Secure=true,Millis=45});
            var failed=new CheckSession(true);
            failed.Run(good,(checks,ct)=>{
                for(int i=0;i<checks.Results.Length;i++)checks.Results[i]=handshake;
                return Task.FromResult(true);
            },CancellationToken.None).GetAwaiter().GetResult();
            Assert(!failed.General.All && failed.General.Secure && failed.General.Millis==45 &&
                failed.General.Issue.Contains("0/8") && failed.General.Issue.Contains("Genel DNS/TLS başarılı"),
                "failed services preserve general TLS success without marking everything healthy");
            var slow=new CheckSession(true);
            var gate=new TaskCompletionSource<bool>();
            ServiceCheck live=slow.Services;
            live.Results[0]="OK";live.Results[1]=receive;
            Assert(slow.Progress.Contains("1/8") && slow.Progress.Contains("30 sn"),"only verified results count in live progress");
            var sw=System.Diagnostics.Stopwatch.StartNew();
            slow.Run(good,(checks,ct)=>gate.Task,CancellationToken.None,300).GetAwaiter().GetResult();
            live.Results[2]="OK";
            gate.SetResult(true);
            Assert(sw.ElapsedMilliseconds<2500 && slow.Services.Results.Take(2).SequenceEqual(new[]{"OK",receive}) &&
                slow.Services.Results.Skip(2).All(x=>x=="süre") &&
                !slow.General.All && slow.General.Secure,"deadline preserves partial results and ignores late completion");
            foreach(bool recover in new[]{false,true}){
                var last=new CheckSession(true);
                for(int j=0;j<7;j++)last.Services.Results[j]="OK";
                last.Run(good,async (checks,ct)=>{
                    await Task.Delay(recover?130:3000,ct);
                    checks.Results[7]="OK";
                },CancellationToken.None,50,recover?1200:80).GetAwaiter().GetResult();
                Assert(last.General.All==recover && last.Services.Passed==(recover?8:7),
                    recover?"last service finishes within grace":"grace ends without false success");
            }
            var custom=new CheckSession(false);
            var faulted=new CheckSession(true);
            faulted.Run(good,(checks,ct)=>{
                for(int j=0;j<checks.Results.Length;j++)checks.Results[j]="OK";
                throw new IOException("simulated test completion failure");
            },CancellationToken.None).GetAwaiter().GetResult();
            Assert(!faulted.General.All && faulted.Services.Complete,"a fault after eight replies is not a completed check");
            custom.Run(ct=>Task.FromResult(new Health{Issue="DNS zaman aşımı"}),null,CancellationToken.None).GetAwaiter().GetResult();
            Assert(custom.Services==null && !custom.General.All && custom.General.Issue=="DNS zaman aşımı",
                "custom host does not run extra services");
            var stopped=new CheckSession(true);
            using(var stop=new CancellationTokenSource()){
                var task=stopped.Run(good,(checks,ct)=>Task.Delay(5000,ct),stop.Token);
                stop.Cancel();
                try{task.GetAwaiter().GetResult();}catch(OperationCanceledException){}
                Assert(task.IsCanceled && stopped.General==null,"manual stop does not publish a timeout");
            }
            var passed=new CheckSession(true);
            passed.Run(good,(checks,ct)=>{
                for(int i=0;i<checks.Results.Length;i++)checks.Results[i]="OK";
                return Task.FromResult(true);
            },CancellationToken.None).GetAwaiter().GetResult();
            Assert(passed.General.All && passed.Services.Complete,"full verification still succeeds");
        }
        static void Run() {
            Engine.Prepare();
            Assert(true,"WinDivert file hashes and native filter compiler");
            CheckDiagnostics();
            CompatibilityChecks();
            DesktopChecks();
            RecoveryChecks();
            var q=Resolver.ProbeQuery();
            Assert(Resolver.Question(q)==q.Length,"DNS question");
            var startup=Resolver.ProbeQuery(Routes.Targets[0].Host.ToUpperInvariant());
            Assert(Routes.TargetForDns(startup,startup.Length)==0 && Routes.TargetForDns(q,q.Length)==-1,"select only declared service DNS queries");
            var alternateDNS=new Fake();
            alternateDNS.TryAlternate(0);
            Assert(alternateDNS.ForTarget(0)==1 && alternateDNS.ForTarget(1)==0 && alternateDNS.Primary==0,"isolate resolver choice");
            var folded=Positive(startup);
            for(int j=12;j<startup.Length-4;j++)if(folded[j]>=65 && folded[j]<=90)folded[j]+=32;
            Assert(Resolver.Match(startup,startup.Length,folded),"DNS equivalent case");
            Assert(ServiceCheck.Classify(0,0,"{\"version\":\"1\"}\n200")=="OK" &&
                ServiceCheck.Classify(0,0,"<html></html>\n200")!="OK" &&
                ServiceCheck.Classify(0,60,"")=="sertifika","reject HTML and untrusted HTTPS");
            Assert(ServiceCheck.Classify(1,0,"{\"data\":[]}\n200")=="içerik" &&
                ServiceCheck.Classify(1,0,"{\"data\":[{\"targetId\":994732206,\"imageUrl\":\"https://cdn.example/image.png\"}]}\n200")=="OK" &&
                ServiceCheck.Classify(1,0,"{\"data\":[{\"targetId\":994732206,\"imageUrl\":null}]}\n200")=="içerik" &&
                ServiceCheck.Classify(2,0,"{\"universeId\":1}\n200")=="OK" &&
                ServiceCheck.Classify(2,0,"{}\n403")!="OK","check service-specific responses");
            var routes=new Routes();var ok=System.Threading.CancellationToken.None;
            var sequence=new Queue<string>(new[]{"TLS","OK","OK"});
            Assert(ServiceCheck.Select(routes,0,Transport.Compatible,()=>sequence.Dequeue(),ok,true)=="OK" &&
                routes.Mode(0)==Transport.Ordered && routes.Mode(1)==Transport.Default && sequence.Count==0,"repeat success and retain setting for one service");
            var unstable=new Queue<string>(new[]{"OK","TLS","TCP","süre"});
            Assert(ServiceCheck.Select(routes,0,Transport.Compatible,()=>unstable.Count>0?unstable.Dequeue():"süre",ok,true)!="OK" &&
                routes.Mode(0)==Transport.Ordered,"single success does not hide intermittent TLS");
            Assert(ServiceCheck.Select(routes,0,Transport.Compatible,()=>"sertifika",ok,true)=="sertifika"
                && routes.Mode(0)==Transport.Ordered,"preserve certificate failure");
            var cancel=new System.Threading.CancellationTokenSource();
            Assert(ServiceCheck.Select(routes,0,Transport.Compatible,()=>{cancel.Cancel();return "OK";},cancel.Token,true)=="iptal" && routes.Mode(0)==Transport.Ordered,"cancel without committing trial");
            routes.Clear();
            Assert(routes.Mode(0)==Transport.Default,"connection change removes temporary choices");
            Assert(Resolver.Question(Query("printer.local"))==0 && Resolver.Question(Query("nas"))==0 &&
                Resolver.Question(Query("home.arpa"))==0 && Resolver.Question(Query("example.net"))>0,"public and local names");
            var mock=new Fake();
            Assert(mock.Lookup(q,q.Length)!=null && mock.Google==1 && mock.Primary==1,"missing IPv4 record, secondary provider");
            mock.Available=-1;Assert(mock.Lookup(q,q.Length)==null,"offline fallback");
            mock.Available=0;Assert(mock.Lookup(q,q.Length)!=null && mock.Primary==0,"reconnect");
            var invalid=Positive(q);invalid[0]++;
            Assert(!Resolver.Match(q,q.Length,invalid),"reject wrong transaction");
            invalid=Positive(q);invalid[14]++;
            Assert(!Resolver.Match(q,q.Length,invalid),"reject wrong question");
            foreach(bool six in new[]{false,true}) {
                var address=new byte[80];address[10]=(byte)(six?18:2);
                byte[] b=Frame(six,443,Hello());
                Assert(Native.WinDivertHelperEvalFilter(Engine.Filter(true),b,(uint)b.Length,address),"HTTPS filter "+six);
                var packet=Packet.Parse(b);
                var parts=packet.Segments(true);
                Assert(parts.Length==3 && parts.SelectMany(x=>x.Skip(packet.Body)).SequenceEqual(Hello()),"preserve all handshake bytes");
                foreach(bool compatibility in new[]{false,true}){
                    var order=Enumerable.Range(0,parts.Length).Select(i=>Engine.Index(i,parts.Length,compatibility)).ToArray();
                    var received=order.Select(i=>parts[i]).OrderBy(p=>unchecked((uint)((Packet.Word(p,packet.Transport+4)<<16)|Packet.Word(p,packet.Transport+6))+1u));
                    Assert(received.SelectMany(p=>p.Skip(packet.Body)).SequenceEqual(Hello()),"TCP reassembly "+six+" "+compatibility);
                }
                Assert(parts.All(x=>Packet.Parse(x)!=null || x.Length<packet.Body+6) &&
                    Packet.Word(parts[1],packet.Transport+6)==1 && Packet.Word(parts[1],packet.Transport+4)==0,"length and sequence wrap");
                Assert(parts.All(x=>Native.WinDivertHelperCalcChecksums(x,(uint)x.Length,address,0)),"native TCP checksums");
                byte[] http=Frame(six,80,Encoding.ASCII.GetBytes("GET / HTTP/1.1\r\nHost: example.net\r\n\r\n"));
                Assert(Packet.Parse(http).Segments(false).Length==2 && Native.WinDivertHelperEvalFilter(Engine.Filter(false),http,(uint)http.Length,address),"HTTP");
                var dns=Frame(six,53,q);
                Assert(Native.WinDivertHelperEvalFilter(Engine.Filter(true),dns,(uint)dns.Length,address) &&
                   !Native.WinDivertHelperEvalFilter(Engine.Filter(false),dns,(uint)dns.Length,address),"DNS opt-out");
                var request=Packet.Parse(dns);
                var answer=request.Answer(Positive(q));
                var back=Engine.Incoming(address);
                Assert((back[10]&2)==0 && ((back[10]&16)!=0)==six && answer[six?8:12]==33 &&
                    Packet.Word(answer,request.Transport)==53 && Packet.Word(answer,request.Transport+2)==55000 &&
                    Native.WinDivertHelperCalcChecksums(answer,(uint)answer.Length,back,0),"only reply to original socket");
                Assert(!Native.WinDivertHelperEvalFilter(Engine.Filter(true),answer,(uint)answer.Length,back),"no recursion");
                b[packet.Body]=23;
                Assert(!Native.WinDivertHelperEvalFilter(Engine.Filter(true),b,(uint)b.Length,address),"skip application data");
            }
            byte[] lan=Frame(false,443,Hello());lan[16]=10;
            Assert(Packet.Parse(lan)==null,"LAN unchanged");
            Assert(Packet.Parse(Frame(false,45000,Hello()))==null,"other ports unchanged");
            var first=Frame(false,53,new byte[1200]);
            Packet.Word(first,22,443);
            first[28]=192;first[32]=1;
            var outbound=new byte[80];outbound[10]=2;
            Assert(Native.WinDivertHelperEvalFilter(Engine.Quic,first,(uint)first.Length,outbound),"optional HTTP/3 initial datagram");
            first[28]=64;
            Assert(!Native.WinDivertHelperEvalFilter(Engine.Quic,first,(uint)first.Length,outbound),"unrelated UDP 443 unchanged");
            byte[] opt=q.Concat(new byte[]{0,0,41,4,208,0,0,0,0,0,0}).ToArray();opt[11]=1;
            Assert(Resolver.Question(opt)==q.Length,"EDNS query");
            Assert(Packet.Parse(Frame(false,443,Hello())).Segments(false).Length==2,"simple segmentation option");
            var longPayload=Hello().Concat(new byte[6230]).ToArray();
            foreach(var prefix in new[]{"","img.","thumbnails.","cdn.assets.region."}){
                var label=Encoding.ASCII.GetBytes(prefix+"example.net");
                Assert(Packet.LabelCenter(label,0,label.Length)==prefix.Length+3,"consistent alias handling "+prefix);
                var body=Hello().Take(61).Concat(label).ToArray();
                Packet.Word(body,3,body.Length-5);
                Packet.Word(body,7,body.Length-9);
                Packet.Word(body,50,label.Length+9);
                Packet.Word(body,54,label.Length+5);
                Packet.Word(body,56,label.Length+3);
                Packet.Word(body,59,label.Length);
                var packetWithAlias=Packet.Parse(Frame(false,443,body));
                var parts=packetWithAlias.Segments(true);
                Assert(parts.Length==3 && parts[2].Length==packetWithAlias.Body+8 &&
                    parts.SelectMany(part=>part.Skip(packetWithAlias.Body)).SequenceEqual(body),"complete alias handshake "+prefix);
            }
            var longPacket=Packet.Parse(Frame(true,443,longPayload));
            var pieces=longPacket.Segments(true);
            Assert(pieces.All(p=>p.Length<=1280) && pieces.SelectMany(p=>p.Skip(longPacket.Body)).SequenceEqual(longPayload),"long IPv6 handshake");
            Assert(Health.Normalize("  Example.COM. ")=="example.com" && Health.Normalize("")==Health.DefaultHost,"domain selection");
            Assert(Health.Normalize(".")==null && Health.Normalize("example.com..")==null,"invalid roots cannot reset the target silently");
            Assert(!Resolver.CanProbe("printer.local") && !Resolver.CanProbe("box.lan") &&
                !Resolver.CanProbe("demo.internal") && Resolver.CanProbe("www.microsoft.com"),"manual and background DNS exclusions agree");
            Assert(!Resolver.Match(null,25,new byte[25]) && !Resolver.HasRecord(new byte[3],17,1),"incomplete DNS input is ignored");
            var localQuery=Resolver.ProbeQuery("private.internal");
            Assert(new Resolver().Lookup(localQuery,localQuery.Length)==null,"local name excluded even with a caller-supplied question length");
            Assert(!ServiceHost.ClientMode && !ServiceHost.ServicePath,"portable path does not select service mode");
            Assert(Enumerable.Range(0,16).All(ServiceHost.ValidStart)&&!ServiceHost.ValidStart(-1)&&!ServiceHost.ValidStart(16),"service accepts only four option bits");
            var rules=ServiceHost.Permissions().GetAccessRules(true,false,typeof(System.Security.Principal.SecurityIdentifier));
            Assert(rules.Count==3,"small local pipe access list");
            ReleaseChecks.Run(Assert);
            string uniquePipe="vibeport.test."+Guid.NewGuid().ToString("N");
            var acl=ServiceHost.Permissions();
            using(var identity=System.Security.Principal.WindowsIdentity.GetCurrent())
             acl.AddAccessRule(new System.IO.Pipes.PipeAccessRule(identity.User,System.IO.Pipes.PipeAccessRights.FullControl,System.Security.AccessControl.AccessControlType.Allow));
            using(var server=new System.IO.Pipes.NamedPipeServerStream(uniquePipe,System.IO.Pipes.PipeDirection.InOut,1,System.IO.Pipes.PipeTransmissionMode.Byte,System.IO.Pipes.PipeOptions.Asynchronous,4096,4096,acl))
            using(var client=new System.IO.Pipes.NamedPipeClientStream(".",uniquePipe,System.IO.Pipes.PipeAccessRights.ReadWrite,System.IO.Pipes.PipeOptions.Asynchronous,System.Security.Principal.TokenImpersonationLevel.Identification,HandleInheritability.None)){
                var connect=server.BeginWaitForConnection(null,null);
                client.Connect(2000);server.EndWaitForConnection(connect);
                client.WriteByte(11);Assert(server.ReadByte()==11,"local pipe transfers fixed startup options");
                server.WriteByte(1);Assert(client.ReadByte()==1,"local pipe startup acknowledgement");
                Assert(!ServiceHost.Server(client),"reject unrelated server PID");
            }
            string eventName=@"Local\vibeport.test."+Guid.NewGuid().ToString("N");
            Assert(!Program.NotifyExisting(eventName,false),"first launch without existing instance");
            using(var signal=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,eventName)){
                Assert(Program.NotifyExisting(eventName,true)&&!signal.WaitOne(0),"login stays in background");
                Assert(Program.NotifyExisting(eventName,false)&&signal.WaitOne(0),"second manual launch wakes existing window");
                Assert(!signal.WaitOne(0),"wake consumed once");
            }
            Assert(!Program.NotifyExisting(eventName,false),"reopen after exit");
            foreach(var area in new[]{new System.Drawing.Rectangle(-1920,40,1920,1040),new System.Drawing.Rectangle(50,0,750,550),new System.Drawing.Rectangle(0,0,3840,2120),new System.Drawing.Rectangle(0,0,1024,720)})
             foreach(int dpi in new[]{96,144,192,288})
              foreach(int width in new[]{900,700}){
               float scale;
               var box=WindowFit.Center(area,width,width==900?682:590,dpi,out scale);
               Assert(area.Contains(box)&&Math.Abs((box.Left-area.Left)-(area.Right-box.Right))<=1&&Math.Abs((box.Top-area.Top)-(area.Bottom-box.Bottom))<=1,"centered and visible "+area.Width+" / "+dpi+" / "+width);
              }
            Assert(Preferences.Flag(null,true)&&Preferences.Flag(-1,true)&&!Preferences.Flag(2,false),"invalid preference preserves default");
            Assert(Preferences.Flag("1",false)&&!Preferences.Flag(0,true)&&!Preferences.Flag("0",true),"legacy and current preference formats");
            string appPath=@"C:\Program Files\vibeport\vibeport.exe";
            string sid;
            using(var identity=System.Security.Principal.WindowsIdentity.GetCurrent())sid=identity.User.Value;
            string xml=Preferences.TaskXml(appPath,sid);
                string earlyXml=UserSignIn.Xml(appPath,sid,false);
                Assert(xml.Contains("<Priority>4</Priority>")&&earlyXml.Contains("<Priority>4</Priority>"),"priority 4 for both startup definitions");
                Assert(earlyXml.Contains("<RunLevel>LeastPrivilege</RunLevel>")&&!earlyXml.Contains("HighestAvailable")&&!earlyXml.Contains("<Delay>"),"installed startup has no extra delay or elevation");
                Assert(UserSignIn.OwnTask(earlyXml,appPath,true)&&!UserSignIn.OwnTask(xml,appPath,true),"early startup accepts only normal user task");
                Assert(!UserSignIn.OwnTask(earlyXml.Replace(sid,"S-1-0-0"),appPath,true)&&!UserSignIn.OwnTask(earlyXml.Replace("--login","--other"),appPath,true),"early startup rejects foreign owner or action");
            Assert(!Preferences.OwnTask(xml.Replace(sid,"S-1-0-0"),appPath),"reject another user's login task");
            Assert(!Preferences.OwnTask(xml.Replace("LogonTrigger","BootTrigger"),appPath),"reject non-login task");
            Assert(!Preferences.OwnTask(xml.Replace("</Exec>","<Command>other</Command></Exec>"),appPath),"reject duplicate task commands");
            Assert(!Preferences.OwnTask(null,appPath),"reject missing task XML");
            Assert(Previous.MatchesService("\"C:\\Program Files\\GoodbyeDPI.exe\" -x"),"recognize quoted legacy service path");
            Assert(Previous.MatchesService(@"D:\old\goodbyedpi.exe"),"recognize exact legacy service");
            Assert(!Previous.MatchesService(@"C:\other.exe C:\old\goodbyedpi.exe"),"service argument is not the executable");
            Assert(!Previous.MatchesService("\"C:\\old\\goodbyedpi.exe\".bak"),"reject malformed service path");
            Assert(Preferences.OwnTask(xml,appPath),"recognize exact logon task");
            Assert(!Preferences.OwnTask(xml.Replace("Program Files","other"),appPath) &&
                !Preferences.OwnTask(xml.Replace("--login","--other"),appPath) &&
                !Preferences.OwnTask(xml.Replace("</Actions>","<Exec/></Actions>"),appPath) &&
                !Preferences.OwnTask("malformed",appPath),"reject foreign, additional or malformed actions");
            Assert(Preferences.SameFile("src/View.cs","src/View.cs") && !Preferences.SameFile("src/View.cs","src/Checks.cs"),"startup copy comparison protects different installations");
            Assert(AppDomain.CurrentDomain.SetupInformation.TargetFrameworkName==".NETFramework,Version=v4.8","modern framework explicitly targeted");
            using(var mem=new MemoryStream())
            using(var ssl=new System.Net.Security.SslStream(mem,false)){
                bool accepted=false;
                try{accepted=Health.Handshake(ssl,"example.com").Wait(2500);}
                catch(Exception e){
                    var root=e.GetBaseException();
                    accepted=root is IOException || root is System.ComponentModel.Win32Exception || root is System.Security.Authentication.AuthenticationException;
                }
                Assert(accepted,"TLS selection passes protocol validation before offline I/O");
            }
            Assert(Health.Normalize("https://example.com")==null && Health.Normalize("domain.test/secret")==null &&
                Health.Normalize("bad\nname.test")==null && Health.Normalize("test;bad.com")==null,"reject paths and invalid names");
            Assert(Preferences.Command(@"C:\Program Files\vibeport\vibeport.exe")=="\"C:\\Program Files\\vibeport\\vibeport.exe\" --login","startup command uses quoted path");
            Assert(MainWindow.Backoff(0)==3 && MainWindow.Backoff(1)==6 && MainWindow.Backoff(8)==60,"bounded reconnect delays");
            var slow=new Fake{DelayMs=2300,Available=1};
            var sw=System.Diagnostics.Stopwatch.StartNew();
            Assert(slow.Lookup(q,q.Length)!=null && sw.ElapsedMilliseconds<2100 && slow.Google==1,"slow primary DNS does not stall secondary");
            byte[] truncated=Positive(q);truncated[2]|=2;
            Assert(!Resolver.Match(q,q.Length,truncated),"incomplete resolver replies rejected");
            var rand=new Random(234);
            for(int i=0;i<5000;i++) {
                var random=new byte[rand.Next(300)];rand.NextBytes(random);
                Resolver.Question(random);
                if(random.Length>=6) {random[0]=22;random[1]=3;random[5]=1;}
                var p=Packet.Parse(Frame(false,443,random));
                if(p!=null) p.Segments(true);
            }
            Assert(true,"5000 local malformed test inputs");
        }
        [STAThread] static int Main(string[] args) {
            try {
                Run();
                string old="# old\r\n1.1.1.1 tr.rbxcdn.com # AstraRbx-v1\r\n127.0.0.1 localhost\r\n";
                Assert(Previous.Clean(old)=="# old\r\n127.0.0.1 localhost\r\n","remove only old managed line");
                if(args.Contains("--icon"))Art.IconFile("src/vibeport.ico");
                System.Windows.Forms.Application.EnableVisualStyles();
                using(var app=new MainWindow(true)){
                    bool preview=args.Contains("--preview");
                    var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
                    var at=typeof(MainWindow).GetMethod("At",flags);
                    var act=typeof(MainWindow).GetMethod("Act",flags);
                    var values=(bool[])typeof(MainWindow).GetField("opts",flags).GetValue(app);
                    Func<int,int,int> target=(x,y)=>(int)at.Invoke(app,new object[]{new System.Drawing.Point(x,y)});
                    if(args.Contains("--motion"))Film.Save(app,"tests/preview.gif");
                    var lights=(float[])typeof(MainWindow).GetField("stones",flags).GetValue(app);
                    using(var bmp=app.MotionSample(.68,1))Assert(lights.Sum()==0 && target(450,534)==4,"hover retains connect action");
                    using(var bmp=app.MotionSample(2.5,1)){
                        if(preview)bmp.Save("tests/joining.png",System.Drawing.Imaging.ImageFormat.Png);
                        Assert(lights.Sum()==4 && target(450,634)!=7 && target(450,534)==4,"connecting shows four verified lights and prevents duplicate checks");
                    }
                    using(var bmp=app.MotionSample(4.35,1)){
                        if(preview)bmp.Save("tests/success.png",System.Drawing.Imaging.ImageFormat.Png);
                        Assert(lights.Sum()==8 && target(450,634)==7,"verified state lights all stones and allows retest");
                    }
                    using(var bmp=app.MotionSample(5.4,1))Assert(lights.Sum()==8,"spark at zero radius finishes its cycle safely");
                    foreach(string state in new[]{"home","active","settings"}){
                        using(var bmp=app.Preview(state,1)){
                            if(preview)bmp.Save("tests/"+state+".png",System.Drawing.Imaging.ImageFormat.Png);
                            if(state!="settings"){
                                int left=900,right=0,top=682,bottom=0;
                                for(int y=510;y<553;y++)for(int x=350;x<550;x++){
                                    int v=bmp.GetPixel(x,y).R;
                                    if(state=="home"?v>110:v<150)continue;
                                    left=Math.Min(left,x);right=Math.Max(right,x);
                                    top=Math.Min(top,y);bottom=Math.Max(bottom,y);
                                }
                                Assert(left<right && Math.Abs((left+right)/2.0-450)<=2 &&
                                    Math.Abs((top+bottom)/2.0-531)<=2,"centered action label "+state);
                            }
                        }
                        if(state=="home")Assert(target(450,534)==4 && target(524,35)==1,"main button and settings hit areas");
                        if(state=="active")Assert(target(450,634)==7,"connection retest hit area");
                    }
                    Assert(target(90,185)==10 && target(714,186)==14,"network and login switches");
                    Assert(target(124,635)==9,"privacy and language entry");
                    Action<int> option=id=>act.Invoke(app,new object[]{id});
                    typeof(MainWindow).GetField("updating",flags).SetValue(app,true);
                    typeof(MainWindow).GetMethod("FinishUpdate",flags).Invoke(app,new object[]{new Version(2,9,21)});
                    var updateText=typeof(MainWindow).GetMethod("UpdateText",flags);
                    Assert(((string)updateText.Invoke(app,null)).Contains("2.9.21"),"notification shows release version rather than checking state");
                    typeof(MainWindow).GetField("latest",flags).SetValue(app,null);
                    var showNote=typeof(MainWindow).GetMethod("ShowNote",flags);
                    var note=typeof(MainWindow).GetField("maintenanceNote",flags);
                    var warning=typeof(MainWindow).GetField("warning",flags);
                    var timer=(System.Windows.Forms.Timer)typeof(MainWindow).GetField("noteTimer",flags).GetValue(app);
                    Action notify=()=>showNote.Invoke(app,new object[]{"Kaldırılması gereken eski bir kayıt yok.",false});
                    notify();
                    Assert(timer.Enabled && timer.Interval==3500 && (string)warning.GetValue(app)=="","maintenance has a separate short-lived notification");
                    using(var bmp=app.Preview("settings",1))if(preview)bmp.Save("tests/maintenance.png",System.Drawing.Imaging.ImageFormat.Png);
                    if(args.Contains("--timing")){
                        var elapsed=System.Diagnostics.Stopwatch.StartNew();
                        while(timer.Enabled && elapsed.ElapsedMilliseconds<5000){
                            System.Windows.Forms.Application.DoEvents();
                            System.Threading.Thread.Sleep(15);
                        }
                        Assert(!timer.Enabled && (string)note.GetValue(app)=="","notification expires without a connection");
                    }
                    warning.SetValue(app,"TLS");
                    option(9);option(20);option(20);option(9);
                    Assert((string)warning.GetValue(app)=="TLS","changing preferences preserves real connection errors");
                    notify();option(0);
                    Assert(!timer.Enabled && (string)note.GetValue(app)=="" && (string)warning.GetValue(app)=="TLS","leaving settings clears only the maintenance notice");
                    warning.SetValue(app,"");
                    using(var bmp=app.Preview("settings",1)){}
                    option(9);
                    using(var bmp=app.Preview("settings",1))if(preview)bmp.Save("tests/options.png");
                    Assert(target(725,200)==18 && target(720,295)==19 && target(720,402)==20 && target(759,495)==21,
                        "language, diagnostics, startup check and manual check controls");
                    foreach(string field in new[]{"english","diagnostics","autoUpdate"}){
                        var setting=typeof(MainWindow).GetField(field,flags);
                        Assert(!(bool)setting.GetValue(app),"default off "+field);
                        option(field=="english"?18:field=="diagnostics"?19:20);
                        Assert((bool)setting.GetValue(app),"preview toggles "+field);
                    }
                    using(var bmp=app.Preview("settings",1))if(preview)bmp.Save("tests/options-en.png");
                    option(9);
                    using(var window=app.TargetWindow())Assert(window.Text=="Domain check","English domain dialog");
                    foreach(string state in new[]{"active","settings"})using(var bmp=app.Preview(state,1))if(preview)bmp.Save("tests/"+state+"-en.png");
                    option(18);option(19);option(20);
                    Assert(Updates.Configured && !Updates.ValidRepo("repo/../path") && !Updates.ValidRepo("user/app?token=x"),"fixed repository path");
                    var muted=new Diag{Enabled=false};
                    muted.Record(0,Transport.Default,35,"TLS");
                    Assert(!muted.Report(new Counters(),0,0,0,0,0).Contains("test=1 "),"disabled diagnostics do not collect probe details");
                    Func<string,Version> parse=body=>Updates.Parse(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(body)));
                    const string release="{\"tag_name\":\"v2.9.21\",\"draft\":false,\"prerelease\":false}";
                    Func<string,Version> tagVersion=tag=>parse(release.Replace("v2.9.21",tag));
                    Assert(tagVersion("v2.7.2.3")>tagVersion("2.7.2.2"),"four-part update");
                    Assert(tagVersion("2.7.2")==tagVersion("v2.7.2.0"),"legacy tag with zero revision");
                    Assert(tagVersion("V2.7.2.10")>tagVersion("2.7.2.9"),"numeric revision order");
                    Assert(tagVersion("v"+Updates.Current)==Updates.Current && Updates.Current==new Version(2,9,20,0),"installed revision");
                    Assert(parse(release)>Updates.Current && tagVersion("2.7.2.3")<Updates.Current,"minor update and older revision");
                    foreach(string bad in new[]{release.Replace("v2.9.21","v2.7.2.4.5"),release.Replace("v2.9.21","v2.7.2.4-beta"),release.Replace("false","true"),release.Replace("v2.9.21","../test"),release.Replace("v2.9.21","v2.9.21-beta")}){
                        bool rejected=false;try{parse(bad);}catch(InvalidDataException){rejected=true;}
                        Assert(rejected,"ignore unsafe or unstable tag");
                    }
                    using(var bmp=app.Preview("settings",1)){}
                    using(var window=app.TargetWindow()){
                        using(var bmp=new System.Drawing.Bitmap(window.Width,window.Height)){
                            window.DrawToBitmap(bmp,window.ClientRectangle);
                            // The form stays hidden, so render child HWNDs individually.
                            foreach(System.Windows.Forms.Control control in window.Controls)control.DrawToBitmap(bmp,control.Bounds);
                            if(preview)bmp.Save("tests/address.png",System.Drawing.Imaging.ImageFormat.Png);
                        }
                        Assert(window.AcceptButton!=null && window.CancelButton!=null &&
                            window.Controls.OfType<System.Windows.Forms.TextBox>().Single().Text==Health.DefaultHost,
                            "address dialog keeps keyboard actions and test address");
                    }
                    for(int i=0;i<8;i++) {
                        bool before=values[i];
                        act.Invoke(app,new object[]{10+i});
                        if(before==values[i])throw new Exception("toggle failed");
                        act.Invoke(app,new object[]{10+i});
                    }
                    Assert(!values[4] && values[5],"settings round trip without system writes");
                    using(var bmp=app.Still("settings",1,1.2,0,16,0)){
                        if(preview)bmp.Save("tests/hover.png",System.Drawing.Imaging.ImageFormat.Png);
                        Assert(target(824,359)==16,"motion toggle remains clickable during hover");
                    }
                    using(var bmp=app.Preview("settings",1.5f))if(preview)bmp.Save("tests/large.png",System.Drawing.Imaging.ImageFormat.Png);
                    Assert(target(1200,304)==14 && target(1071,816)==5,"150 percent DPI controls");
                    var failures=new ServiceCheck();
                    for(int i=0;i<failures.Results.Length;i++)failures.Results[i]=i<6?"OK":i==6?"süre":"WS-bağlantı";
                    var report=new Health{Dns=true,Secure=true,Millis=45};
                    report.Include(failures);
                    typeof(MainWindow).GetField("services",flags).SetValue(app,failures);
                    typeof(MainWindow).GetField("report",flags).SetValue(app,report);
                    using(var bmp=app.Preview("active",1))if(preview)bmp.Save("tests/failed.png",System.Drawing.Imaging.ImageFormat.Png);
                    Assert(target(450,634)==7 && target(450,534)==4,"failed service check retains retry and stop controls");
                    for(int i=0;i<8;i++)failures.Results[i]=i<2?"TLS-35·v4":"OK";
                    report=new Health{Dns=true,Secure=true,Millis=45};
                    report.Include(failures);
                    typeof(MainWindow).GetField("report",flags).SetValue(app,report);
                    typeof(MainWindow).GetField("checkFailures",flags).SetValue(app,1);
                    typeof(MainWindow).GetField("refresh",flags).SetValue(app,3);
                    using(var bmp=app.Preview("active",1))if(preview)bmp.Save("tests/retry.png",System.Drawing.Imaging.ImageFormat.Png);
                    Assert(lights.Sum()==6 && lights[0]==0 && lights[1]==0,"retry highlights only verified services");
                    Assert((bool)typeof(MainWindow).GetProperty("QuickRetry",flags).GetValue(app,null) &&
                        target(450,534)==4,"partial failure countdown keeps stop available");
                    for(int i=0;i<8;i++)failures.Results[i]="OK";
                    report=new Health{Dns=true,Secure=true,Millis=45};
                    report.Include(failures);
                    typeof(MainWindow).GetField("report",flags).SetValue(app,report);
                    values[3]=true;
                    using(var bmp=app.Preview("active",1))if(preview)bmp.Save("tests/tcp.png",System.Drawing.Imaging.ImageFormat.Png);
                    Assert(!(bool)typeof(MainWindow).GetProperty("QuickRetry",flags).GetValue(app,null) &&
                        ((string[])typeof(MainWindow).GetField("keys",System.Reflection.BindingFlags.Static|
                          System.Reflection.BindingFlags.NonPublic).GetValue(null))[3]=="Quic",
                        "8/8 clears retry state and TCP preference retains its existing key");
                }
                return 0;
            } catch(Exception ex) {Console.Error.WriteLine(ex);return 1;}
        }
    }
}
