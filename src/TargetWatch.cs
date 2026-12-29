using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace Vibeport {
    internal sealed partial class Engine {
        readonly object targetLock=new object();
        readonly List<TargetWatch> watches=new List<TargetWatch>();
        readonly HashSet<IPAddress> watched=new HashSet<IPAddress>();
        int generation,warming;
        internal const int WatchLimit=16;
        internal const int IdleMs=30000;
        internal static int IdleAge(int now,int then,bool pending){
            int age=unchecked(now-then);
            return pending || age<IdleMs?-1:age;
        }
        internal static string[] Related(int index){
            switch(index){
                case Routes.Client:return new[]{"clientsettings.roblox.com","auth.roblox.com","users.roblox.com","assetdelivery.roblox.com","setup.rbxcdn.com"};
                case Routes.Gateway:return new[]{"cdn.discordapp.com","media.discordapp.net"};
                case Routes.Updater:return new[]{"stable.dl2.discordapp.net"};
                case Routes.Socket:return new[]{"remote-auth-gateway.discord.gg"};
                default:return new string[0];
            }
        }
        void WatchAddresses(IEnumerable<IPAddress> addresses,int current,CancellationToken cancel){
            lock(targetLock){
                if(stopping || cancel.IsCancellationRequested || current!=generation)return;
                var requested=new HashSet<IPAddress>(addresses.Where(TargetWatch.Public));
                var hosts=requested.Where(a=>!watched.Contains(a)).Take(24).ToArray();
                if(hosts.Length==0)return;
                if(watches.Count>=WatchLimit){
                    // Never close a busy or pending group to make room for a new DNS answer.
                    int now=Environment.TickCount;
                    var idle=watches.Where(w=>!w.Hosts.Any(requested.Contains))
                        .Select(w=>new{watch=w,age=w.Age(now)}).Where(x=>x.age>=0)
                        .OrderByDescending(x=>x.age).FirstOrDefault();
                    if(idle==null || !idle.watch.RetireIfIdle()){
                        Interlocked.Increment(ref Counts.Capacity);
                        return;
                    }
                    watches.Remove(idle.watch);
                    foreach(var a in idle.watch.Hosts)watched.Remove(a);
                    Interlocked.Increment(ref Counts.Released);
                }
                var watch=new TargetWatch(this,hosts);
                watches.Add(watch);
                foreach(var a in hosts)watched.Add(a);
            }
        }
        void FollowDns(byte[] q,int end,byte[] reply,int current){
            if(stopping || Volatile.Read(ref warming)>0)return;
            int index=Routes.TargetForDns(q,end);
            if(index<0)index=Routes.AliasForDns(q,end);
            if(index<0 || Routes.Verified(index)!=Transport.Auto)return;
            var addresses=Resolver.AnswerAddresses(q,end,reply);
            if(addresses.Length>0)WatchAddresses(addresses,current,CancellationToken.None);
        }
        static async System.Threading.Tasks.Task<IPAddress[]> ResolveHost(string name){
            try{return await System.Net.Dns.GetHostAddressesAsync(name).ConfigureAwait(false);}
            catch{return new IPAddress[0];}
        }
        internal void PrepareTarget(int index,CancellationToken cancel){
            int current=Volatile.Read(ref generation);
            try{
                var lookup=ResolveHost(Routes.Targets[index].Host);
                if(lookup.Wait(1500,cancel))WatchAddresses(lookup.Result,current,cancel);
            }catch(OperationCanceledException){throw;}
            catch(Exception ex){Note(ex);}
        }
        internal void PrepareDesktop(CancellationToken token){
            int current=Volatile.Read(ref generation);
            Interlocked.Increment(ref warming);
            try{
                var jobs=Enumerable.Range(0,Routes.Targets.Length).Where(i=>Routes.Verified(i)==Transport.Auto)
                    .SelectMany(Related).Distinct().Select(ResolveHost).ToArray();
                if(jobs.Length==0)return;
                System.Threading.Tasks.Task.WaitAll(jobs,1200,token);
                var ready=jobs.Where(j=>j.Status==System.Threading.Tasks.TaskStatus.RanToCompletion);
                var addresses=ready.SelectMany(j=>j.Result).Distinct().ToArray();
                for(int i=0;i<addresses.Length;i+=24)WatchAddresses(addresses.Skip(i).Take(24),current,token);
            }catch(OperationCanceledException){throw;}
            catch(Exception ex){Note(ex);}
            finally{Interlocked.Decrement(ref warming);}
        }
        internal void CloseTargets(){
            lock(targetLock){
                Interlocked.Increment(ref generation);
                foreach(var w in watches)w.Dispose();
                watches.Clear();watched.Clear();
            }
        }
        internal sealed class TargetWatch:IDisposable {
            readonly Engine engine;
            internal readonly IPAddress[] Hosts;
            int lastUse=Environment.TickCount;
            internal int Age(int now){
                lock(gate)return IdleAge(now,Volatile.Read(ref lastUse),closed || waiting.Count!=0);
            }
            internal bool RetireIfIdle(){
                lock(gate){
                    if(closed || IdleAge(Environment.TickCount,Volatile.Read(ref lastUse),waiting.Count!=0)<0)return false;
                    closed=true;
                }
                Dispose();
                return true;
            }
            readonly object gate=new object();
            readonly Dictionary<string,First> waiting=new Dictionary<string,First>();
            readonly Dictionary<string,int> distances=new Dictionary<string,int>();
            volatile bool closed;
            IntPtr data,samples;
            Thread rx,sampler;
            Timer expiry;
            sealed class First {internal Packet Packet;internal byte[] Address;internal int At;}
            internal static bool Public(IPAddress a){
                var b=a.GetAddressBytes();
                if(b.Length==16)return (b[0]&0xe0)==0x20;
                int x=b[0],y=b[1];
                return !(x==10 || x==127 || x==0 || x>=224 || (x==192&&y==168) ||
                    (x==172&&y>=16&&y<=31) || (x==169&&y==254) || (x==100&&y>=64&&y<128));
            }
            internal static string Filter(IPAddress[] hosts,bool sample){
                string side=sample?"SrcAddr":"DstAddr";
                string ips=String.Join(" or ",hosts.Select(a=>(a.AddressFamily==AddressFamily.InterNetwork?"ip.":"ipv6.")+side+" == "+a));
                return (sample?"inbound and tcp.SrcPort == 443 and tcp.Syn and tcp.Ack":
                    "outbound and tcp.DstPort == 443 and tcp.PayloadLength > 0")+
                    " and !loopback and !impostor and ("+ips+")";
            }
            // Only the SYN/ACK is sampled. Never hold inbound packets.
            internal TargetWatch(Engine owner,IPAddress[] hosts){
                engine=owner;Hosts=hosts;
                try{
                    samples=Native.WinDivertOpen(Filter(hosts,true),0,101,1|4);
                    if(samples==new IntPtr(-1)){samples=IntPtr.Zero;throw new System.IO.IOException("Ağ ölçümü açılamadı.");}
                    data=Native.WinDivertOpen(Filter(hosts,false),0,101,0);
                    if(data==new IntPtr(-1)){data=IntPtr.Zero;throw new System.IO.IOException("Hedef denetimi açılamadı.");}
                    expiry=new Timer(Expire,null,Timeout.Infinite,Timeout.Infinite);
                    sampler=new Thread(()=>Loop(samples,true)){IsBackground=true};sampler.Start();
                    rx=new Thread(()=>Loop(data,false)){IsBackground=true};rx.Start();
                }catch{Dispose();throw;}
            }
            internal static int Estimate(int ttl){
                int hops=ttl>98 && ttl<128?128-ttl:ttl>34 && ttl<64?64-ttl:0;
                if(hops<3)return 0;
                return Math.Min(10,hops<8?hops-1-(3*hops/10):hops-4);
            }
            internal static string Flow(byte[] bytes,bool incoming){
                bool six=(bytes[0]>>4)==6;
                int p=six?40:20,n=six?16:4,start=six?8:12;
                if(bytes.Length<p+20 || (!six && bytes[0]!=0x45) || bytes[six?6:9]!=6)return null;
                return Convert.ToBase64String(bytes,start+(incoming?n:0),n)+"/"+
                    Convert.ToBase64String(bytes,start+(incoming?0:n),n)+"/"+Packet.Word(bytes,p+(incoming?2:0));
            }
            void Expire(object unused){
                lock(gate){
                    if(closed)return;
                    int now=Environment.TickCount;
                    foreach(var key in waiting.Where(kv=>unchecked(now-kv.Value.At)>=120).Select(kv=>kv.Key).ToArray()){
                        var item=waiting[key];waiting.Remove(key);
                        engine.Send(item.Packet.Data,item.Address,false);
                    }
                    if(waiting.Count==0)expiry.Change(Timeout.Infinite,Timeout.Infinite);
                }
            }
            void Sample(byte[] b){
                string key=Flow(b,true);
                if(key==null)return;
                lock(gate){
                    if(distances.Count>=256)distances.Clear();
                    distances[key]=Estimate(b[(b[0]>>4)==6?7:8]);
                }
            }
            bool Process(byte[] b,byte[] a){
                Packet p=Packet.Parse(b);
                if(p==null || closed || engine.stopping)return false;
                int hops=0;
                First head=null;
                lock(gate){
                    if(closed || (waiting.Count==0 && !p.HelloPrefix))return false;
                    string key=Flow(b,false);
                    if(key==null)return false;
                    if(waiting.TryGetValue(key,out head))waiting.Remove(key);
                    if(head==null && p.PartialHello && waiting.Count<64){
                        if(waiting.Count==0)expiry.Change(120,30);
                        waiting[key]=new First{Packet=p,Address=a,At=Environment.TickCount};
                        return true;
                    }
                    distances.TryGetValue(key,out hops);
                    distances.Remove(key);
                }
                if(head==null)return p.HelloPrefix && engine.HandleTcp(p,a,hops);
                bool sent=false;
                try{
                    var pair=head.Packet.Join(p);
                    if(pair==null)return false;
                    Interlocked.Increment(ref engine.Joined);
                    sent=engine.HandleTcp(pair,head.Address,hops);
                    return sent;
                }finally{if(!sent)engine.Send(head.Packet.Data,head.Address,false);}
            }
            void Loop(IntPtr handle,bool sample){
                var buffer=new byte[65575];var address=new byte[80];
                uint count;
                while(Native.WinDivertRecv(handle,buffer,(uint)buffer.Length,out count,address)){
                    Volatile.Write(ref lastUse,Environment.TickCount);
                    var b=new byte[count];Buffer.BlockCopy(buffer,0,b,0,b.Length);
                    bool handled=false;
                    try{
                        if(sample)Sample(b);
                        else handled=Process(b,(byte[])address.Clone());
                    }catch(Exception ex){engine.Note(ex);}
                    // Reinject through the normal network handle to avoid processing a second time.
                    if(!sample && !handled)engine.Send(b,address,false);
                }
                if(!closed && !engine.stopping)engine.Fault="Hedef denetimi durdu.";
            }
            public void Dispose(){
                closed=true;
                if(samples!=IntPtr.Zero)Native.WinDivertShutdown(samples,1);
                if(data!=IntPtr.Zero)Native.WinDivertShutdown(data,1);
                lock(gate){
                    if(expiry!=null)expiry.Dispose();
                    foreach(var item in waiting.Values)engine.Send(item.Packet.Data,item.Address,false);
                    waiting.Clear();distances.Clear();
                }
                if(rx!=null && rx.IsAlive)rx.Join(400);
                if(sampler!=null && sampler.IsAlive)sampler.Join(400);
                if(data!=IntPtr.Zero)Native.WinDivertClose(data);
                if(samples!=IntPtr.Zero)Native.WinDivertClose(samples);
            }
        }
    }
}
