using System;
using System.Linq;
using System.Text;
using System.IO;
using System.Collections.Generic;

namespace Vibeport {
    // Only process unfragmented packets with a complete, ordinary IP and transport header.
    internal sealed class Packet {
        internal byte[] Data;
        internal int Transport, Body;
        internal bool V6, Dns;
        internal static int Word(byte[] b,int n) { return (b[n]<<8)|b[n+1]; }
        internal static void Word(byte[] b,int n,int value) { b[n]=(byte)(value>>8); b[n+1]=(byte)value; }
        internal static uint Dword(byte[] b,int at){return ((uint)Word(b,at)<<16)|(uint)Word(b,at+2);}
        internal static void Dword(byte[] b,int at,uint value){Word(b,at,(int)(value>>16));Word(b,at+2,(int)value);}
        internal static Packet Parse(byte[] b) {
            if(b.Length<28) return null;
            bool v6=(b[0]>>4)==6;
            int t=v6?40:20;
            if(v6) {
                if(b.Length<48 || Word(b,4)+40!=b.Length) return null;
            } else if(b[0]!=0x45 || Word(b,2)!=b.Length || (Word(b,6)&0x3fff)!=0) return null;
            int proto=b[v6?6:9], port=Word(b,t+2);
            bool dns=proto==17 && port==53;
            int h;
            if(dns) {
                if(Word(b,t+4)!=b.Length-t) return null;
                h=t+8;
            } else {
                if(proto!=6 || (port!=443 && port!=80) || b.Length<t+20 || (b[t+13]&0x27)!=0) return null;
                h=t+(b[t+12]>>4)*4;
                if(h<t+20 || h>=b.Length) return null;
                // Leave LAN traffic to Windows.
                if(!v6) {
                    int x=b[16],y=b[17];
                    if(x==10 || x==127 || x==0 || x>=224 || (x==192&&y==168) || (x==172&&y>=16&&y<=31) ||
                        (x==169&&y==254) || (x==100&&y>=64&&y<128)) return null;
                } else if((b[24]&0xe0)!=0x20) return null;
            }
            return new Packet {Data=b,V6=v6,Transport=t,Body=h,Dns=dns};
        }
        void Size(byte[] b) { Word(b,V6?4:2,b.Length-(V6?40:0)); }
        internal byte[] Answer(byte[] response) {
            if(!Dns || response==null || response.Length>65507) throw new InvalidDataException();
            byte[] b=new byte[Body+response.Length];
            Buffer.BlockCopy(Data,0,b,0,Body);
            Buffer.BlockCopy(response,0,b,Body,response.Length);
            int src=V6?8:12,len=V6?16:4;
            Buffer.BlockCopy(Data,src,b,src+len,len);
            Buffer.BlockCopy(Data,src+len,b,src,len);
            Word(b,Transport,53);
            Word(b,Transport+2,Word(Data,Transport));
            Word(b,Transport+4,response.Length+8);
            b[V6?7:8]=64;
            Size(b);
            return b;
        }
        internal int NameStart(out int length) {
            length=0;
            if(Dns || Word(Data,Transport+2)!=443 || Data.Length<Body+6 || Data[Body]!=22 || Data[Body+1]!=3 || Data[Body+5]!=1)return -1;
            int p=Body+43, end=Data.Length;
            if(p>=end) return -1;
            p+=1+Data[p];
            if(p+2>end) return -1;
            p+=2+Word(Data,p);
            if(p>=end) return -1;
            p+=1+Data[p];
            if(p+2>end) return -1;
            end=Math.Min(end,p+2+Word(Data,p));
            p+=2;
            while(p+4<=end) {
                int type=Word(Data,p),size=Word(Data,p+2);
                p+=4;
                if(type==0 && size>=8 && p+5<=end && Data[p+2]==0) {
                    int n=Word(Data,p+3);
                    if(n>=3 && n<=253 && n+5<=size && p+5+n<=end) {
                        length=n;return p+5;
                    }
                }
                if(p+size>end) break;
                p+=size;
            }
            return -1;
        }
        int MidName(){
            int n;
            int offset=NameStart(out n);
            return offset<0?-1:LabelCenter(Data,offset,n);
        }
        // Use a consistent boundary across aliases with different length prefixes.
        // Inspect only label separators. Do not copy or log a requested hostname.
        internal static int LabelCenter(byte[] b,int offset,int length) {
            int last=offset+length-1;
            if(last>=offset && b[last]==46)last--;
            while(last>=offset && b[last]!=46)last--;
            int left=last-1;
            while(left>=offset && b[left]!=46)left--;
            int span=last-left-1;
            return span>=2 ? left+1+span/2 : offset+length/2;
        }
        internal bool HelloPrefix {
            get{
                int len=Data.Length-Body;
                return !Dns && Word(Data,Transport+2)==443 && len>0 &&
                    Data[Body]==22 && (len<2 || Data[Body+1]==3) && (len<6 || Data[Body+5]==1);
            }
        }
        internal bool PartialHello {
            get {
                if(!HelloPrefix)return false;
                if(Data.Length<Body+6)return true;
                int size=5+Word(Data,Body+3);
                return size>=48 && size<=16389 && Data.Length-Body<size;
            }
        }
        internal Packet Join(Packet tail){
            if(tail==null || !PartialHello || tail.Dns || V6!=tail.V6 ||
                Word(Data,Transport)!=Word(tail.Data,tail.Transport) ||
                Word(tail.Data,tail.Transport+2)!=443 ||
                unchecked(Dword(Data,Transport+4)+(uint)(Data.Length-Body))!=Dword(tail.Data,tail.Transport+4))return null;
            for(int i=V6?8:12;i<Transport;i++)if(Data[i]!=tail.Data[i])return null;
            int length=Data.Length+tail.Data.Length-tail.Body;
            if(length>65535 || length<Body+48)return null;
            var pair=new byte[length];
            Buffer.BlockCopy(Data,0,pair,0,Data.Length);
            Buffer.BlockCopy(tail.Data,tail.Body,pair,Data.Length,tail.Data.Length-tail.Body);
            pair[Transport+13]=(byte)((pair[Transport+13]&~8)|(tail.Data[tail.Transport+13]&8));
            Size(pair);
            int size=Word(pair,Body+3);
            if(pair[Body+1]!=3 || pair[Body+5]!=1 || size<43 || size>16384 || length<Body+5+size)return null;
            return Parse(pair);
        }
        // Retain the existing 2.4.1 profile unchanged.
        internal const int DecoyHops=5;
        internal byte[] Decoy() {
            int n,at=NameStart(out n);
            if(at<0) return null;
            var b=new byte[Math.Min(Data.Length,Body+1160)];
            Buffer.BlockCopy(Data,0,b,0,b.Length);
            for(int i=at;i<at+n && i<b.Length;i++) if(b[i]!=46) b[i]=(byte)'w';
            b[V6?7:8]=DecoyHops;
            b[Transport+13]&=0xf7;
            Size(b);
            return b;
        }
        // Separate sample record: never reuse the client's session ID, tickets or key shares.
        static readonly byte[] sample=ExampleHello();
        static byte[] ExampleHello(){
            var host=Encoding.ASCII.GetBytes("www.example.com");
            var b=new byte[61+host.Length+22];
            b[0]=22;b[1]=3;b[2]=1;Word(b,3,b.Length-5);
            b[5]=1;Word(b,7,b.Length-9);b[9]=3;b[10]=3;
            for(int i=11;i<43;i++)b[i]=(byte)(i*7);
            Word(b,44,2);Word(b,46,0xc02f);b[48]=1;
            Word(b,50,b.Length-52);
            Word(b,54,host.Length+5);Word(b,56,host.Length+3);Word(b,59,host.Length);
            Buffer.BlockCopy(host,0,b,61,host.Length);
            byte[] ext={0,10,0,4,0,2,0,23,0,11,0,2,1,0,0,13,0,4,0,2,4,1};
            Buffer.BlockCopy(ext,0,b,61+host.Length,ext.Length);
            return b;
        }
        internal byte[] Decoy(int hops,bool wrongSequence){
            int n;
            if(hops<0 || hops>255 || NameStart(out n)<0)return null;
            var b=new byte[Body+sample.Length];
            Buffer.BlockCopy(Data,0,b,0,Body);
            Buffer.BlockCopy(sample,0,b,Body,sample.Length);
            Size(b);
            if(hops!=0)b[V6?7:8]=(byte)hops;
            if(wrongSequence){
                Dword(b,Transport+4,unchecked(Dword(Data,Transport+4)-10000u));
                Dword(b,Transport+8,unchecked(Dword(Data,Transport+8)-66000u));
            }
            return b;
        }
        internal byte[][] Segments(bool extra) {
            if(Dns || Data.Length<Body+6) return null;
            bool tls=Word(Data,Transport+2)==443;
            int cut=Body+2;
            if(tls) {
                if(Data[Body]!=22 || Data[Body+1]!=3 || Data[Body+5]!=1) return null;
            } else {
                int n=Body;
                while(n<Math.Min(Data.Length,Body+10) && Data[n]>=65 && Data[n]<=90) n++;
                if(n<Body+3 || n>=Data.Length || Data[n]!=32) return null;
            }
            int mid=tls && extra?MidName():-1;
            var boundaries=new List<int>{cut};
            if(mid>cut && mid<Data.Length)boundaries.Add(mid);
            // Offloaded TLS writes can exceed an interface MTU. Keep each payload
            // below the IPv6 minimum MTU, including the longest TCP header.
            var sizes=new List<int>();
            int prev=Body;
            boundaries.Add(Data.Length);
            foreach(int limit in boundaries) {
                while(limit-prev>1160){prev+=1160;sizes.Add(prev);}
                sizes.Add(limit);prev=limit;
            }
            int[] limits=sizes.ToArray();
            byte[][] result=new byte[limits.Length][];
            int start=Body;
            uint seq=((uint)Word(Data,Transport+4)<<16)|(uint)Word(Data,Transport+6);
            for(int i=0;i<limits.Length;i++) {
                int count=limits[i]-start;
                var b=new byte[Body+count];
                Buffer.BlockCopy(Data,0,b,0,Body);
                Buffer.BlockCopy(Data,start,b,Body,count);
                uint position=unchecked(seq+(uint)(start-Body));
                Word(b,Transport+4,(int)(position>>16));
                Word(b,Transport+6,(int)position);
                if(i<limits.Length-1) b[Transport+13]&=0xf7;
                if(i>0) {
                    b[Transport+13]&=0x7f;
                    if(!V6) Word(b,4,Word(Data,4)+i);
                }
                Size(b);
                result[i]=b;
                start=limits[i];
            }
            return result;
        }
    }
}
