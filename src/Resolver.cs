using System;
using System.Net;
using System.Text;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Concurrent;

namespace Vibeport {
    internal class Resolver {
        static readonly string[] Local={".local",".localhost",".internal",".home",".lan",".arpa",".test",".invalid",".corp",".localdomain",".intranet"};
        static readonly string[] Servers={"1.1.1.1","8.8.8.8"};
        static readonly string[] Names={"cloudflare-dns.com","dns.google"};
        internal int Primary, Cloudflare, Google, Fallback;
        internal Routes ActiveRoutes;
        readonly int[] preferred=new int[Routes.Targets.Length];
        internal int ForTarget(int i){return Volatile.Read(ref preferred[i]);}
        internal void TryAlternate(int i){Interlocked.Exchange(ref preferred[i],1-ForTarget(i));}
        int extraRequests;
        // Share only live, identical lookups. No answer is retained after completion.
        readonly ConcurrentDictionary<string,Lazy<byte[]>> live=new ConcurrentDictionary<string,Lazy<byte[]>>();
        readonly string group="vibeport-"+Guid.NewGuid().ToString("N");
        internal void ResetConnections(){
            live.Clear();
            foreach(var ip in Servers)try{
                ServicePointManager.FindServicePoint(new Uri("https://"+ip+"/dns-query"),null).CloseConnectionGroup(group);
            }catch{}
        }
        internal static int Question(byte[] q) {
            if(q==null || q.Length<17 || q.Length>4096 || (q[2]&0xfa)!=0 || Packet.Word(q,4)!=1 ||
               Packet.Word(q,6)!=0 || Packet.Word(q,8)!=0 || Packet.Word(q,10)>1) return 0;
            int p=12;
            var name=new StringBuilder();
            while(p<q.Length && q[p]>0) {
                int count=q[p++];
                if(count>63 || p+count>q.Length || p+count>266) return 0;
                if(name.Length!=0) name.Append('.');
                for(int k=0;k<count;k++) {
                    char c=(char)q[p++];
                    if(!((c>='a'&&c<='z') || (c>='A'&&c<='Z') || (c>='0'&&c<='9') || c=='-')) return 0;
                    name.Append(c);
                }
            }
            string n=name.ToString().ToLowerInvariant();
            if(!n.Contains(".") || Local.Any(x=>n.EndsWith(x,StringComparison.Ordinal)) || p+5>q.Length) return 0;
            int type=Packet.Word(q,p+1);
            if((type!=1 && type!=28 && type!=65) || Packet.Word(q,p+3)!=1) return 0;
            int end=p+5;
            if(q[11]==0) return end==q.Length?end:0;
            // Only a single EDNS OPT without private options is sent to the public resolvers.
            return end+11==q.Length && q[end]==0 && Packet.Word(q,end+1)==41 && Packet.Word(q,end+9)==0 ? end:0;
        }
        internal static bool Match(byte[] q,int end,byte[] r) {
            if(q==null || end<17 || end>q.Length || r==null || r.Length<end || (r[2]&0xfa)!=0x80 || Packet.Word(r,4)!=1 ||
               Packet.Word(q,0)!=Packet.Word(r,0)) return false;
            for(int i=12;i<end;i++){
                if(q[i]==r[i])continue;
                if(i>=end-4 || (q[i]|32)<97 || (q[i]|32)>122 || (q[i]|32)!=(r[i]|32))return false;
            }
            return true;
        }
        static int NextName(byte[] r,int p) {
            while(p<r.Length) {
                int n=r[p++];
                if(n==0) return p;
                if((n&0xc0)==0xc0) return p+1;
                if(n>63) return r.Length;
                p+=n;
            }
            return r.Length;
        }
        // Read only A/AAAA answers from the already matched DNS response, never additional records.
        internal static IPAddress[] AnswerAddresses(byte[] query,int end,byte[] reply){
            if(query==null || !Match(query,end,reply) || (reply[3]&15)!=0)return new IPAddress[0];
            int type=Packet.Word(query,end-4),pos=end;
            if(type!=1 && type!=28)return new IPAddress[0];
            var found=new System.Collections.Generic.List<IPAddress>();
            int size=type==1?4:16;
            for(int i=0;i<Packet.Word(reply,6) && found.Count<8;i++){
                pos=NextName(reply,pos);
                if(pos+10>reply.Length)return new IPAddress[0];
                int bytes=Packet.Word(reply,pos+8);
                if(pos+10+bytes>reply.Length)return new IPAddress[0];
                if(Packet.Word(reply,pos)==type && Packet.Word(reply,pos+2)==1 && bytes==size){
                    var data=new byte[size];
                    Buffer.BlockCopy(reply,pos+10,data,0,size);
                    var address=new IPAddress(data);
                    if(Engine.TargetWatch.Public(address))found.Add(address);
                }
                pos+=10+bytes;
            }
            return found.ToArray();
        }
        internal static bool HasRecord(byte[] reply,int end,int type) {
            if(reply==null || end<17 || end>reply.Length || (reply[3]&15)!=0)return false;
            int pos=end;
            for(int i=0;i<Packet.Word(reply,6);i++) {
                pos=NextName(reply,pos);
                if(pos+10>reply.Length) return false;
                int size=Packet.Word(reply,pos+8);
                if(pos+10+size>reply.Length) return false;
                if(Packet.Word(reply,pos)==type && Packet.Word(reply,pos+2)==1 &&
                    (type==1?size==4:type==28?size==16:size>=3)) return true;
                pos+=10+size;
            }
            return false;
        }
        internal virtual byte[] Fetch(int provider,byte[] q) {
            // Numeric connection targets avoid dependence on the resolver being serviced.
            var req=(HttpWebRequest)WebRequest.Create("https://"+Servers[provider]+"/dns-query");
            req.Proxy=null;
            req.ConnectionGroupName=group;
            req.Host=Names[provider];
            req.Method="POST";
            req.Accept=req.ContentType="application/dns-message";
            req.AllowAutoRedirect=false;
            req.ContentLength=q.Length;
            req.Timeout=1950;
            req.ReadWriteTimeout=1950;
            req.ServicePoint.Expect100Continue=false;
            req.ServicePoint.ConnectionLimit=36;
            req.ServicePoint.UseNagleAlgorithm=false;
            try {
                using(var body=req.GetRequestStream()) body.Write(q,0,q.Length);
                using(var res=(HttpWebResponse)req.GetResponse()) {
                    if(res.StatusCode!=HttpStatusCode.OK || !String.Equals(res.ContentType.Split(';')[0],"application/dns-message",StringComparison.OrdinalIgnoreCase)) return null;
                    using(var input=res.GetResponseStream())
                    using(var buffer=new MemoryStream()) {
                        byte[] block=new byte[2048];
                        int size;
                        while((size=input.Read(block,0,block.Length))>0) {
                            if(buffer.Length+size>65507) return null;
                            buffer.Write(block,0,size);
                        }
                        return buffer.ToArray();
                    }
                }
            } catch(WebException ex) {
                if(ex.Response!=null) ex.Response.Close();
                return null;
            }
        }
        byte[] SafeFetch(int server,byte[] q) {
            try{return Fetch(server,q);}catch{return null;}
        }
        internal byte[] Lookup(byte[] q,int end) {
            if(q==null || end<17 || end>q.Length || Question(q)!=end) return null;
            string key=Convert.ToBase64String(q,2,q.Length-2);
            var job=new Lazy<byte[]>(()=>QueryProviders(q,end),LazyThreadSafetyMode.ExecutionAndPublication);
            var work=live.GetOrAdd(key,job);
            try{
                var result=work.Value;
                if(result==null)return null;
                var copy=(byte[])result.Clone();
                Buffer.BlockCopy(q,0,copy,0,2);
                Buffer.BlockCopy(q,12,copy,12,end-12);
                return copy;
            } finally{
                if(work==job)((System.Collections.Generic.ICollection<System.Collections.Generic.KeyValuePair<string,Lazy<byte[]>>>)live)
                    .Remove(new System.Collections.Generic.KeyValuePair<string,Lazy<byte[]>>(key,job));
            }
        }
        byte[] QueryProviders(byte[] q,int end){
            int target=Routes.TargetForDns(q,end);
            int family=target<0?Routes.AliasForDns(q,end):-1;
            bool inherit=family>=0 && ActiveRoutes!=null && ActiveRoutes.Verified(family)!=Transport.Default;
            int pref=target>=0?ForTarget(target):inherit?ForTarget(family):Volatile.Read(ref Primary), type=Packet.Word(q,end-4);
            int initial=pref;
            byte[] backup=null;
            int selected=-1;
            // Allow the second resolver to answer before a stalled connection times out.
            var attempts=new Task<byte[]>[2];
            attempts[pref]=Task.Run(()=>SafeFetch(initial,q));
            if(!attempts[pref].Wait(650)) {
                if(Interlocked.Increment(ref extraRequests)<=16) {
                    int other=1-pref;
                    attempts[other]=Task.Run(()=>{try{return SafeFetch(other,q);}finally{Interlocked.Decrement(ref extraRequests);}});
                    if(Task.WaitAny(attempts,2050)==other)pref=other;
                }else Interlocked.Decrement(ref extraRequests);
            }
            for(int i=0;i<2;i++) {
                int server=(pref+i)%2;
                var attempt=attempts[server];
                byte[] r=attempt==null?SafeFetch(server,q):attempt.Wait(2200)?attempt.Result:null;
                if(!Match(q,end,r)) continue;
                int status=r[3]&15;
                if(status!=0 && status!=3) continue;
                if(status==0 && HasRecord(r,end,type)) {
                    backup=r; selected=server;
                    if(target<0 && !inherit)Interlocked.CompareExchange(ref Primary,server,initial);
                    else if(target>=0 && type==1)Interlocked.CompareExchange(ref preferred[target],server,initial);
                    break;
                }
                if(backup==null || (backup[3]&15)==3) { backup=r; selected=server; }
                // IPv6 and HTTPS records are frequently absent. Recheck missing IPv4 answers.
                if(type!=1 && status==0) break;
            }
            if(backup==null) return null;
            if(selected==0) Interlocked.Increment(ref Cloudflare); else Interlocked.Increment(ref Google);
            int max=q[11]==1?Math.Max(512,Packet.Word(q,end+3)):512;
            if(backup.Length>Math.Min(1232,max)) {
                // Respect the advertised UDP limit. Let Windows retry via TCP.
                var small=backup.Take(end).ToArray();
                small[2]|=2;
                Array.Clear(small,6,6);
                return small;
            }
            return backup;
        }
        internal static byte[] ProbeQuery(string host=Health.DefaultHost) {
            using(var data=new MemoryStream()) {
                byte[] header={0x46,0x20,1,0,0,1,0,0,0,0,0,0};
                data.Write(header,0,header.Length);
                foreach(string label in host.Split('.')) {
                    byte[] bytes=Encoding.ASCII.GetBytes(label);
                    data.WriteByte((byte)bytes.Length); data.Write(bytes,0,bytes.Length);
                }
                data.Write(new byte[]{0,0,1,0,1},0,5);
                return data.ToArray();
            }
        }
        internal static bool CanProbe(string host){
            if(String.IsNullOrEmpty(host))return false;
            var q=ProbeQuery(host);
            return Question(q)==q.Length;
        }
        internal bool Probe(string host=Health.DefaultHost) {
            if(!CanProbe(host))return false;
            byte[] q=ProbeQuery(host),r=Lookup(q,q.Length);
            return r!=null && HasRecord(r,q.Length,1);
        }
    }
}
