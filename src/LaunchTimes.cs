using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Vibeport {
    // Store elapsed times in memory only. Query the OS session only on opening About.
    internal sealed class LaunchTimes {
        readonly DateTime entered=DateTime.UtcNow;
        readonly Stopwatch elapsed=Stopwatch.StartNew();
        internal long ClientMs {get;private set;}
        internal long ReadyMs {get;private set;}
        internal LaunchTimes(){ClientMs=ReadyMs=-1;}
        internal void ClientStarted(){
            if(ClientMs<0)ClientMs=elapsed.ElapsedMilliseconds;
        }
        internal event Action ConnectionMeasured;
        internal void Connected(){
            if(ClientMs<0||ReadyMs>=0)return;
            ReadyMs=elapsed.ElapsedMilliseconds-ClientMs;
            var notify=ConnectionMeasured;
            if(notify!=null)notify();
        }
        [DllImport("Wtsapi32.dll",ExactSpelling=true)]
        static extern bool WTSQuerySessionInformationW(IntPtr server,int session,int info,out IntPtr data,out int bytes);
        [DllImport("Wtsapi32.dll")]
        static extern void WTSFreeMemory(IntPtr data);

        internal static long SinceLogon(long process,long logon){
            return logon<=0||process<logon?-1:(process-logon)/TimeSpan.TicksPerMillisecond;
        }
        static long SessionDelay(long process){
            IntPtr buffer;int bytes;
            // WTS_CURRENT_SESSION, WTSSessionInfo. WTSINFOW ends in LogonTime and CurrentTime.
            if(!WTSQuerySessionInformationW(IntPtr.Zero,-1,24,out buffer,out bytes)||buffer==IntPtr.Zero)return -1;
            try{return bytes==216?SinceLogon(process,Marshal.ReadInt64(buffer,bytes-16)):-1;}
            finally{WTSFreeMemory(buffer);}
        }
        internal void Snapshot(bool login,out long wait,out long client){
            wait=-1;client=ClientMs;
            try{
                using(var p=Process.GetCurrentProcess()){
                    var start=p.StartTime.ToUniversalTime();
                    if(client>=0)client+=Math.Max(0,(entered-start).Ticks/TimeSpan.TicksPerMillisecond);
                    if(login)wait=SessionDelay(start.ToFileTimeUtc());
                }
            }catch(System.ComponentModel.Win32Exception){}catch(InvalidOperationException){}
             catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
        }
        internal static string Format(long ms){return ms<0?"—":ms<10000?ms+" ms":(ms/1000.0).ToString("0.0")+" s";}
    }
}
