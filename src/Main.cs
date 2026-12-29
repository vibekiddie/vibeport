using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Diagnostics;
using Microsoft.Win32;
using System.Security.Principal;
using Timer=System.Windows.Forms.Timer;

namespace Vibeport {
    internal partial class MainWindow:Form {
        readonly bool preview,login;
        internal static bool[] DefaultOptions(){return new[]{true,true,true,false,false,true,true,true};}
        readonly bool[] opts=DefaultOptions();
        static readonly string[] keys={"Dns","Split","Compatible","Quic","Startup","Tray","Motion","Recover"};
        readonly Timer tick=new Timer{Interval=1000};
        readonly Timer frames=new Timer{Interval=30};
        NotifyIcon tray;
        ContextMenuStrip menu;
        ToolStripMenuItem toggle,diagnose;
        readonly Stopwatch up=new Stopwatch(), time=Stopwatch.StartNew();
        Engine engine;
        Health report;
        CancellationTokenSource pending;
        bool requested,exiting,checking,changing;
        ServiceCheck services;
        CheckSession session;
        string host=Health.DefaultHost;
        string warning="";
        int delay,retries,refresh,settle,reportAge,checkFailures;
        bool QuickRetry {get{return opts[7] && !checking && refresh>0 && report!=null && !report.All &&
            services!=null && services.HasTransientFailure && checkFailures>0 && checkFailures<=3;}}
        internal static int CheckDelay(int failures){
            return failures==1?3:failures==2?8:failures==3?18:45;
        }
        volatile bool changed;
        RegisteredWaitHandle wakeListener,exitListener;
        bool quitPending,pulsing;
        EventWaitHandle setupExit;
        internal sealed class LaunchOptions {
            internal readonly bool[] Data;
            internal readonly bool Welcomed;
            internal LaunchOptions(){
                Data=new bool[transferKeys.Length];
                DefaultOptions().CopyTo(Data,0);
                Data[8]=SystemEnglish;
                Welcomed=Preferences.LoadOptions(transferKeys,Data);
            }
        }
        readonly bool welcomed;
        internal LaunchTimes launchTimes {get;set;}
        bool measureLogin;
        internal MainWindow(bool test=false,bool auto=false,EventWaitHandle wake=null,bool recovery=false,LaunchOptions launch=null) {
            safe=recovery;preview=test;login=auto;
            if(!test){
                var snapshot=launch??new LaunchOptions();
                var initial=snapshot.Data;
                welcomed=snapshot.Welcomed;
                Array.Copy(initial,opts,opts.Length);
                opts[4]=login||Preferences.Startup;
                english=initial[8];diagnostics=initial[9];autoUpdate=initial[10];
                quiet=initial[11];delayed=initial[12];lite=initial[13];
            }
            InitView();layoutReady=!preview;
            if(!test)using(var self=Process.GetCurrentProcess())
                setupExit=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\vibeport.exit."+self.Id);
            noteTimer.Tick+=(s,e)=>ClearNote();
            if(test)return;
            tray=new NotifyIcon{Icon=Icon,Text="vibeport"};
            // NotifyIcon displays its native context menu on right-button release.
            tray.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Right&&Enabled&&!exiting&&menu==null)BuildMenu();};
            tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)ShowMini();};
            tray.Visible=true;
            NetworkChange.NetworkAddressChanged+=NetworkChanged;
            NetworkChange.NetworkAvailabilityChanged+=AvailabilityChanged;
            SystemEvents.PowerModeChanged+=Resumed;
            tick.Tick+=Pulse;frames.Tick+=(s,e)=>Animate(true);
            Action start=delegate{
                if(exiting||IsDisposed)return;
                SetLabels();
                if(setupExit!=null)exitListener=ThreadPool.RegisterWaitForSingleObject(setupExit,(state,expired)=>{
                    try{BeginInvoke((Action)delegate{if(changing)quitPending=true;else Quit();});}catch(InvalidOperationException){}
                },null,Timeout.Infinite,false);
                if(wake!=null)wakeListener=ThreadPool.RegisterWaitForSingleObject(wake,(state,expired)=>{
                    try{BeginInvoke((Action)ShowApp);}catch(InvalidOperationException){}
                },null,Timeout.Infinite,false);
                measureLogin=login&&!safe;
                if(launchTimes!=null)launchTimes.ClientStarted();
                BeginSession();
                Welcome();
            };
            if(TrayLaunch(login,safe,opts[5]))hiddenStart=start;
            else if(login&&!safe)Load+=(s,e)=>start();
            else Shown+=(s,e)=>start();
            VisibleChanged+=(s,e)=>{UpdateCadence();if(Visible)Animate();else if(!exiting){SuspendDrawing();ClearNote();}};
            Resize+=(s,e)=>{UpdateCadence();if(WindowState==FormWindowState.Minimized){SuspendDrawing();if(opts[5])Hide();}else Animate();};
        }
        internal static bool TrayLaunch(bool auto,bool recovery,bool background){return auto&&!recovery&&background;}
        Action hiddenStart;
        protected override void SetVisibleCore(bool value){
            if(value&&hiddenStart!=null){
                var start=hiddenStart;hiddenStart=null;
                if(!IsHandleCreated)CreateHandle();
                BeginInvoke(start);
                return;
            }
            base.SetVisibleCore(value);
        }
        internal static string PendingStatus(bool requested,int retries,string idle){
            if(!requested)return idle;
            return retries>0?"Yeniden deneniyor":"Bağlanıyor";
        }
        string StateLabel(){
            if(preview&&Ready)return L("Bağlantı etkin");
            return L(!On?PendingStatus(requested,retries,"Kapalı"):settle>0?"Ağ yenileniyor":checking?"Sınanıyor":report==null?"Bağlanıyor":QuickRetry?"Tekrar sınanacak":!report.All?"Test başarısız":"Bağlantı etkin");
        }
        void UpdateTray(){
            if(tray==null||exiting)return;
            UpdateCadence();
            if(quitPending&&!changing){quitPending=false;BeginInvoke((Action)Quit);return;}
            string caption="vibeport · "+StateLabel();
            if(tray.Text!=caption)tray.Text=caption;
            if(menu!=null){
                toggle.Enabled=!changing;
                toggle.Text=L(requested?"Bağlantıyı kes":"Bağlan");
                diagnose.Enabled=engine!=null && !checking && !changing && settle==0;
                if(trayStatus.Text!=caption)trayStatus.Text=caption;
            }
            if(mini!=null&&!mini.IsDisposed)mini.Sync();
            Animate();
        }
        void ShowApp(){
            if(exiting)return;
            if(mini!=null&&!mini.IsDisposed)mini.Close();
            if(notice!=null&&!notice.IsDisposed)notice.Close();
            WindowState=FormWindowState.Normal;if(!Visible){PlaceWindow();Show();}BringToFront();Activate();Animate();
        }
        void Quit(){if(changing){quitPending=true;return;}exiting=true;Close();}
        protected override void OnFormClosing(FormClosingEventArgs e){
            if(changing && e.CloseReason==CloseReason.UserClosing){exiting=false;e.Cancel=true;return;}
            if(!exiting && e.CloseReason==CloseReason.UserClosing && opts[5] && tray!=null){
                e.Cancel=true;Hide();return;
            }
            exiting=true;base.OnFormClosing(e);
        }
        protected override void Dispose(bool disposing){
            if(disposing && !IsDisposed){
                exiting=true;
                if(wakeListener!=null){wakeListener.Unregister(null);wakeListener=null;}
                if(exitListener!=null){exitListener.Unregister(null);exitListener=null;}
                if(setupExit!=null){setupExit.Dispose();setupExit=null;}
                if(mini!=null&&!mini.IsDisposed)mini.Dispose();
                CancelStartupUpdate();noteTimer.Dispose();frames.Stop();tick.Stop();lookupStop.Cancel();lookupStop.Dispose();
                if(!preview){
                    NetworkChange.NetworkAddressChanged-=NetworkChanged;
                    NetworkChange.NetworkAvailabilityChanged-=AvailabilityChanged;
                    SystemEvents.PowerModeChanged-=Resumed;
                }
                if(tray!=null){tray.Visible=false;tray.Dispose();tray=null;}
                if(notice!=null)notice.Dispose();
                if(menu!=null)menu.Dispose();
                Halt();frames.Dispose();tick.Dispose();
                ReleaseView();
            }
            base.Dispose(disposing);
        }
        internal static int Cadence(bool hidden,bool stable,bool busy,bool reportPending){
            return hidden&&stable&&!busy&&!reportPending?10000:1000;
        }
        void UpdateCadence(){
            if(preview||exiting)return;
            tick.Enabled=requested;
            int ms=Cadence(!Visible||WindowState==FormWindowState.Minimized,Ready&&engine!=null&&engine.Link!=null,
                checking||changing||changed||settle!=0||refresh>0,diagnostics&&services!=null&&services.Log.Enabled&&reportAge<60);
            if(tick.Interval!=ms)tick.Interval=ms;
        }
        int queuedNetwork;
        void NetworkEvent(){
            if(Interlocked.Exchange(ref queuedNetwork,1)!=0)return;
            try{BeginInvoke((Action)delegate{
                Interlocked.Exchange(ref queuedNetwork,0);
                if(exiting||!requested)return;
                changed=true;UpdateCadence();
            });}catch(InvalidOperationException){Interlocked.Exchange(ref queuedNetwork,0);}
        }
        void NetworkChanged(object sender,EventArgs e){NetworkEvent();}
        void AvailabilityChanged(object sender,NetworkAvailabilityEventArgs e){NetworkEvent();}
        void Resumed(object sender,PowerModeChangedEventArgs e){if(e.Mode==PowerModes.Resume)NetworkEvent();}
        void CancelCheck(){
            var old=pending;pending=null;
            if(old!=null)old.Cancel();
            checking=false;session=null;
        }
        void Halt(){
            CancelCheck();
            if(engine!=null){
                var previous=engine;engine=null;previous.Dispose();
                if(dnsActive)Native.DnsFlushResolverCache();
            }
            services=null;report=null;up.Reset();delay=settle=refresh=checkFailures=0;
        }
        bool announced;
        int heartbeat;
        bool dnsActive;
        void Power(){
            if(changing || preview)return;
            if(requested)measureLogin=false;
            announced=false;requested=!requested;warning="";retries=0;
            if(requested)StartEngine();
            else{Halt();UpdateTray();}
        }
        async void StartEngine(){
            if(changing || engine!=null || !requested || exiting)return;
            changing=true;
            try{
                warning=Both("Bağlantı başlatılıyor…","Starting connection…");UpdateTray();
                dnsActive=opts[0];
                bool split=opts[1],encrypted=dnsActive,quic=opts[3],adapt=opts[2];
                var started=await Task.Run(()=>Preferences.RunningAny("goodbyedpi","winws","winws2")
                    ?null:new Engine(split,encrypted,quic,adapt));
                if(exiting||quitPending){if(started!=null)started.Dispose();return;}
                if(started==null){
                    measureLogin=false;requested=false;
                    Warn("Başka bir ağ filtresi açık. Önce onu kapatıp yeniden dene.");return;
                }
                engine=started;heartbeat=0;
                if(dnsActive)Native.DnsFlushResolverCache();
                warning="";up.Restart();delay=0;refresh=0;changed=false;
            }catch(Exception e){Halt();if(!exiting)Retry(e.Message);}
            finally{changing=false;UpdateTray();}
            if(!exiting&&!quitPending&&requested&&engine!=null&&!checking&&settle==0)ScheduleCheck();
        }
        void Warn(string s){
            warning=s;
            if((!Visible||WindowState==FormWindowState.Minimized) && tray!=null && (retries<=1||!requested))Notify(L(s),2);
        }
        internal static int Backoff(int attempts){return Math.Min(60,3<<Math.Min(5,Math.Max(0,attempts)));}
        void Retry(string issue){
            if(opts[7] && requested && retries<5){delay=Backoff(retries++);Warn(issue+"  Tekrar denenecek.");}
            else{measureLogin=false;requested=false;Warn(issue);}
        }
        async void Pulse(object sender,EventArgs e){
            if(pulsing||changing||!requested||exiting)return;
            pulsing=true;
            var observed=engine;
            try{await Poll();}
            catch(Exception ex){if(!exiting && requested && observed==engine){Halt();Retry(ex.Message);UpdateTray();}}
            finally{pulsing=false;UpdateCadence();}
        }
        async Task Poll(){
            if(engine==null){if(delay>0 && --delay==0)StartEngine();return;}
            if(engine.Link!=null && !checking && (heartbeat+=tick.Interval/1000)>=10){
                heartbeat=0;var active=engine;
                await Task.Run(()=>active.Link.Exchange(6));
                if(exiting||active!=engine)return;
            }
            if(engine.Fault!=null){string issue=engine.Fault;Halt();Retry(issue);UpdateTray();return;}
            if(changed){
                changed=false;settle=3;CancelCheck();report=null;services=null;refresh=checkFailures=0;UpdateTray();
            }
            if(settle>0){
                if(--settle>0)return;
                if(engine.Link!=null){
                    var active=engine;await Task.Run(()=>active.Link.Exchange(3));
                    if(exiting||active!=engine)return;
                }
                engine.Routes.Clear();
                engine.CloseTargets();
                engine.Resolver.ResetConnections();
                if(dnsActive)Native.DnsFlushResolverCache();
                refresh=1;
            }
            if(Visible)RefreshClock();
            if(diagnostics && !checking && services!=null && services.Log.Enabled && reportAge<60){
                reportAge++;
                if(reportAge==15 || reportAge==60){
                    var active=engine;var last=services;
                    if(active.Link!=null)await Task.Run(()=>active.Link.Exchange(0));
                    if(exiting||active!=engine||last!=services||checking||!diagnostics)return;
                    last.Log.Refresh(active,last.Passed);
                }
            }
            if(refresh>0 && --refresh==0)ScheduleCheck();
        }
        async void ScheduleCheck(){
            var active=engine;
            try{await Check();}
            catch(Exception ex){
                if(!exiting && active!=null && active==engine && requested){Halt();Retry(ex.Message);UpdateTray();}
            }
        }
        async Task Check(){
            if(engine==null || checking || changing || settle!=0 || preview || exiting)return;
            CancelCheck();refresh=0;
            var current=engine;
            using(var cancel=new CancellationTokenSource()){
                pending=cancel;
                try{
                    var token=cancel.Token;
                    string target=host;
                    bool encrypted=dnsActive,adapt=opts[2];
                    var run=new CheckSession(opts[7] && target==Health.DefaultHost);
                    if(run.Services!=null)run.Services.Log.Enabled=diagnostics;
                    session=run;checking=true;warning="";UpdateTray();
                    Health result;
                    ServiceCheck tested=null;
                    try{
                        await run.Run(ct=>Health.Test(current.Resolver,encrypted,target,ct),
                            (checks,ct)=>checks.Run(current,encrypted,adapt,ct),token);
                        result=run.General;
                        tested=run.Services;
                    }
                    catch{result=new Health{Issue="Bağlantı testi tamamlanamadı"};}
                    if(exiting || token.IsCancellationRequested || current!=engine || pending!=cancel)return;
                    services=tested;reportAge=0;
                    if(tested!=null){
                        if(current.Link!=null){
                            await Task.Run(()=>current.Link.Exchange(5));
                            if(exiting || token.IsCancellationRequested || current!=engine || pending!=cancel)return;
                            if(current.Fault!=null){var issue=current.Fault;Halt();Retry(issue);UpdateTray();return;}
                        }
                        if(diagnostics && tested.Log.Enabled)tested.Save(current);
                        if(!Enumerable.Range(0,Routes.Targets.Length).Any(i=>current.Routes.Verified(i)>=Transport.Fake3))
                            current.CloseTargets();
                    }
                    pending=null;checking=false;session=null;report=result;
                    if(result.All){
                        if(measureLogin&&launchTimes!=null){launchTimes.Connected();measureLogin=false;}
                        if(up.IsRunning && (!Visible||WindowState==FormWindowState.Minimized) && (checkFailures>0||retries>0||!announced))
                            Notify(L("Bağlantı etkin"),1);
                        announced=true;retries=checkFailures=0;
                    }
                    else if(opts[7]){
                        checkFailures=tested!=null && tested.HasTransientFailure?Math.Min(4,checkFailures+1):0;
                        refresh=CheckDelay(checkFailures);
                        if(!result.Dns)current.Resolver.ResetConnections();
                        if(dnsActive && !result.Dns)Native.DnsFlushResolverCache();
                    }
                    UpdateTray();
                }finally{
                    if(pending==cancel){pending=null;checking=false;session=null;}
                }
            }
        }
        void Switch(int i){
            if(changing)return;
            bool on=!opts[i];ClearNote();
            try{
                if(!preview){
                    if(i==4)Preferences.Startup=on;
                    else Preferences.Save(keys[i],on);
                }
                opts[i]=on;
                if(keyboard)Announce();
                if(i==7 && !on && engine==null && requested){measureLogin=false;requested=false;delay=0;}
                if(engine!=null && (i<4 || i==7)){
                    if(engine.Link!=null || i==0 || i==3){Halt();StartEngine();}
                    else{
                        CancelCheck();engine.Routes.Clear();engine.CloseTargets();
                        engine.Extra=opts[1];engine.Compatibility=opts[2];
                        services=null;report=null;checkFailures=0;refresh=1;
                    }
                }
            }catch(Exception ex){ShowNote("Ayar kaydedilemedi. "+ex.Message);}
            UpdateTray();Animate();
        }
        void ChooseTarget(){
            if(preview || changing)return;
            using(var dialog=TargetWindow()){
                if(dialog.ShowDialog(this)==DialogResult.OK){
                    CancelCheck();report=null;services=null;checkFailures=0;if(engine!=null){warning="";refresh=1;}Page(false);UpdateTray();
                }
            }
        }
    }
    internal static class Program {
        internal static bool ManualRecovery(string[] args){
            return args.Length==1 && String.Equals(args[0],"--safe",StringComparison.OrdinalIgnoreCase);
        }
        internal static int WaitLogin(WaitHandle stop,WaitHandle wake,int milliseconds){
            return WaitHandle.WaitAny(new[]{stop,wake},milliseconds);
        }
        const string WakeName=@"Local\vibeport.open.2";
        internal static bool NotifyExisting(string name,bool login){
            try{
                EventWaitHandle existing;
                if(!EventWaitHandle.TryOpenExisting(name,System.Security.AccessControl.EventWaitHandleRights.Modify,out existing))return false;
                using(existing){if(!login)existing.Set();}
                return true;
            }catch(UnauthorizedAccessException){return false;}
        }
        [STAThread] static void Main(string[] args){
#if SERVICE_HOST
            if(args.Length==1 && args[0]=="--service"){
                if(!Environment.UserInteractive && ServiceHost.ServicePath)
                    System.ServiceProcess.ServiceBase.Run(new ServiceHost());
                return;
            }
            return;
#else
            var timings=new LaunchTimes();
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            try{
                bool login=args.Length==1 && args[0]=="--login";
                bool recover=ManualRecovery(args);
                if(NotifyExisting(WakeName,login))return;
                if(login && !Preferences.Startup)return;
                if(!ServiceHost.ClientMode && !new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator)){
                    bool first;
                    using(var launcher=new Mutex(true,@"Local\vibeport.launch",out first)){
                        if(!first || NotifyExisting(WakeName,login))return;
                        try{
                            using(var child=Process.Start(new ProcessStartInfo(Preferences.Exe,login?"--login":recover?"--safe":""){
                                UseShellExecute=true,Verb="runas",WorkingDirectory=AppDomain.CurrentDomain.BaseDirectory})){
                                if(child!=null)try{child.WaitForInputIdle(10000);}catch(InvalidOperationException){}
                            }
                        }catch(System.ComponentModel.Win32Exception e){if(e.NativeErrorCode!=1223)throw;}
                    }
                    return;
                }
                bool owner,unique,legacyFree;
                using(var mutex=new Mutex(true,@"Local\vibeport.1",out owner))
                using(var legacy=new Mutex(false,@"Local\saweport.1",out legacyFree))
                using(var global=new Mutex(true,@"Global\vibeport.desktop.1",out unique)){
                    if(!owner || !unique){NotifyExisting(WakeName,login);return;}
                    if(!legacyFree){
                        if(!login){bool en=Preferences.Read("English",MainWindow.SystemEnglish);
                            MainWindow.Prompt(null,en,"vibeport",en?"An older client is running. Close it or run Setup repair.":"Eski istemci açık. Kapat veya kurulumdan Onar seçeneğini kullan.");}
                        return;
                    }
                    using(var wake=new EventWaitHandle(false,EventResetMode.AutoReset,WakeName)){
                    var launch=new MainWindow.LaunchOptions();
                    if(login && launch.Data[12]){
                        using(var proc=Process.GetCurrentProcess())
                        using(var stop=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\vibeport.exit."+proc.Id)){
                            int signal=WaitLogin(stop,wake,30000);
                            if(signal==0)return;
                            if(signal==1)login=false;
                            if(login&&!Preferences.Startup)return;
                            launch=new MainWindow.LaunchOptions();
                        }
                    }
                    int threads,ports;ThreadPool.GetMinThreads(out threads,out ports);
                    if(!ServiceHost.ClientMode)ThreadPool.SetMinThreads(Math.Max(threads,64),ports);
                    ServicePointManager.SecurityProtocol=SecurityProtocolType.SystemDefault;
                    ServicePointManager.DefaultConnectionLimit=36;
                    if(!ServiceHost.ClientMode)Engine.Prepare();
                    using(var view=new MainWindow(false,login,wake,recover,launch)){
                        view.launchTimes=timings;
                        Application.Run(view);
                    }
                    }
                }
            }catch(Exception ex){MessageBox.Show(Preferences.Read("English",MainWindow.SystemEnglish)?Language.Translate(ex.Message):ex.Message,"vibeport",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
#endif
        }
    }
}
