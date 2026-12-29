using System;
using System.IO;
using System.IO.Pipes;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;
namespace Vibeport {
 internal static class ReleaseChecks {
  static bool Invalid(Action action){try{action();return false;}catch(InvalidDataException){return true;}}
  internal static void Run(Action<bool,string> check){
   check(!Program.ManualRecovery(new[]{"--login"})&&!Program.ManualRecovery(new string[0]),"login and normal launch never prompt for recovery");
   check(Program.ManualRecovery(new[]{"--safe"})&&!Program.ManualRecovery(new[]{"--login","--safe"}),"explicit safe mode only");
   check(MainWindow.Cadence(true,true,false,false)==10000,"slow stable hidden timer");
   check(MainWindow.Cadence(false,true,false,false)==1000&&MainWindow.Cadence(true,false,false,false)==1000&&MainWindow.Cadence(true,true,true,false)==1000&&MainWindow.Cadence(true,true,false,true)==1000,"fast foreground and pending work");
   string channel="vibeport.idle."+Guid.NewGuid().ToString("N");
   for(int i=0;i<3;i++){
    using(var server=new NamedPipeServerStream(channel,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous)){
     check(!ServiceHost.AwaitClient(server,40),"idle listener expires "+i);
    }
    using(var server=new NamedPipeServerStream(channel,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous))
    using(var client=new NamedPipeClientStream(".",channel,PipeDirection.InOut)){
     client.Connect(1000);
     check(ServiceHost.AwaitClient(server,1000),"listener accepts reconnect "+i);
     client.Close();
     check(server.ReadByte()==-1,"client exit ends session "+i);
    }
   }
   foreach(string idle in new[]{"Kapalı","Bağlantı kapalı"}){
    check(MainWindow.PendingStatus(true,0,idle)=="Bağlanıyor","first connection "+idle);
    check(MainWindow.PendingStatus(true,1,idle)=="Yeniden deneniyor","real retry "+idle);
    check(MainWindow.PendingStatus(false,3,idle)==idle,"stopped after retry "+idle);
   }
   check(MainWindow.AutoEnglish("en")&&!MainWindow.AutoEnglish("TR")&&MainWindow.AutoEnglish("de"),"automatic language");
   bool[] pref={true,false,true,false,false,true,false,true,false,true,false,true,true,true};
   string saved=MainWindow.EncodeSettings(pref);
   string backup=Path.Combine(Path.GetTempPath(),"vibeport-test-"+Guid.NewGuid().ToString("N")+".vbp");
   try{
    MainWindow.SaveProfile(backup,pref);
    check(MainWindow.EncodeSettings(MainWindow.LoadProfile(backup))==saved,"backup file roundtrip");
    var other=(bool[])pref.Clone();other[0]=false;
    MainWindow.SaveProfile(backup,other);
    check(!MainWindow.LoadProfile(backup)[0],"replace valid backup");
    File.WriteAllText(backup,"personal");
    check(Invalid(()=>MainWindow.SaveProfile(backup,pref))&&File.ReadAllText(backup)=="personal","preserve unrelated file");
    check(Invalid(()=>MainWindow.SaveProfile(backup+".txt",pref)),"reject other extensions");
    File.WriteAllText(backup,new string('x',2049));
    check(Invalid(()=>MainWindow.LoadProfile(backup)),"oversize backup");
   }finally{if(File.Exists(backup))File.Delete(backup);}
   var blank=new bool[14];var changes=(bool[])pref.Clone();changes[4]=true;
   var applied=new System.Collections.Generic.Dictionary<string,bool>();
   bool rejected=false;
   try{MainWindow.PersistProfile(blank,changes,(key,value)=>applied[key]=value,value=>{throw new IOException();});}
   catch(IOException){rejected=true;}
   check(rejected&&applied.Count>0&&!applied.ContainsValue(true),"startup failure rolls preferences back");
   int writes=0;
   MainWindow.PersistProfile(pref,pref,(key,value)=>writes++,value=>writes++);
   check(writes==0,"no writes when profile unchanged");
   bool partial=false;
   try{MainWindow.PersistProfile(blank,changes,(key,value)=>{if(!value)throw new IOException();},value=>{throw new IOException();});}
   catch(AggregateException){partial=true;}
   check(partial,"rollback failure detected");
   check(!ServiceHost.UseService(false,false,false,false),"portable folder");
   check(!ServiceHost.UseService(true,false,false,true),"portable login copy");
   check(ServiceHost.UseService(true,true,false,true)&&ServiceHost.UseService(true,false,true,true),"installed takes precedence over old task");
   check(ServiceHost.UseService(true,false,false,false),"unknown Program Files copy stays unprivileged");
   check(Updates.VersionOf(new Updates.Release{tag_name="v2.9.20"})>Updates.VersionOf(new Updates.Release{tag_name="v2.9.9.99"}),"two digit patch order");
   check(Invalid(()=>Updates.VersionOf(new Updates.Release{tag_name="v2.9.99999"}))&&Invalid(()=>Updates.VersionOf(new Updates.Release{tag_name="v3.0.0",draft=true})),"unusable release version");
   check(MainWindow.EncodeSettings(MainWindow.DecodeSettings(saved.Replace("\n","\r\n")))==saved,"preference backup round trip");
   check(Invalid(()=>MainWindow.DecodeSettings(saved.Replace("Lite=1","Lite=2")))&&Invalid(()=>MainWindow.DecodeSettings(saved+"\nUnknown=1"))&&Invalid(()=>MainWindow.DecodeSettings(new string('a',2049))),"invalid backup rejected");
   using(var stop=new System.Threading.AutoResetEvent(false))
   using(var wake=new System.Threading.AutoResetEvent(false)){
    check(Program.WaitLogin(stop,wake,1)==System.Threading.WaitHandle.WaitTimeout,"startup delay expires");
    wake.Set();check(Program.WaitLogin(stop,wake,100)==1,"early manual launch");
    stop.Set();check(Program.WaitLogin(stop,wake,100)==0,"cancel delayed startup for setup");
   }
   string data="{\"tag_name\":\"v2.10.0\",\"prerelease\":false,\"draft\":false,\"body\":\"Release notes\"}";
   using(var ms=new MemoryStream(System.Text.Encoding.UTF8.GetBytes(data)))
    check(Updates.ReadRelease(ms).body=="Release notes","plain text release notes");
   var defaults=MainWindow.DefaultOptions(); defaults[0]=false;
   check(MainWindow.DefaultOptions()[0]&&!defaults[4],"isolated defaults");
   check(ServiceHost.ValidCommand(6)&&!ServiceHost.ValidCommand(-1)&&!ServiceHost.ValidCommand(7),"heartbeat and command bounds");
   var rel=new Updates.Release{tag_name="v2.9.21.2"};
   string name=Updates.Package(rel,true),hash=new string('a',64),line=hash+"  "+name;
   check(name=="vibeport-2.9.21.2-Setup.exe"&&Updates.Package(rel,false)=="vibeport-2.9.21.2-Portable.zip","package names");
   var asset=new Updates.Asset{name=name,size=41,digest="sha256:"+hash};
   rel.assets=new[]{asset};
   check(Updates.Find(rel,name,41)==asset&&Invalid(()=>Updates.Find(rel,name,40)),"asset size limit");
   rel.assets=new[]{asset,asset};
   check(Invalid(()=>Updates.Find(rel,name,42)),"duplicate asset");
   check(Updates.ReferenceHash(line,name)==hash&&Invalid(()=>Updates.ReferenceHash(line+"\n"+line,name))&&Invalid(()=>Updates.ReferenceHash(line+"x",name)),"exact checksum entry");
   Updates.VerifyDigest(asset,hash,hash.ToUpperInvariant());
   check(Invalid(()=>Updates.VerifyDigest(new Updates.Asset(),hash,hash)),"missing release digest rejected even with matching manifest");
   using(var seekedStream=new MemoryStream(new byte[]{1})){
    seekedStream.Position=1;
    const string empty="E3B0C44298FC1C149AFBF4C8996FB92427AE41E4649B934CA495991B7852B855";
    check(Invalid(()=>Updates.VerifyLocal(seekedStream,new Updates.Asset{size=1,digest="sha256:"+empty},empty)),"full stream verified after seek");
   }
   string emptyHash="E3B0C44298FC1C149AFBF4C8996FB92427AE41E4649B934CA495991B7852B855";
   var sample=new Updates.Asset{digest="sha256:"+emptyHash,size=0};
   using(var sampleStream=new MemoryStream()){
    Updates.VerifyLocal(sampleStream,sample,emptyHash);
    check(Invalid(()=>Updates.VerifyLocal(sampleStream,sample,hash)),"reject altered manifest at launch");
    sample.digest=null;
    check(Invalid(()=>Updates.VerifyLocal(sampleStream,sample,emptyHash)),"require GitHub digest for install");
    sample.digest="sha256:"+emptyHash;sample.size=1;
    check(Invalid(()=>Updates.VerifyLocal(sampleStream,sample,emptyHash)),"reject truncated installer");
    sampleStream.WriteByte(1);sampleStream.Position=0;
    check(Invalid(()=>Updates.VerifyLocal(sampleStream,sample,emptyHash)),"reject changed bytes at launch");
   }
   check(Invalid(()=>Updates.VerifyDigest(new Updates.Asset(),"",""))&&Invalid(()=>Updates.VerifyDigest(asset,null,null)),"digest must be present and complete");
   check(Invalid(()=>Updates.VerifyDigest(asset,hash,new string('b',64)))&&Invalid(()=>Updates.VerifyDigest(asset,"b","b")),"manifest and digest mismatch");
   check(Updates.DownloadHost(new Uri("https://release-assets.githubusercontent.com/file")),"asset CDN");
   foreach(string url in new[]{"http://github.com","https://github.com.example.org","https://github.com:444","https://user@github.com"})
    check(!Updates.DownloadHost(new Uri(url)),"reject "+url);
   check(MainWindow.NeedsWelcome(false,false,false),"welcome on normal launch");
   check(!MainWindow.NeedsWelcome(true,false,false)&&!MainWindow.NeedsWelcome(false,true,false)&&!MainWindow.NeedsWelcome(false,false,true),"skip login, recovery and repeat");
   check(MainWindow.CompareRelease(new Version(2,9,20,0),new Version(2,9,20,1))=="2.9.20   →   2.9.20.1","release comparison");
   using(var a=new MainWindow(true)){
    using(var card=new MainWindow.MessageCard(a,true,false,"Confirm","Continue?","Reset")){
     check(card.ActiveControl==card.CancelButton&&card.AcceptButton==null,"confirmation defaults to cancel");
    }
    using(var intro=new MainWindow.MessageCard(a,false,true,"","",null)){
     check(intro.Region!=null&&intro.ActiveControl==intro.AcceptButton,"welcome keyboard entry");
    }
    using(var extra=a.CreateExtras()){
     int switches=0;
     foreach(Control c in extra.Controls)if(c is CheckBox && !String.IsNullOrEmpty(c.AccessibleDescription))switches++;
     check(switches==3&&extra.CancelButton!=null,"extra options switches and keyboard close");
    }
    var handle=a.Handle;
    var flags=BindingFlags.Instance|BindingFlags.NonPublic;
    var t=a.GetType();
    check(t.GetField("menu",flags).GetValue(a)==null,"tray menu deferred");
    using(var fresh=new MainWindow(true)){
     check(t.GetField("leftFormat",flags).GetValue(fresh)==null&&t.GetField("centerFormat",flags).GetValue(fresh)==null,"text formats deferred");
     var schedule=t.GetMethod("ScheduleStartupUpdate",flags);
     var scheduled=t.GetField("startupUpdate",flags);
     schedule.Invoke(fresh,null);
     check(scheduled.GetValue(fresh)==null,"automatic check off by default");
     t.GetField("autoUpdate",flags).SetValue(fresh,true);
     t.GetField("safe",flags).SetValue(fresh,true);
     schedule.Invoke(fresh,null);
     check(scheduled.GetValue(fresh)==null,"no startup update in safe mode");
     t.GetField("safe",flags).SetValue(fresh,false);
     schedule.Invoke(fresh,null);
     var deferred=(Timer)scheduled.GetValue(fresh);
     schedule.Invoke(fresh,null);
     check(deferred.Enabled&&deferred.Interval==60000&&scheduled.GetValue(fresh)==deferred,"one minute single update timer");
     t.GetMethod("CheckUpdates",flags).Invoke(fresh,new object[]{false});
     check(scheduled.GetValue(fresh)==null&&!deferred.Enabled,"manual update cancels queued check");
     schedule.Invoke(fresh,null);
     t.GetMethod("StartupUpdateDue",flags).Invoke(fresh,new object[]{scheduled.GetValue(fresh),EventArgs.Empty});
     check(scheduled.GetValue(fresh)==null,"startup update fires once");
     using(var request=new System.Threading.CancellationTokenSource()){
      var activeRequest=t.GetField("automaticLookup",flags);
      activeRequest.SetValue(fresh,request);
      t.GetMethod("Option",flags).Invoke(fresh,new object[]{20});
      check(request.IsCancellationRequested,"turning off automatic updates cancels current automatic request");
      activeRequest.SetValue(fresh,null);
     }
    }
    check(Preferences.SelectedMode(false,false,true)&&!MainWindow.DefaultOptions()[4],"early default does not enable sign-in");
    check(!Preferences.SelectedMode(true,false,true)&&Preferences.SelectedMode(true,true,false),"existing registration takes precedence");
    check(!Preferences.SelectedMode(false,false,false),"explicit normal preference retained");
    string modeChanges="";
    Preferences.SelectMode(false,false,v=>modeChanges+="task",v=>modeChanges+=v?"early":"normal");
    check(modeChanges=="normal","inactive mode preference never registers startup");
    modeChanges="";
    try{Preferences.SelectMode(true,true,v=>modeChanges+=v?"E":"N",v=>{throw new IOException();});}catch(IOException){}
    check(modeChanges=="EN","restore previous mode on preference write error");
    string order="";
   UserSignIn.SwitchMode(false,()=>order+="C",()=>{order+="V";return true;},()=>order+="R",()=>order+="U");
   check(order=="CVR","startup replacement verified before removal");
   order="";
   try{UserSignIn.SwitchMode(false,()=>order+="C",()=>false,()=>order+="R",()=>order+="U");}catch(IOException){}
   check(order=="CU","failed validation preserves previous sign-in method");
   order="";
   try{UserSignIn.SwitchMode(false,()=>order+="C",()=>true,()=>{throw new IOException();},()=>order+="U");}catch(IOException){}
   check(order=="CU","failed previous registration removal rolls back new one");
   order="";
   try{UserSignIn.SwitchMode(true,()=>order+="C",()=>false,()=>order+="R",()=>order+="U");}catch(IOException){}
   check(order=="","existing registration is not removed on validation failure");
   var times=new LaunchTimes();
    check(LaunchTimes.SinceLogon(50000,10000)==4&&LaunchTimes.SinceLogon(1,2)==-1&&LaunchTimes.SinceLogon(1,0)==-1,"session delay and invalid clocks");
    times.Connected();
    check(times.ReadyMs==-1&&LaunchTimes.Format(-1)=="—","unknown startup measurements");
    times.ClientStarted();times.Connected();
    var firstReady=times.ReadyMs;
    times.Connected();
    check(firstReady>=0&&times.ReadyMs==firstReady,"initial connection time retained");
    var live=new LaunchTimes();
    live.ClientStarted();a.launchTimes=live;
    using(var panel=new MainWindow.AboutPanel(a)){
     var startup=(string[])panel.GetType().GetField("startup",flags).GetValue(panel);
     check(startup[2].EndsWith("—"),"first connection pending in open About");
     live.Connected();
     check(startup[2].EndsWith(LaunchTimes.Format(live.ReadyMs)),"open About updates on connection");
    }
    check(typeof(LaunchTimes).GetField("ConnectionMeasured",flags).GetValue(live)==null,"About unsubscribes on close");
    a.launchTimes=times;
    using(var info=new MainWindow.AboutPanel(a)){
     check(info.FormBorderStyle==FormBorderStyle.None&&info.CancelButton!=null,"themed about and close");
     for(int i=1;i<=4;i++){
      info.SelectTab(i);
      check(((TextBox)info.Controls[5]).Text.Length>40,"read notice "+i);
     }
    }
    using(var nav=new MainWindow(true)){
     using(nav.Preview("settings",1)){}
     t.GetField("motion",flags).SetValue(nav,true);
     ((bool[])t.GetField("opts",flags).GetValue(nav))[6]=true;
     t.GetMethod("Option",flags).Invoke(nav,new object[]{9});
     t.GetMethod("Page",flags).Invoke(nav,new object[]{false});
     nav.AdvancePage(.25f);
     check((float)t.GetField("page",flags).GetValue(nav)>=.5f&&(bool)t.GetField("optionsPage",flags).GetValue(nav),"privacy stays visible while leaving");
     t.GetField("motion",flags).SetValue(nav,false);
     t.GetMethod("Page",flags).Invoke(nav,new object[]{false});
     nav.AdvancePage(1);
     check((float)t.GetField("page",flags).GetValue(nav)==0&&!(bool)t.GetField("optionsPage",flags).GetValue(nav),"home clears privacy");
    }
    t.GetMethod("BuildMenu",flags).Invoke(a,null);
    var menu=(ContextMenuStrip)t.GetField("menu",flags).GetValue(a);
    t.GetMethod("BuildMenu",flags).Invoke(a,null);
    check(t.GetField("menu",flags).GetValue(a)==menu&&menu.Items.Count==10,"reuse tray menu");
    t.GetField("english",flags).SetValue(a,true);
    t.GetMethod("SetLabels",flags).Invoke(a,null);
    check(menu.Items.Count==10&&menu.Items[6].Text=="Settings"&&menu.Items[7].Text=="About","tray shortcuts and language");
    check(MainWindow.TrayLaunch(true,false,true)&&!MainWindow.TrayLaunch(true,true,true)&&!MainWindow.TrayLaunch(false,false,true)&&!MainWindow.TrayLaunch(true,false,false),"tray startup respects login, recovery, background preference");
    check(Notice.HoldMs==2000&&Notice.Ease(0)==0&&Notice.Ease(1)==1&&Notice.Ease(.5)>.5,"notification duration and easing");
    using(var card=new Notice(()=>{})){
     card.Present("vibeport",true,1);
     check(!((Timer)typeof(Notice).GetField("timer",flags).GetValue(card)).Enabled,"hidden notification timer stopped");
     int shortHeight=card.Height;
     card.Present(new string('w',140),true,2);
     check(card.Height>=shortHeight&&card.Height<=Screen.FromPoint(Cursor.Position).WorkingArea.Height,"long notification fits");
     card.Present("vibeport",true);
     check(!card.Visible&&card.AccessibleName.EndsWith("vibeport"),"notification layout without activation");
    }
    using(var mini=new MainWindow.MiniPanel(a)){
     check(mini.Region==null,"square Mini");
     check(mini.Controls.Count==6&&!mini.Visible,"mini controls");
     mini.Sync();
     check(!((Timer)mini.GetType().GetField("clock",flags).GetValue(mini)).Enabled,"hidden Mini clock stopped");
     check(mini.GetType().GetField("fade",flags).GetValue(mini)==null,"Mini hover timer lazy");
    }
    using(a.Preview("active",1)){}
    var cache=(System.Collections.IDictionary)t.GetField("fonts",flags).GetValue(a);
    check(cache.Count>0,"paint warms font cache");
    t.GetMethod("SuspendDrawing",flags).Invoke(a,null);
    t.GetMethod("SuspendDrawing",flags).Invoke(a,null);
    check(cache.Count==0&&t.GetField("textBrush",flags).GetValue(a)==null&&t.GetField("stillKnot",flags).GetValue(a)==null,"suspend releases drawing resources twice");
    using(a.Preview("active",1))check(cache.Count>0,"restore repopulates drawing resources");
    t.GetMethod("DropArt",flags).Invoke(a,null);
    check(t.GetField("waves",flags).GetValue(a)==null&&t.GetField("knot",flags).GetValue(a)==null,"hidden bitmap release");
    t.GetField("lite",flags).SetValue(a,true);
    using(a.Preview("home",1))check(t.GetField("waves",flags).GetValue(a)==null&&!(bool)t.GetProperty("Moving",flags).GetValue(a,null),"lite mode no waves or animation");
    var changed=t.GetField("changed",flags);
    var req=t.GetField("requested",flags);
    var queued=t.GetField("queuedNetwork",flags);
    req.SetValue(a,true);
    for(int i=0;i<100;i++)t.GetMethod("NetworkEvent",flags).Invoke(a,null);
    check((int)queued.GetValue(a)==1,"network change coalesced");
    Application.DoEvents();
    check((bool)changed.GetValue(a)&&(int)queued.GetValue(a)==0,"network change dispatched");
    changed.SetValue(a,false);
    foreach(var mode in new[]{PowerModes.Suspend,PowerModes.Resume}){
     t.GetMethod("Resumed",flags).Invoke(a,new object[]{null,new PowerModeChangedEventArgs(mode)});
     Application.DoEvents();check((bool)changed.GetValue(a)==(mode==PowerModes.Resume),"power signal "+mode);
    }
    req.SetValue(a,false);
   }
  }
 }
}
