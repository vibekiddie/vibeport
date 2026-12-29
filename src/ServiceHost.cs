using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.ServiceProcess;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace Vibeport {
 internal sealed class ServiceHost:ServiceBase {
  internal const string NameId="VibeportNetwork";
  internal const string Channel="vibeport.network.v291";
  internal static readonly string InstalledPath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"vibeport","vibeport.exe");
  internal static bool Installed {get{return String.Equals(Preferences.Exe,InstalledPath,StringComparison.OrdinalIgnoreCase);}}
  internal static bool ServicePath {get{return String.Equals(Preferences.Exe,Path.Combine(Path.GetDirectoryName(InstalledPath),"VibeportService.exe"),StringComparison.OrdinalIgnoreCase);}}
  internal static bool UseService(bool installedPath,bool registered,bool serviceFile,bool portableLogin){
   return installedPath&&(registered||serviceFile||!portableLogin);
  }
  static bool DetectClient(){
   if(!Environment.UserInteractive||!Installed)return false;
   if(File.Exists(Path.Combine(Path.GetDirectoryName(InstalledPath),"VibeportService.exe")))return true;
   try{
    using(var registration=Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\vibeport"))
    using(var service=Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\VibeportNetwork")){
     if(registration!=null||service!=null)return true;
    }
    return UseService(true,false,false,Preferences.PortableStartup());
   }catch(UnauthorizedAccessException){return true;}catch(System.Security.SecurityException){return true;}
  }
  static readonly Lazy<bool> clientMode=new Lazy<bool>(DetectClient);
  internal static bool ClientMode {get{return clientMode.Value;}}
  [DllImport("kernel32.dll")] static extern bool GetNamedPipeClientProcessId(SafePipeHandle h,out int pid);
  [DllImport("kernel32.dll")] static extern bool GetNamedPipeServerProcessId(SafePipeHandle h,out int pid);
  [DllImport("advapi32.dll",SetLastError=true)] static extern bool QueryServiceStatusEx(IntPtr h,int level,[Out] int[] status,int size,out int required);
  [DllImport("advapi32.dll",CharSet=CharSet.Unicode)] static extern IntPtr OpenSCManager(string machine,string database,uint access);
  [DllImport("advapi32.dll",CharSet=CharSet.Unicode)] static extern IntPtr OpenService(IntPtr manager,string name,uint access);
  [DllImport("advapi32.dll")] static extern bool CloseServiceHandle(IntPtr handle);
  internal static bool Server(NamedPipeClientStream pipe){
   int pid,needed;var data=new int[9];
   var manager=OpenSCManager(null,null,1);if(manager==IntPtr.Zero)return false;
   try{
    var service=OpenService(manager,NameId,4);if(service==IntPtr.Zero)return false;
    try{return GetNamedPipeServerProcessId(pipe.SafePipeHandle,out pid) &&
     QueryServiceStatusEx(service,0,data,36,out needed) && data[1]==4 && data[7]==pid && pid>0;}
    finally{CloseServiceHandle(service);}
   }finally{CloseServiceHandle(manager);}
  }
  static bool Client(NamedPipeServerStream pipe){
   int pid;
   if(!GetNamedPipeClientProcessId(pipe.SafePipeHandle,out pid))return false;
   using(var p=Process.GetProcessById(pid))
    return p.SessionId>0 && String.Equals(p.MainModule.FileName,InstalledPath,StringComparison.OrdinalIgnoreCase);
  }
  internal static PipeSecurity Permissions(){
   var acl=new PipeSecurity();
   acl.SetAccessRuleProtection(true,false);
   acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid,null),PipeAccessRights.FullControl,AccessControlType.Deny));
   acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid,null),PipeAccessRights.FullControl,AccessControlType.Allow));
   acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.InteractiveSid,null),PipeAccessRights.ReadWrite,AccessControlType.Allow));
   return acl;
  }
  Thread thread;volatile bool ending;
  volatile NamedPipeServerStream active;
  internal ServiceHost(){ServiceName=NameId;CanShutdown=true;AutoLog=false;}
  protected override void OnStart(string[] args){
   if(!ServicePath || Environment.UserInteractive)throw new InvalidOperationException();
   Engine.Prepare();
   int workers,ports;ThreadPool.GetMinThreads(out workers,out ports);ThreadPool.SetMinThreads(Math.Max(workers,64),ports);
   System.Net.ServicePointManager.DefaultConnectionLimit=36;
   ending=false;
   thread=new Thread(Listen){IsBackground=true};thread.Start();
  }
  protected override void OnShutdown(){OnStop();}
  protected override void OnStop(){
   ending=true;var pipe=active;if(pipe!=null)pipe.Dispose();
   if(thread!=null)thread.Join(5000);
  }
  internal static bool AwaitClient(NamedPipeServerStream server,int milliseconds){
   var wait=Task.Factory.FromAsync(server.BeginWaitForConnection,server.EndWaitForConnection,null);
   wait.ContinueWith(t=>{var error=t.Exception;GC.KeepAlive(error);},TaskContinuationOptions.OnlyOnFaulted);
   return wait.Wait(milliseconds);
  }
  internal static void EnsureRunning(){
   using(var svc=new ServiceController(NameId)){
    if(svc.Status==ServiceControllerStatus.StopPending)
     svc.WaitForStatus(ServiceControllerStatus.Stopped,TimeSpan.FromSeconds(6));
    if(svc.Status==ServiceControllerStatus.Stopped){
     try{svc.Start();}
     catch(InvalidOperationException){svc.Refresh();if(svc.Status==ServiceControllerStatus.Stopped)throw;}
    }
    svc.WaitForStatus(ServiceControllerStatus.Running,TimeSpan.FromSeconds(8));
   }
  }
  void Listen(){
   int idle=12000;var clock=Stopwatch.StartNew();
   while(!ending){
    try{
     using(var pipe=new NamedPipeServerStream(Channel,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,4096,4096,Permissions())){
      active=pipe;if(ending)return;
      int remaining=idle-(int)Math.Min(clock.ElapsedMilliseconds,idle);
      if(remaining<=0||!AwaitClient(pipe,remaining))break;
      if(Client(pipe)){
       try{Serve(pipe);}finally{idle=3000;clock.Restart();}
      }
     }
    }catch(Exception){if(!ending)Thread.Sleep(100);}
    finally{active=null;}
    if(clock.ElapsedMilliseconds>=idle)break;
   }
   if(!ending)ThreadPool.QueueUserWorkItem(_=>{if(!ending)Stop();});
  }
  internal static bool ValidStart(int n){return n>=0&&n<=15;}
  internal static bool ValidCommand(int n){return n>=0&&n<=6;}
  static void Serve(NamedPipeServerStream pipe){
   using(var watchdog=new Timer(_=>pipe.Dispose(),null,5000,Timeout.Infinite)){
    int flags=pipe.ReadByte();if(!ValidStart(flags))return;
    bool dns=(flags&2)!=0,adapt=(flags&8)!=0;
    Engine engine=null;CancellationTokenSource cancel=null;Task testing=null;ServiceCheck checks=null;
    try{
     engine=new Engine((flags&1)!=0,dns,(flags&4)!=0,adapt);
     if(dns)Native.DnsFlushResolverCache();
     pipe.WriteByte(1);
     var writer=new BinaryWriter(new BufferedStream(pipe,4096));
     for(;;){
      watchdog.Change(60000,Timeout.Infinite);
      int cmd=pipe.ReadByte();if(!ValidCommand(cmd))return;
      if(engine.Fault!=null) return;
      if(cmd==6){pipe.WriteByte(1);continue;}
      if(cmd==1||cmd==2||cmd==3||cmd==4){
       if(cancel!=null){
        cancel.Cancel();try{if(!testing.Wait(3000))return;}catch(AggregateException){}
        cancel.Dispose();cancel=null;checks=null;testing=null;
       }
       if(cmd==3){engine.CloseTargets();engine.Routes.Clear();engine.Resolver.ResetConnections();if(dns)Native.DnsFlushResolverCache();}
       if(cmd==1||cmd==2){
        cancel=new CancellationTokenSource(40000);
        checks=new ServiceCheck();checks.Log.Enabled=cmd==2;
        testing=checks.Run(engine,dns,adapt,cancel.Token);
       }
      }
      if(cmd==5 && checks!=null && !Enumerable.Range(0,Routes.Targets.Length).Any(i=>engine.Routes.Verified(i)>=Transport.Fake3))engine.CloseTargets();
      if(testing!=null && (testing.IsCanceled||testing.IsFaulted))return;
      int state=testing==null?0:testing.IsCompleted?2:1;
      writer.Write(state);
      if(checks!=null){
       writer.Write(checks.Extended);writer.Write(checks.Recovering);
       for(int i=0;i<checks.Results.Length;i++){
        writer.Write(Volatile.Read(ref checks.Results[i]));writer.Write((int)engine.Routes.Verified(i));writer.Write(engine.Resolver.ForTarget(i));
       }
       bool log=checks.Log.Enabled && (cmd==5 || (state==2 && cmd==0));
       writer.Write(log);
       if(log){
        writer.Write(checks.Log.Report(engine.Counts,checks.Passed,engine.SendFailures,engine.Resolver.Fallback,engine.Errors,engine.Joined));
        writer.Write(engine.Counts.Summary());writer.Write(engine.SendFailures);writer.Write(engine.Resolver.Fallback);writer.Write(engine.Errors);
        writer.Write(engine.LastError??"-");
       }
      }
      writer.Flush();
     }
    }finally{
     if(cancel!=null){cancel.Cancel();try{if(testing!=null)testing.Wait(1500);}catch(AggregateException){}finally{cancel.Dispose();}}
     if(engine!=null)engine.Dispose();
     if(dns)Native.DnsFlushResolverCache();
    }
   }
  }
 }

 internal sealed class ServiceLink:IDisposable {
  readonly NamedPipeClientStream pipe;
  readonly BinaryReader reader;
  readonly Engine owner;
  readonly object sync=new object();
  ServiceCheck latest;
  internal ServiceLink(Engine engine,bool split,bool dns,bool quic,bool adapt){
   owner=engine;
   for(int attempt=0;;attempt++){
   pipe=new NamedPipeClientStream(".",ServiceHost.Channel,PipeAccessRights.ReadWrite,PipeOptions.Asynchronous,TokenImpersonationLevel.Identification,HandleInheritability.None);
   try{
    ServiceHost.EnsureRunning();
    pipe.Connect(2500);
    if(!ServiceHost.Server(pipe))throw new IOException("Hizmet kimliği doğrulanamadı.");
    reader=new BinaryReader(new BufferedStream(pipe,4096));
    using(var limit=new Timer(_=>pipe.Dispose(),null,6000,Timeout.Infinite)){
     pipe.WriteByte((byte)((split?1:0)|(dns?2:0)|(quic?4:0)|(adapt?8:0)));
     if(pipe.ReadByte()!=1)throw new IOException("Ağ hizmeti bağlantıyı başlatamadı.");
    }
    break;
   }catch{pipe.Dispose();if(attempt==0){Thread.Sleep(350);continue;}throw new IOException("vibeport ağ hizmetine erişilemedi. Kurulumu onar.");}
  }
  }
  internal int Exchange(byte cmd,ServiceCheck check=null){
   lock(sync){
    try{
     using(var limit=new Timer(_=>pipe.Dispose(),null,5000,Timeout.Infinite)){
      if(cmd==1||cmd==2)latest=check;
      if(cmd==3||cmd==4)latest=null;
      pipe.WriteByte(cmd);
      if(cmd==6){if(pipe.ReadByte()!=1)throw new InvalidDataException();return 1;}
      int state=reader.ReadInt32();if(state<0||state>2)throw new InvalidDataException();
      if(state==0)return 0;
      var c=latest;if(c==null)throw new InvalidDataException();
      c.Extended=reader.ReadBoolean();c.Recovering=reader.ReadInt32();
      for(int i=0;i<c.Results.Length;i++){
       c.Results[i]=reader.ReadString();owner.Routes.Import(i,reader.ReadInt32());
       if(owner.Resolver.ForTarget(i)!=reader.ReadInt32())owner.Resolver.TryAlternate(i);
      }
      if(reader.ReadBoolean()){
       c.Log.RemoteReport=reader.ReadString();owner.Counts.RemoteSummary=reader.ReadString();
       owner.SendFailures=reader.ReadInt32();owner.Resolver.Fallback=reader.ReadInt32();owner.Errors=reader.ReadInt32();owner.LastError=reader.ReadString();
      }
      return state;
     }
    }catch(Exception){owner.Fault="Ağ hizmetiyle bağlantı kesildi.";pipe.Dispose();return -1;}
   }
  }
  internal async Task Check(ServiceCheck check,CancellationToken token){
   int state;
   lock(sync){token.ThrowIfCancellationRequested();state=Exchange((byte)(check.Log.Enabled?2:1),check);}
   while(state==1){
    await Task.Delay(300,token).ConfigureAwait(false);
    lock(sync){token.ThrowIfCancellationRequested();if(latest!=check)throw new OperationCanceledException();state=Exchange(0);}
   }
   if(state!=2)throw new IOException();
  }
  public void Dispose(){pipe.Dispose();}
 }
}
