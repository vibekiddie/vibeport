using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using System.Threading;

namespace Vibeport {
    internal static class Native {
        const string Lib="WinDivert.dll";
        [DllImport(Lib,SetLastError=true)] internal static extern IntPtr WinDivertOpen(string filter,int layer,short priority,ulong flags);
        [DllImport(Lib,SetLastError=true)] internal static extern bool WinDivertRecv(IntPtr h,[Out] byte[] p,uint max,out uint length,[Out] byte[] addr);
        [DllImport(Lib,SetLastError=true)] internal static extern bool WinDivertSend(IntPtr h,byte[] p,uint n,out uint sent,byte[] addr);
        [DllImport(Lib)] internal static extern bool WinDivertShutdown(IntPtr h,int how);
        [DllImport(Lib)] internal static extern bool WinDivertClose(IntPtr h);
        [DllImport(Lib)] internal static extern bool WinDivertHelperCalcChecksums([In,Out]byte[] b,uint size,[In,Out]byte[] addr,ulong flags);
        [DllImport(Lib)] static extern bool WinDivertHelperCompileFilter(string filter,int layer,IntPtr obj,uint size,out IntPtr error,out uint pos);
        [DllImport(Lib)] internal static extern bool WinDivertHelperEvalFilter(string filter,byte[] packet,uint length,byte[] address);
        [DllImport("dnsapi.dll")] internal static extern bool DnsFlushResolverCache();
        [DllImport("kernel32.dll",SetLastError=true)] static extern bool SetDefaultDllDirectories(uint flags);
        internal static void Validate(string dir) {
            if(!SetDefaultDllDirectories(0xa00)) throw new Win32Exception();
            Hash(dir,"WinDivert.dll","6110BFA44667405179C3E15E12AF1B62037E447ED59B054B19042032995E6C7E");
            Hash(dir,"WinDivert64.sys","E69B5BA3F0CD6CFB2983E442636E7F0B342B61B15264B0328317D4559C82CF50");
        }
        static void Hash(string dir,string file,string expected) {
            string path=Path.Combine(dir,file);
            if(!File.Exists(path)) throw new IOException(file+" bulunamadı. Klasörü birlikte taşı.");
            using(var stream=File.OpenRead(path))
            using(var sha=SHA256.Create())
                if(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","")!=expected)
                    throw new IOException(file+" bütünlük kontrolünden geçmedi.");
        }
        internal static void ValidateFilter(string filter) {
            IntPtr error; uint pos;
            if(!WinDivertHelperCompileFilter(filter,0,IntPtr.Zero,0,out error,out pos))
                throw new IOException("Filtre "+pos+" · "+Marshal.PtrToStringAnsi(error));
        }
    }

    internal sealed partial class Engine : IDisposable {
        const string Tcp="((tcp.DstPort == 443 and tcp.Payload[0] == 22 and tcp.Payload[1] == 3 and tcp.Payload[5] == 1) or (tcp.DstPort == 80 and tcp.PayloadLength >= 6 and tcp.Payload[0] >= 65 and tcp.Payload[0] <= 90))";
        const string Dns="(udp.DstPort == 53 and udp.PayloadLength >= 17 and udp.PayloadLength <= 4096)";
        internal static string Filter(bool dns) { return "outbound and !loopback and !impostor and ("+Tcp+(dns?" or "+Dns:"")+")"; }
        // Restrict optional HTTP/3 fallback to QUIC v1 Initial datagrams, never game UDP port ranges.
        internal const string Quic="outbound and !loopback and !impostor and udp.DstPort == 443 and udp.PayloadLength >= 1200 and udp.Payload[0] >= 192 and udp.Payload[0] < 208 and udp.Payload32[1b] == 1";
        internal readonly Resolver Resolver=new Resolver();
        internal readonly Routes Routes=new Routes();
        internal readonly Counters Counts=new Counters();
        internal int Joined=0;
        readonly object guard=new object();
        internal volatile bool Extra;
        internal volatile bool Compatibility;
        IntPtr handle,quic;
        internal bool TcpPreference {get{lock(guard)return quic!=IntPtr.Zero;}}
        internal int CheckNumber;
        Thread worker;
        volatile bool stopping;
        internal volatile string Fault;
        internal int Connections, Pending, SendFailures, Errors;
        internal volatile string LastError;
        // Only the exception type is kept: no hostname, address or packet data.
        void Note(Exception e) { LastError=e.GetType().Name; Interlocked.Increment(ref Errors); }
        internal static void Prepare() {
            Native.Validate(AppDomain.CurrentDomain.BaseDirectory);
            Native.ValidateFilter(Filter(true)); Native.ValidateFilter(Filter(false)); Native.ValidateFilter(Quic);
        }
        static IntPtr Open(string filter,ulong flags) {
            IntPtr h=Native.WinDivertOpen(filter,0,100,flags);
            if(h==IntPtr.Zero || h==new IntPtr(-1)) {
                int error=Marshal.GetLastWin32Error();
                throw new IOException("WinDivert ("+error+") "+new Win32Exception(error).Message);
            }
            return h;
        }
        internal readonly ServiceLink Link;
        internal Engine(bool split,bool dns,bool blockQuic,bool compatibility) {
            Resolver.ActiveRoutes=Routes;
            Extra=split;
            Compatibility=compatibility;
            if(ServiceHost.ClientMode){Link=new ServiceLink(this,split,dns,blockQuic,compatibility);return;}
            Prepare();
            try {
                handle=Open(Filter(dns),0);
                if(blockQuic) quic=Open(Quic,2);
                worker=new Thread(Receive){IsBackground=true,Name="vibeport"};
                worker.Start();
            } catch { CloseHandles(); throw; }
        }
        bool Send(byte[] data,byte[] address,bool changed) {
            lock(guard) {
                if(handle==IntPtr.Zero) return false;
                uint n=(uint)data.Length,sent;
                if(changed && !Native.WinDivertHelperCalcChecksums(data,n,address,0)) return false;
                if(Native.WinDivertSend(handle,data,n,out sent,address) && sent==n) return true;
                Interlocked.Increment(ref SendFailures);
                return false;
            }
        }
        internal static byte[] Incoming(byte[] address) {
            byte[] copy=(byte[])address.Clone();
            copy[10]=(byte)(copy[10]&0x1d); // clear outbound and checksum flags, retain IPv6
            return copy;
        }
        void Resolve(Packet packet,byte[] address,byte[] q,int end) {
            bool sent=false;
            try {
                if(!stopping) {
                    int epoch=Volatile.Read(ref generation);
                    byte[] reply=Resolver.Lookup(q,end);
                    if(reply!=null){
                        try{FollowDns(q,end,reply,epoch);}catch(Exception ex){Note(ex);}
                        sent=Send(packet.Answer(reply),Incoming(address),true);
                    }
                }
            } catch(Exception e) { Note(e); }
            finally {
                if(!sent) { Interlocked.Increment(ref Resolver.Fallback); Send(packet.Data,address,false); }
                Interlocked.Decrement(ref Pending);
            }
        }
        internal static int Index(int step,int count,bool compatibility) {
            return compatibility?count-step-1:step;
        }
        bool Handle(byte[] data,byte[] address) {
            Packet packet=Packet.Parse(data);
            if(packet==null || stopping) return false;
            if(packet.Dns) {
                byte[] q=data.Skip(packet.Body).ToArray();
                int end=Resolver.Question(q);
                if(end==0) return false;
                if(Interlocked.Increment(ref Pending)<=48 &&
                    ThreadPool.QueueUserWorkItem(_=>Resolve(packet,address,q,end))) return true;
                Interlocked.Decrement(ref Pending);
                Interlocked.Increment(ref Resolver.Fallback);
                return false;
            }
            return HandleTcp(packet,address,0);
        }
        internal static bool SendDecoy(Packet packet,Transport mode,int hops,byte[] address,
            Func<byte[],byte[],bool> output,Counters counts){
            if(mode<Transport.Fake || (mode==Transport.Auto && hops<=0))return false;
            bool sent=false;
            for(int i=0;i<(mode==Transport.Wrong?2:1);i++){
                byte[] b=mode==Transport.Fake?packet.Decoy():packet.Decoy(
                    mode==Transport.Wrong?0:mode==Transport.Auto?hops:3,i==1);
                if(b==null)return false;
                var a=(byte[])address.Clone();
                if(!Native.WinDivertHelperCalcChecksums(b,(uint)b.Length,a,0))continue;
                if(mode==Transport.Wrong && i==0){
                    int at=packet.Transport+16;
                    Packet.Word(b,at,Packet.Word(b,at)-1);
                }
                if(output(b,a)){counts.Decoy(mode);sent=true;}
            }
            return sent;
        }
        bool HandleTcp(Packet packet,byte[] address,int hops){
            var route=Routes.ForPacket(packet);
            Counts.Capture(route);
            if(route==Transport.Auto && hops==0)Interlocked.Increment(ref Counts.Unmeasured);
            if(route==Transport.Normal)return false;
            if(route>=Transport.Fake3){
                SendDecoy(packet,route,hops,address,(b,a)=>Send(b,a,false),Counts);
                // The receive loop forwards the original unmodified packet(s).
                if(route==Transport.DecoyOnly)return false;
            }
            byte[][] parts=packet.Segments(route==Transport.Default?Extra:route<Transport.Fake3 && route!=Transport.Simple);
            if(parts==null) return false;
            // Keep the receive loop non-blocking under simultaneous connection bursts.
            // Segments only carry the original stream bytes.
            bool alternate=(route==Transport.Default?Compatibility:route==Transport.Compatible||route>=Transport.Fake)
                && Packet.Word(packet.Data,packet.Transport+2)==443 && (route>=Transport.Fake3 || packet.Data.Length<=4096);
            if(route==Transport.Fake) {
                SendDecoy(packet,route,0,address,(b,a)=>Send(b,a,false),Counts);
            }
            for(int i=0;i<parts.Length;i++){
                if(!Send(parts[Index(i,parts.Length,alternate)],(byte[])address.Clone(),true))return false;
            }
            Interlocked.Increment(ref Connections);
            return true;
        }
        void Receive() {
            try {
                byte[] buffer=new byte[65575];
                while(true) {
                    uint count;
                    var address=new byte[80];
                    if(!Native.WinDivertRecv(handle,buffer,(uint)buffer.Length,out count,address)) {
                        int error=Marshal.GetLastWin32Error();
                        if(!stopping) throw new Win32Exception(error);
                        return;
                    }
                    byte[] data=new byte[count];
                    Buffer.BlockCopy(buffer,0,data,0,(int)count);
                    bool handled=false;
                    try {handled=Handle(data,address);} catch(Exception e) { Note(e); }
                    if(!handled) Send(data,address,false);
                }
            } catch(Exception e) { if(!stopping) Fault=e.Message; }
            finally { CloseHandles(); }
        }
        void CloseHandles() {
            lock(guard) {
                if(quic!=IntPtr.Zero) {Native.WinDivertClose(quic); quic=IntPtr.Zero;}
                if(handle!=IntPtr.Zero) {Native.WinDivertClose(handle); handle=IntPtr.Zero;}
            }
        }
        public void Dispose() {
            if(Link!=null){Link.Dispose();return;}
            stopping=true;
            CloseTargets();
            lock(guard) { if(handle!=IntPtr.Zero) Native.WinDivertShutdown(handle,1); }
            if(worker!=null) worker.Join(800);
            CloseHandles();
            ThreadPool.QueueUserWorkItem(_=>Resolver.ResetConnections());
        }
    }
}
