using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Security.Cryptography;
using Microsoft.Win32;
#if REMOVE_CLIENT
[assembly: AssemblyTitle("vibeport Kaldırma")]
#else
[assembly: AssemblyTitle("vibeport Kurulum")]
#endif
[assembly: AssemblyProduct("vibeport")]
[assembly: AssemblyVersion("2.9.20")]
[assembly: AssemblyFileVersion("2.9.20")]
partial class Setup : Form {
 public const string Id="{11627344-9A9A-4AEC-97EF-A912679C1EE6}";
 [DllImport("msi.dll",CharSet=CharSet.Unicode)] static extern int MsiQueryProductState(string product);
 static readonly string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"vibeport");
 static bool Ready(){return Convert.ToInt32(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full","Release",0))>=528040;}
 static bool Installed(){return MsiQueryProductState(Id)==5;}
 internal static readonly Version PackageVersion=typeof(Setup).Assembly.GetName().Version;
 internal static Version ParseInstalled(string text){
  Version v;
  if(!Version.TryParse(text,out v)||v.Build<0)return null;
  return new Version(v.Major,v.Minor,v.Build,Math.Max(v.Revision,0));
 }
 static Version ReadInstalled(){
  Version v=ParseInstalled(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\vibeport","DisplayVersion",null) as string);
  foreach(string file in new[]{"vibeport.exe","VibeportService.exe","Remove.exe"}){
   string path=Path.Combine(folder,file);
   if(!File.Exists(path))continue;
   RejectLink(folder);RejectLink(path);
   var other=ParseInstalled(FileVersionInfo.GetVersionInfo(path).FileVersion);
   if(other!=null&&(v==null||other>v))v=other;
  }
  return v;
 }
 static string Display(Version v){return v.ToString(v.Revision==0?3:4);}
 readonly Version found;
 bool updating {get{return repair&&found!=null&&found<PackageVersion;}}
 bool blocked {get{return repair&&(found==null||found>PackageVersion);}}
 string Primary {get{return blocked?"Kapat":updating?"Güncelle":repair?"Onar":"Kur";}}
 void GuardVersion(){
  if(!repair||remove)return;
  if(blocked||ReadInstalled()!=found)throw new IOException("Kurulum durumu değişti. Sihirbazı yeniden aç.");
 }
 static bool WindowsOk(){
  int build;return int.TryParse(Convert.ToString(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion","CurrentBuildNumber","")),out build)&&build>=10240&&Environment.Is64BitOperatingSystem;
 }
 public static void Verify(string path){
  using(var h=SHA256.Create())
  using(var input=File.OpenRead(path))
  using(var stream=typeof(Setup).Assembly.GetManifestResourceStream("payload"))
   if(stream==null||!String.Equals(Convert.ToBase64String(h.ComputeHash(input)),Convert.ToBase64String(h.ComputeHash(stream))))throw new InvalidDataException("Paket doğrulanamadı.");
 }
 public static void Extract(string path){
  using(var stream=typeof(Setup).Assembly.GetManifestResourceStream("payload"))
  using(var output=File.Open(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))stream.CopyTo(output);
  Verify(path);
 }
 internal static readonly string[] PayloadFiles={"vibeport.exe","WinDivert.dll","WinDivert64.sys","LICENSE","LICENSE-windivert.txt","README.md","KULLANIM.md","PRIVACY.md","THIRD-PARTY.md","docs\\home.png","docs\\settings.png","docs\\options.png","Remove.exe","VibeportService.exe","CHANGELOG.md"};
 internal static void RejectLink(string path){
  try{
   if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
    throw new IOException("Bağlantılı kurulum yolu kabul edilmiyor. "+Path.GetFileName(path));
  }catch(FileNotFoundException){}catch(DirectoryNotFoundException){}
 }
 internal static void ValidatePaths(string root){
  RejectLink(root);RejectLink(Path.Combine(root,"docs"));
  foreach(string file in PayloadFiles)RejectLink(Path.Combine(root,file));
 }
 internal static void CheckList(string root,TextReader reader){
  ValidatePaths(root);
  using(var h=SHA256.Create()){
   foreach(string name in PayloadFiles){
    string line=reader.ReadLine();
    if(line==null||line.Length!=66+name.Length||line.Substring(64)!="  "+name)throw new InvalidDataException("Dosya listesi geçersiz.");
    string path=Path.Combine(root,name);
    using(var stream=File.OpenRead(path)){
     string actual=BitConverter.ToString(h.ComputeHash(stream)).Replace("-","");
     if(actual!=line.Substring(0,64))throw new InvalidDataException("Dosya doğrulanamadı. Onarımı çalıştır. "+name+" "+FileVersionInfo.GetVersionInfo(path).FileVersion+" → "+typeof(Setup).Assembly.GetName().Version+" ["+actual.Substring(0,8)+" → "+line.Substring(0,8)+"]");
    }
   }
   if(reader.ReadLine()!=null)throw new InvalidDataException("Beklenmeyen dosya kaydı.");
  }
 }
 public static void CheckFiles(string root){
  using(var reader=new StreamReader(typeof(Setup).Assembly.GetManifestResourceStream("checks")))CheckList(root,reader);
 }
 [DllImport("msi.dll")] static extern int MsiSetInternalUI(int level,IntPtr owner);
 [DllImport("msi.dll",CharSet=CharSet.Unicode)] static extern int MsiInstallProduct(string path,string options);
 [DllImport("msi.dll",CharSet=CharSet.Unicode)] static extern int MsiConfigureProductEx(string product,int level,int state,string options);
 [DllImport("msi.dll",CharSet=CharSet.Unicode)] static extern int MsiEnableLog(uint mode,string path,uint attributes);
 delegate int RecordHandler(IntPtr context,uint kind,uint record);
 [DllImport("msi.dll")] static extern int MsiSetExternalUIRecord(RecordHandler callback,uint filter,IntPtr context,out IntPtr previous);
 [DllImport("msi.dll",CharSet=CharSet.Unicode)] static extern int MsiRecordGetString(uint record,uint field,System.Text.StringBuilder value,ref uint length);
 int OnRecord(IntPtr context,uint kind,uint record){
  try{
   var name=new System.Text.StringBuilder(128);uint size=128;
   if(MsiRecordGetString(record,1,name,ref size)==0){
    string action=name.ToString();
    if(action=="InstallFiles"||action=="RemoveFiles"||action=="InstallFinalize")
     BeginInvoke((Action)delegate{if(busy)Step(action=="InstallFinalize"?3:2);});
   }
  }catch(InvalidOperationException){}
  return 1;
 }
 [DllImport("msi.dll",CharSet=CharSet.Unicode)] static extern int MsiBeginTransaction(string name,uint flags,out uint handle,out IntPtr owner);
 [DllImport("msi.dll")] static extern int MsiEndTransaction(int state);
 [DllImport("msi.dll")] static extern int MsiCloseHandle(uint handle);
 [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
 static void VerifyInstalled(){
    CheckFiles(folder);
    string expected="\""+Path.Combine(folder,"Remove.exe")+"\"";
    string registered=Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\vibeport","UninstallString",null) as string;
    if(!String.Equals(registered,expected,StringComparison.OrdinalIgnoreCase))
     throw new IOException("Kaldırma kaydı doğrulanamadı. Bu Setup dosyasını sakla ve Onar seçeneğini kullan.");
 }
 internal static int Transaction(Func<int> install,Action verify,Func<int,int> finish){
  int result;
  try{
   result=install();
   if(result!=0&&result!=3010)throw new System.ComponentModel.Win32Exception(result);
   verify();
  }catch(Exception e){
   int rollback=finish(0);
   throw new IOException((rollback==0?"Güncelleme geri alındı.":"Geri alma doğrulanamadı. Onar seçeneğini kullan.")+"\n"+e.Message,e);
  }
  int code=finish(1);
  if(code!=0&&code!=3010)throw new System.ComponentModel.Win32Exception(code);
  return code==3010?code:result;
 }
 int Upgrade(string msi,string flags){
  GuardVersion();
  const string mode="vamus";
  uint handle;IntPtr owner;
  int error=MsiBeginTransaction("vibeport-"+Guid.NewGuid().ToString("N"),0,out handle,out owner);
  if(error!=0)throw new System.ComponentModel.Win32Exception(error);
  try{
   return Transaction(()=>MsiInstallProduct(msi,flags+"REINSTALL=ALL REINSTALLMODE="+mode),VerifyInstalled,MsiEndTransaction);
  }finally{MsiCloseHandle(handle);if(owner!=IntPtr.Zero)CloseHandle(owner);}
 }
 int Install(string msi,string log,bool shortcut){
  int old=MsiSetInternalUI(2,IntPtr.Zero);
  RecordHandler handler=OnRecord;
  IntPtr previous;
  try{
   MsiEnableLog(7,log,0);
   int hook=MsiSetExternalUIRecord(handler,1u<<8,IntPtr.Zero,out previous);
   if(hook!=0)throw new System.ComponentModel.Win32Exception(hook);
   const string flags="REBOOT=ReallySuppress ";
   if(remove)return MsiConfigureProductEx(Id,0,2,flags+"REMOVE=ALL");
   if(repair)return Upgrade(msi,flags);
   return MsiInstallProduct(msi,flags+(shortcut?"DESKTOPLINK=1":""));
  }finally{
   MsiSetExternalUIRecord(null,0,IntPtr.Zero,out previous);
   GC.KeepAlive(handler);MsiEnableLog(0,null,0);MsiSetInternalUI(old,IntPtr.Zero);
  }
 }
 internal static bool MatchesLogin(string command,string args){
  return String.Equals(command,Path.Combine(folder,"vibeport.exe"),StringComparison.OrdinalIgnoreCase)&&args=="--login";
 }
 internal static bool TransferLogin(bool removing,bool enabled,object current,string expected){
  if(removing||!enabled)return false;
  if(current==null)return true;
  if(!String.Equals(current as string,expected,StringComparison.OrdinalIgnoreCase))throw new IOException("Başka bir başlangıç kaydı var.");
  return false;
 }
 internal static bool OwnerMatches(string principal,string trigger,string sid,string name){
  if(String.IsNullOrWhiteSpace(sid)||String.IsNullOrWhiteSpace(name))return false;
  foreach(var id in new[]{principal,trigger})
   if(!String.Equals(id,sid,StringComparison.OrdinalIgnoreCase)&&!String.Equals(id,name,StringComparison.OrdinalIgnoreCase))return false;
  return true;
 }
 static bool OwnLogin(dynamic def){
  using(var user=System.Security.Principal.WindowsIdentity.GetCurrent())
   return OwnerMatches((string)def.Principal.UserId,(string)def.Triggers[1].UserId,user.User.Value,user.Name);
 }
 static void MigrateLogin(bool removing){
  const string run=@"Software\Microsoft\Windows\CurrentVersion\Run";
  string command="\""+Path.Combine(folder,"vibeport.exe")+"\" --login";
  dynamic scheduler=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
  scheduler.Connect();
  dynamic root=scheduler.GetFolder("\\");
  dynamic task;
  try{task=root.GetTask("vibeport");}
  catch(Exception e){if(e.HResult==unchecked((int)0x80070002))return;throw;}
  dynamic def=task.Definition;
  if(def.Actions.Count!=1 || def.Triggers.Count!=1 || (int)def.Triggers[1].Type!=9)return;
  dynamic action=def.Actions[1];
  if((int)action.Type==0 && MatchesLogin((string)action.Path,(string)action.Arguments)){
   if(!OwnLogin(def))throw new IOException("Başlangıç görevi tanınmadı.");
   if(!removing)using(var k=Registry.CurrentUser.CreateSubKey(run)){
    if(TransferLogin(removing,(bool)task.Enabled,k.GetValue("vibeport"),command))k.SetValue("vibeport",command);
   }
   root.DeleteTask("vibeport",0);
   try{root.GetTask("vibeport");throw new IOException();}catch(Exception e){if(e.HResult!=unchecked((int)0x80070002))throw;}
  }
 }
 internal static readonly string OldHome=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"saweport");
 internal static readonly string OldExe=Path.Combine(OldHome,"saweport.exe");
 internal static bool OldAction(string exe,string args){
  return String.Equals(exe,OldExe,StringComparison.OrdinalIgnoreCase)&&args=="--login";
 }
 internal static bool OldRun(string value){
  return String.Equals(value,"\""+OldExe+"\" --login",StringComparison.OrdinalIgnoreCase);
 }
 static bool Known(string path,params string[] allowed){
  RejectLink(path);
  if(!File.Exists(path))return false;
  using(var h=SHA256.Create())using(var file=File.OpenRead(path))
   return Array.IndexOf(allowed,BitConverter.ToString(h.ComputeHash(file)).Replace("-",""))>=0;
 }
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
 static extern bool MoveFileEx(string path,string destination,int flags);
 internal static bool CanDefer(string dir,string name,int code){
  return dir==OldHome && name=="WinDivert64.sys" && (code==5||code==32||code==33||code==1224);
 }
 internal static void CleanFiles(string dir){
  RejectLink(dir);
  if(!Directory.Exists(dir))return;
  string exe=Path.Combine(dir,"saweport.exe");
  if(!File.Exists(exe))return;
  {
   if(!Known(exe,"A3D30045E8ECD34427F129E02A2268E5EA9DCAB4385F1B08971A1C0155FB3738","D1E8DFA0A9262006FE6AD8E6C770CD5F0235C554320E194ADFA400CAA4D5F3B5"))
    throw new IOException("Eski uygulama sürümü tanınmadı.");
   if(dir==OldHome)foreach(var p in Process.GetProcessesByName("saweport"))using(p){
    try{
     if(!String.Equals(p.MainModule.FileName,exe,StringComparison.OrdinalIgnoreCase))continue;
     if(p.CloseMainWindow()&&p.WaitForExit(1800))continue;
     if(!p.HasExited){p.Kill();if(!p.WaitForExit(5000))throw new IOException();}
    }catch(InvalidOperationException){if(!p.HasExited)throw;}
   }

  }
  string[] names={"WinDivert.dll","WinDivert64.sys","LICENSE-windivert.txt"};
  string[] hashes={"6110BFA44667405179C3E15E12AF1B62037E447ED59B054B19042032995E6C7E","E69B5BA3F0CD6CFB2983E442636E7F0B342B61B15264B0328317D4559C82CF50","E5453B2E71E4C4DCDB89A2539655ADD3A63202521CF3012B768E8BFEDA199312"};
  bool deferred=false;
  for(int i=0;i<names.Length;i++){
   string file=Path.Combine(dir,names[i]);
   if(!Known(file,hashes[i]))continue;
   try{File.Delete(file);}
   catch(Exception e){
    if(!(e is IOException||e is UnauthorizedAccessException)||!CanDefer(dir,names[i],e.HResult&65535))throw;
    RejectLink(dir);
    if(!Known(file,hashes[i])||!MoveFileEx(file,null,4))throw;
    deferred=true;
   }
  }
  File.Delete(exe);
  if(deferred){if(Directory.GetFileSystemEntries(dir).Length==1)MoveFileEx(dir,null,4);}
  else if(Directory.GetFileSystemEntries(dir).Length==0)Directory.Delete(dir,false);
 }
 static void CleanLegacy(){
  RejectLink(OldHome);
  dynamic scheduler=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
  scheduler.Connect();
  dynamic root=scheduler.GetFolder("\\");
  dynamic task=null;
  try{task=root.GetTask("saweport");}
  catch(Exception e){if(e.HResult!=unchecked((int)0x80070002))throw;}
  if(task!=null){
   dynamic def=task.Definition;
   if(def.Actions.Count!=1||def.Triggers.Count!=1||(int)def.Triggers[1].Type!=9||
      (int)def.Actions[1].Type!=0||!OldAction((string)def.Actions[1].Path,(string)def.Actions[1].Arguments))
    throw new IOException("Başlangıç görevi tanınmadı.");
   if(!OwnLogin(def))throw new IOException("Başlangıç görevi tanınmadı.");
   root.DeleteTask("saweport",0);
  }
  using(var k=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run",true)){
   if(k!=null&&OldRun(k.GetValue("saweport") as string))k.DeleteValue("saweport",false);
  }
  CleanFiles(OldHome);
 }
 static void StopInstalled(){
  foreach(var p in Process.GetProcessesByName("vibeport"))using(p){
   try{
    if(!MatchesLogin(p.MainModule.FileName,"--login"))continue;
    System.Threading.EventWaitHandle signal;
    if(System.Threading.EventWaitHandle.TryOpenExisting(@"Local\vibeport.exit."+p.Id,out signal)){
     using(signal)signal.Set();
     if(p.WaitForExit(15000))continue;
     throw new IOException("Devam eden işlem bitmedi. Uygulama korunarak işlem durduruldu.");
    }
    if(p.CloseMainWindow()&&p.WaitForExit(1500))continue;
    if(!p.HasExited)throw new IOException("vibeport kapatılamadı.");
   }catch(InvalidOperationException){if(!p.HasExited)throw;}
  }
 }
 async void Run(object sender,EventArgs e){
  if(done){Close();return;}
  if(busy)return;
  remove=removeOnly||sender==uninstall;
  confirm=false;
  bool shortcut=desktop.Checked,created=false;
  string temp=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"vibeport-"+Guid.NewGuid().ToString("N"));
  string msi=Path.Combine(temp,"vibeport.msi"),net=Path.Combine(temp,"net48.exe");
  try {
   if(!remove){
    using(var svc=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\VibeportNetwork")){
     if(svc!=null){
      string image=(svc.GetValue("ImagePath") as string??"").Trim();
      if(!repair||!String.Equals(image,"\""+Path.Combine(folder,"VibeportService.exe")+"\" --service",StringComparison.OrdinalIgnoreCase))
       throw new IOException("Aynı adlı farklı bir Windows hizmeti var. Kurulum durduruldu.");
     }
    }
   }
   if(!WindowsOk())throw new Exception("Windows 10 veya 11 x64 gerekli.");
   if(!remove&&!File.Exists(Path.Combine(Environment.SystemDirectory,"curl.exe")))throw new Exception("Windows curl.exe eksik. Windows Update ile sistemi güncelleyip tekrar dene.");
   if(remove&&!Installed())throw new IOException("Windows kurulum kaydı bulunamadı.");
   GuardVersion();
   if(repair!=Installed())throw new Exception("Kurulum durumu değişti. Sihirbazı yeniden aç.");
   ValidatePaths(folder);
   if(!remove&&repair){
    string driver=Path.Combine(folder,"WinDivert64.sys");
    if(File.Exists(driver)&&!Known(driver,"E69B5BA3F0CD6CFB2983E442636E7F0B342B61B15264B0328317D4559C82CF50"))
     throw new IOException("Sürücü paketle eşleşmiyor. Yüklü sürümü kaldırıp yeniden kur.");
   }
   if(!repair&&Directory.Exists(folder)&&Directory.GetFileSystemEntries(folder).Length!=0)throw new Exception("Hedef klasör dolu. Önce eski kurulumu kaldır veya klasörü yedekleyip taşı.");
   if(!remove&&!Ready()&&!netConsent){
    netConsent=true;
    status.Text=".NET Framework 4.8 gerekli";
    details.Text="Microsoft yükleyicisi indirilip imzası doğrulanacak.\nİnternet bağlantısı gerekir. Bilgisayar otomatik olarak yeniden başlamaz.";
    info.Text="Microsoft .NET Framework 4.8 lisans koşullarını kabul ediyor musun?";
    desktop.Visible=false;note.Visible=true;note.Text="Koşullar   ·   microsoft.com/useterms";
    uninstall.Text="Vazgeç";uninstall.Visible=true;next.Left=S(325);next.Text="Kabul et ve kur";
    return;
   }
   netConsent=false;
   Working(true);
   if(Directory.Exists(temp))throw new IOException("Geçici klasör zaten var.");
   if(repair){status.Text="vibeport kapatılıyor…";details.Text="Sistem tepsisi kontrol ediliyor.";await Task.Run((Action)StopInstalled);}
   Directory.CreateDirectory(temp);RejectLink(temp);created=true;
   if(!remove&&!Ready()){
    status.Text=".NET Framework kuruluyor…";details.Text="Microsoft yükleyicisi indiriliyor, doğrulanıyor ve çalıştırılıyor.";
    int code=await Task.Run(()=>Trust.Framework(net));
    if(code==3010||code==1641)throw new Exception("Windows’u yeniden başlatıp kurulumu tekrar aç.");
    if(code!=0||!Ready())throw new Exception(".NET kurulumu tamamlanmadı. Microsoft yükleyici kodu "+code);
   }
   status.Text=remove?"vibeport kaldırılıyor…":updating?"vibeport güncelleniyor…":repair?"Dosyalar onarılıyor…":"vibeport kuruluyor…";Step(1);
   string log=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"vibeport-"+Guid.NewGuid().ToString("N")+".log");
   int result=await Task.Run(()=>{
    if(remove)return Install(null,log,false);
    Extract(msi);
    using(File.OpenRead(msi)){
     Verify(msi);
     return Install(msi,log,shortcut);
    }
   });
   if(result==1602)throw new Exception("Kurulum iptal edildi.");
   if(result!=0&&result!=3010){
    if(result==1638)throw new IOException("Önceki sürümü Windows Ayarları üzerinden kaldırıp bu Setup dosyasını tekrar aç.");
    if(result==1618)throw new Exception("Başka bir yükleme sürüyor. Bitmesini bekleyip tekrar dene.");
    throw new Exception("Hata kodu "+result+(File.Exists(log)?"  ·  Kayıt dosyası\n"+log:""));
   }
   if(Installed()==remove)throw new IOException("Windows kurulum kaydı doğrulanamadı. Kurulumu tekrar aç.");
   restart=result==3010;
   if(remove){Step(4);details.Text="Kaldırma işlemi doğrulanıyor.";}
   if(!remove&&!restart){
    Step(4);status.Text="Dosyalar doğrulanıyor…";details.Text="Kurulan dosyalar paketle karşılaştırılıyor.";
    if(!repair)await Task.Run((Action)VerifyInstalled);
   }
   try{File.Delete(log);}catch(IOException){}catch(UnauthorizedAccessException){}
   bool cleanupFailed=false,legacyFailed=false;
   if(!remove&&!restart)try{await Task.Run((Action)CleanLegacy);}catch(Exception){legacyFailed=true;}
   try{await Task.Run(()=>MigrateLogin(remove));}catch(Exception){cleanupFailed=true;}
   done=true;desktop.Visible=false;
   status.Text=restart?"Yeniden başlatma gerekli":remove?"vibeport kaldırıldı":updating?"Güncelleme tamamlandı":repair?"Onarım tamamlandı":"vibeport hazır";
   details.Text=result==3010?"İşlemi tamamlamak için Windows’u yeniden başlat.":remove?"Kurulum sihirbazını kapatabilirsin.":"Başlat menüsünden vibeport’u açabilirsin.";
   if(cleanupFailed)details.Text="Başlangıç tercihi kontrol edilemedi. Ayarları denetle.";
   if(!remove&&!restart){
    launch=!legacyFailed&&!cleanupFailed;
    if(legacyFailed)details.Text="Eski kurulum tamamen temizlenemedi. Eski dosyaları ve görevleri kontrol et.";
    if(!cleanupFailed&&!legacyFailed)details.Text="vibeport açılıyor…";
   }
  }catch(Exception ex){
   netConsent=false;repair=Installed();
   status.Text=remove?"Kaldırma tamamlanmadı":updating?"Güncelleme tamamlanmadı":repair?"Onarım gerekiyor":"Kurulum tamamlanmadı";
   details.Text=ex.Message;
  }
  finally{
   if(created){
    foreach(string file in new[]{msi,net})try{File.Delete(file);}catch(IOException){}catch(UnauthorizedAccessException){}
    try{Directory.Delete(temp,false);}catch(IOException){}catch(UnauthorizedAccessException){}
   }
   if(!netConsent)Working(false);
   if(launch){var finish=new Timer{Interval=1400};finish.Tick+=delegate{finish.Dispose();if(!IsDisposed)Close();};finish.Start();}
   if(done&&restart)info.Text=remove?"İşlemi tamamlamak için Windows’u yeniden başlat.":"Dosyalar Windows yeniden başlatıldığında güncellenecek.";
  }
 }
 bool launch;
 // Keep the parent/child completion protocol separate from public update exit codes.
 internal static int CompletionCode(bool completed,bool removal,bool erase,bool needsRestart,bool open){
  if(!completed)return 1;
  if(removal)return erase?44:43;
  if(needsRestart)return 3010;
  return open?42:1;
 }
 internal static int UpdateExitCode(int completion){
  return completion==42?0:completion==3010||completion==1223?completion:1;
 }
 internal static readonly string[] PreferenceNames={"Dns","Split","Compatible","Quic","Startup","Tray","Motion","Recover","English","Diagnostics","Updates","WindowPosition","LastCheck","Quiet","Delay","Lite","SessionOpen","Welcomed","EarlyStart"};
 internal static void ClearPreferences(bool requested,Action<string> delete){
  if(requested)foreach(string name in PreferenceNames)delete(name);
 }
 static void CompleteRemoval(bool eraseSettings){
  const string run=@"Software\Microsoft\Windows\CurrentVersion\Run";
  string command="\""+Path.Combine(folder,"vibeport.exe")+"\" --login";
  using(var k=Registry.CurrentUser.OpenSubKey(run,true)){
   if(k!=null&&String.Equals(k.GetValue("vibeport") as string,command,StringComparison.OrdinalIgnoreCase))k.DeleteValue("vibeport",false);
  }
  Vibeport.UserSignIn.RemoveEarly();
  if(!eraseSettings)return;
  using(var key=Registry.CurrentUser.OpenSubKey(@"Software\vibeport",true)){
   if(key!=null)ClearPreferences(eraseSettings,name=>key.DeleteValue(name,false));
  }
 }
 static void Complete(int result){
  if(result==42)OpenApp();
  else if(result==43||result==44){
   try{CompleteRemoval(result==44);}
   catch(Exception){MessageBox.Show(Localize("Kaldırma tamamlandı fakat kullanıcı ayarları temizlenemedi.",DefaultEnglish),"vibeport");}
  }
 }
 static void OpenApp(){
  string exe=Path.Combine(folder,"vibeport.exe");
  Process.Start(new ProcessStartInfo(exe){UseShellExecute=false,WorkingDirectory=folder}).Dispose();
 }
 internal static bool AutoUpdate(string[] args){
#if REMOVE_CLIENT
  return false;
#else
  return args.Length==1&&args[0]=="--update";
#endif
 }
 [STAThread] static void Main(string[] args){
  bool auto=AutoUpdate(args);
  bool child=args.Length==1&&(args[0]=="--install"||args[0]=="--apply-update");
  if(auto||child)Environment.ExitCode=1;
  Application.EnableVisualStyles();
  try{
  if(!new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent()).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator)){
   if(args.Length!=0&&!auto)throw new UnauthorizedAccessException("Kurulum için yönetici izni gerekiyor.");
   try{
    using(var elevated=Process.Start(new ProcessStartInfo(Application.ExecutablePath,auto?"--apply-update":"--install"){UseShellExecute=true,Verb="runas"})){
     elevated.WaitForExit();Complete(elevated.ExitCode);if(auto)Environment.ExitCode=UpdateExitCode(elevated.ExitCode);
    }
   }catch(System.ComponentModel.Win32Exception e){if(e.NativeErrorCode!=1223)throw;if(auto)Environment.ExitCode=1223;}
   return;
  }
  bool first;
  using(var mutex=new System.Threading.Mutex(true,@"Local\vibeport-setup-272",out first)){
   if(!first){MessageBox.Show(Localize("Kurulum sihirbazı zaten açık.",DefaultEnglish),"vibeport");return;}
   using(var form=new Setup()){
#if REMOVE_CLIENT
    form.RemovalScreen();
#endif
#if !REMOVE_CLIENT
    if(auto||(args.Length==1&&args[0]=="--apply-update")){
     if(!form.updating||form.blocked){Environment.ExitCode=1;return;}
     form.Shown+=delegate{form.Run(form.next,EventArgs.Empty);};
    }
#endif
    Application.Run(form);
    int result=CompletionCode(form.done,form.remove,form.erase.Checked,form.restart,form.launch);
    if(child)Environment.ExitCode=result;
    else{
     Complete(result);
     if(auto)Environment.ExitCode=UpdateExitCode(result);
    }
   }
  }
  }catch(Exception ex){MessageBox.Show(Localize("Kurulum başlatılamadı. ",DefaultEnglish)+Localize(ex.Message,DefaultEnglish),"vibeport",MessageBoxButtons.OK,MessageBoxIcon.Error);}
 }
}
