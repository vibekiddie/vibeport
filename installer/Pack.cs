using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Collections.Generic;

class Pack {
 const string stem="vibeport-2.9.20-", msi="out\\vibeport.msi";
 static readonly string[] files=Setup.PayloadFiles;
 static dynamic engine,db;
 static string Hash(string f){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(File.ReadAllBytes(f))).Replace("-","");}
 static void Sql(string s){
  try{dynamic v=db.OpenView(s); v.Execute();v.Close();}
  catch{Console.WriteLine(s);throw;}
 }
 static void Table(string t,string cols,string key){Sql("CREATE TABLE "+t+" ("+cols+" PRIMARY KEY "+key+")");}
 static void Row(string t,string columns,params object[] args){
  Sql("INSERT INTO "+t+" ("+columns+") VALUES ("+string.Join(",",args.Select(x=>x is string?"'"+x.ToString().Replace("'","''")+"'":x.ToString()))+")");
 }
 static void StreamRow(string t,string name,string path){
  dynamic r=engine.CreateRecord(2); r.StringData[1]=name; r.SetStream(2,Path.GetFullPath(path));
  dynamic v=db.OpenView("INSERT INTO "+t+" (Name,Data) VALUES (?,?)");v.Execute(r);v.Close();
 }
 [System.Runtime.InteropServices.DllImport("msi.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
 static extern uint MsiOpenDatabase(string path,IntPtr mode,out uint dbHandle);
 [System.Runtime.InteropServices.DllImport("msi.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
 static extern uint MsiDatabaseOpenView(uint dbHandle,string query,out uint view);
 [System.Runtime.InteropServices.DllImport("msi.dll")] static extern uint MsiViewExecute(uint view,uint record);
 [System.Runtime.InteropServices.DllImport("msi.dll")] static extern uint MsiViewFetch(uint view,out uint record);
 [System.Runtime.InteropServices.DllImport("msi.dll")] static extern uint MsiRecordReadStream(uint row,uint field,byte[] b,ref uint size);
 [System.Runtime.InteropServices.DllImport("msi.dll")] static extern uint MsiCloseHandle(uint handle);
 static void CheckDatabase(string path){
  dynamic installer=Activator.CreateInstance(Type.GetTypeFromProgID("WindowsInstaller.Installer"));
  dynamic data=installer.OpenDatabase(Path.GetFullPath(path),0);
  dynamic view=data.OpenView("SELECT File,FileName,FileSize FROM File ORDER BY Sequence");view.Execute();
  for(int i=0;i<files.Length;i++){
   dynamic row=view.Fetch();
   if(row==null || row.StringData[1]!="F"+i || !((string)row.StringData[2]).EndsWith(Path.GetFileName(files[i])) || row.IntegerData[3]!=new FileInfo(files[i]).Length)throw new Exception("MSI File mismatch "+i);
  }
  if(view.Fetch()!=null)throw new Exception("Extra MSI files");
  view.Close();
  if(files[13]!="VibeportService.exe")throw new Exception("Service payload missing");
  foreach(string sql in new[]{"SELECT Component FROM Component WHERE Component='C2' AND Attributes=384","SELECT Name FROM ServiceInstall WHERE Component_='C13' AND Name='VibeportNetwork' AND Arguments='--service' AND StartType=3","SELECT Name FROM ServiceControl WHERE Component_='C13' AND Event=162 AND Wait=1","SELECT LockObject FROM MsiLockPermissionsEx WHERE LockObject='Network' AND SDDLText='D:(A;;GA;;;SY)(A;;GA;;;BA)(A;;LCRP;;;IU)'"}){
   view=data.OpenView(sql);view.Execute();if(view.Fetch()==null)throw new Exception("Service registration missing");view.Close();
  }
  Console.WriteLine("Service install / stop / removal plan OK");
  if(files[12]!="Remove.exe")throw new Exception("Removal client ID mismatch");
  foreach(string sql in new[]{"SELECT Property FROM Property WHERE Property='ARPSYSTEMCOMPONENT' AND Value='1'",
    "SELECT Registry FROM Registry WHERE Root=2 AND Component_='C12' AND Name='UninstallString' AND Value='\"[#F12]\"'",
    "SELECT Directory_ FROM Component WHERE Component='C12' AND Directory_='APPDIR'",
    "SELECT Action FROM InstallExecuteSequence WHERE Action='WriteRegistryValues'",
    "SELECT Action FROM InstallExecuteSequence WHERE Action='RemoveRegistryValues'"}){
    view=data.OpenView(sql);view.Execute();if(view.Fetch()==null)throw new Exception("Uninstall registration missing: "+sql);view.Close();
  }
  Console.WriteLine("5 uninstall registration checks OK");
  uint h=0,v=0,r=0;
  try{
   if(MsiOpenDatabase(Path.GetFullPath(path),IntPtr.Zero,out h)!=0||MsiDatabaseOpenView(h,"SELECT Data FROM _Streams WHERE Name='app.cab'",out v)!=0||MsiViewExecute(v,0)!=0||MsiViewFetch(v,out r)!=0)throw new Exception("MSI stream");
   byte[] expected=File.ReadAllBytes("out\\app.cab");
   uint size=(uint)expected.Length+1;
   byte[] actual=new byte[size];
   if(MsiRecordReadStream(r,1,actual,ref size)!=0||size!=expected.Length||!actual.Take((int)size).SequenceEqual(expected))throw new Exception("Embedded CAB content");
  }finally{MsiCloseHandle(r);MsiCloseHandle(v);MsiCloseHandle(h);}
  Console.WriteLine("MSI file table and embedded cabinet OK");
 }
 static void Build(){
  if(Hash(files[1])!="6110BFA44667405179C3E15E12AF1B62037E447ED59B054B19042032995E6C7E"||Hash(files[2])!="E69B5BA3F0CD6CFB2983E442636E7F0B342B61B15264B0328317D4559C82CF50")throw new Exception("WinDivert hash");
  string ddf=@".OPTION EXPLICIT
.Set CabinetNameTemplate=app.cab
.Set DiskDirectory1=out
.Set Cabinet=on
.Set Compress=on
.Set CompressionType=MSZIP
.Set MaxDiskSize=0
.Set InfFileName=out\app.inf
.Set RptFileName=out\app.rpt
";
  for(int i=0;i<files.Length;i++)ddf+=files[i]+" F"+i+"\r\n";
  File.WriteAllText("out\\app.ddf",ddf,Encoding.ASCII);
  using(var p=Process.Start(Path.Combine(Environment.SystemDirectory,"makecab.exe"),"/F out\\app.ddf")){p.WaitForExit();if(p.ExitCode!=0)throw new Exception("CAB");}
  engine=Activator.CreateInstance(Type.GetTypeFromProgID("WindowsInstaller.Installer"));
  db=engine.OpenDatabase(Path.GetFullPath(msi),3);
  dynamic info=db.SummaryInformation[20];
  info.Property[2]="Installation Database";info.Property[3]="vibeport";info.Property[4]="vibekiddie";
  info.Property[7]="x64;1033";info.Property[9]=Guid.NewGuid().ToString("B").ToUpperInvariant();
  info.Property[14]=500; info.Property[15]=2; info.Persist();
  Table("Property","Property CHAR(72) NOT NULL, Value CHAR(0) NOT NULL","Property");
  foreach(string pair in new[]{"ProductCode="+Setup.Id,"UpgradeCode={8C02EA2B-040F-4F19-8D9A-1705F9925E09}","ProductName=vibeport","ProductVersion=2.9.20","Manufacturer=vibekiddie","ProductLanguage=1033","ALLUSERS=1","ARPSYSTEMCOMPONENT=1","ARPNOMODIFY=1","ARPNOREPAIR=1","ARPPRODUCTICON=app.ico","SecureCustomProperties=DESKTOPLINK"}){
   string[] kv=pair.Split('=');Row("Property","Property,Value",kv[0],kv[1]);
  }
  Table("Icon","Name CHAR(72) NOT NULL, Data OBJECT NOT NULL","Name");StreamRow("Icon","app.ico","src\\vibeport.ico");
  Table("Directory","Directory CHAR(72) NOT NULL, Directory_Parent CHAR(72), DefaultDir CHAR(255) NOT NULL","Directory");
  Row("Directory","Directory,DefaultDir","TARGETDIR","SourceDir");
  foreach(string d in new[]{"ProgramFiles64Folder","ProgramMenuFolder","DesktopFolder"})Row("Directory","Directory,Directory_Parent,DefaultDir",d,"TARGETDIR",".");
  Row("Directory","Directory,Directory_Parent,DefaultDir","APPDIR","ProgramFiles64Folder","vibeport");
  Row("Directory","Directory,Directory_Parent,DefaultDir","DOCS","APPDIR","docs");
  Table("Feature","Feature CHAR(38) NOT NULL, Feature_Parent CHAR(38), Title CHAR(64), Description CHAR(255), Display SHORT, Level SHORT NOT NULL, Directory_ CHAR(72), Attributes SHORT NOT NULL","Feature");
  Row("Feature","Feature,Title,Display,Level,Attributes","Core","vibeport",1,1,0);
  Table("Component","Component CHAR(72) NOT NULL, ComponentId CHAR(38), Directory_ CHAR(72) NOT NULL, Attributes SHORT NOT NULL, Condition CHAR(255), KeyPath CHAR(72)","Component");
  Table("FeatureComponents","Feature_ CHAR(38) NOT NULL, Component_ CHAR(72) NOT NULL","Feature_,Component_");
  Table("File","File CHAR(72) NOT NULL, Component_ CHAR(72) NOT NULL, FileName CHAR(255) NOT NULL, FileSize LONG NOT NULL, Version CHAR(72), Language CHAR(20), Attributes SHORT, Sequence SHORT NOT NULL","File");
  for(int i=0;i<files.Length;i++){
   string n=Path.GetFileName(files[i]),key="F"+i;
   Row("Component","Component,ComponentId,Directory_,Attributes,KeyPath","C"+i,"{B167A764-B59F-4A26-A751-0A678F0A"+i.ToString("D4")+"}",Path.GetDirectoryName(files[i])=="docs"?"DOCS":"APPDIR",i==2?384:256,key);
   Row("FeatureComponents","Feature_,Component_","Core","C"+i);
   Row("File","File,Component_,FileName,FileSize,Attributes,Sequence",key,"C"+i,(Path.GetFileNameWithoutExtension(n).Length>8?"VP"+i+Path.GetExtension(n)+"|":"")+n,new FileInfo(files[i]).Length,512,i+1);
  }
  Table("ServiceInstall","ServiceInstall CHAR(72) NOT NULL, Name CHAR(255) NOT NULL, DisplayName CHAR(255), ServiceType LONG NOT NULL, StartType LONG NOT NULL, ErrorControl LONG NOT NULL, LoadOrderGroup CHAR(255), Dependencies CHAR(255), StartName CHAR(255), Password CHAR(255), Arguments CHAR(255), Component_ CHAR(72) NOT NULL, Description CHAR(255)","ServiceInstall");
  Row("ServiceInstall","ServiceInstall,Name,DisplayName,ServiceType,StartType,ErrorControl,Arguments,Component_,Description","Network","VibeportNetwork","vibeport Network",16,3,32769,"--service","C13","Handles network connections only while the local vibeport client is connected.");
  Table("ServiceControl","ServiceControl CHAR(72) NOT NULL, Name CHAR(255) NOT NULL, Event SHORT NOT NULL, Arguments CHAR(255), Wait SHORT, Component_ CHAR(72) NOT NULL","ServiceControl");
  Row("ServiceControl","ServiceControl,Name,Event,Wait,Component_","Network","VibeportNetwork",162,1,"C13");
  Table("MsiLockPermissionsEx","MsiLockPermissionsEx CHAR(72) NOT NULL, LockObject CHAR(72) NOT NULL, `Table` CHAR(32) NOT NULL, SDDLText CHAR(0) NOT NULL, `Condition` CHAR(255)","MsiLockPermissionsEx");
  Row("MsiLockPermissionsEx","MsiLockPermissionsEx,LockObject,`Table`,SDDLText","StartNetwork","Network","ServiceInstall","D:(A;;GA;;;SY)(A;;GA;;;BA)(A;;LCRP;;;IU)");
  Table("Registry","Registry CHAR(72) NOT NULL, Root SHORT NOT NULL, `Key` CHAR(255) NOT NULL, Name CHAR(255), Value CHAR(0), Component_ CHAR(72) NOT NULL","Registry");
  const string arp=@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\vibeport";
  foreach(string entry in new[]{"DisplayName=vibeport","DisplayVersion=2.9.20","Publisher=vibekiddie","InstallLocation=[APPDIR]","DisplayIcon=[#F0],0","UninstallString=\"[#F12]\"","NoModify=#1","NoRepair=#1"}){
   string[] kv=entry.Split('=');
   Row("Registry","Registry,Root,`Key`,Name,Value,Component_","Arp"+kv[0],2,arp,kv[0],kv[1],"C12");
  }
  Table("Shortcut","Shortcut CHAR(72) NOT NULL, Directory_ CHAR(72) NOT NULL, Name CHAR(128) NOT NULL, Component_ CHAR(72) NOT NULL, Target CHAR(72) NOT NULL, Arguments CHAR(255), Description CHAR(255), Hotkey SHORT, Icon_ CHAR(72), IconIndex SHORT, ShowCmd SHORT, WkDir CHAR(72)","Shortcut");
  Row("Component","Component,ComponentId,Directory_,Attributes,Condition","Desk","{2E16AEF9-51E9-4196-8F61-7C149BECD383}","APPDIR",256,"DESKTOPLINK=1");
  Row("FeatureComponents","Feature_,Component_","Core","Desk");
  foreach(string d in new[]{"ProgramMenuFolder","DesktopFolder"})Row("Shortcut","Shortcut,Directory_,Name,Component_,Target,WkDir",d,d,"vibeport",d=="DesktopFolder"?"Desk":"C0","[#F0]","APPDIR");
  Table("Media","DiskId SHORT NOT NULL, LastSequence SHORT NOT NULL, DiskPrompt CHAR(64), Cabinet CHAR(255), VolumeLabel CHAR(32), Source CHAR(72)","DiskId");
  Row("Media","DiskId,LastSequence,Cabinet",1,files.Length,"#app.cab");
  StreamRow("_Streams","app.cab","out\\app.cab");
  Table("InstallExecuteSequence","Action CHAR(72) NOT NULL, Condition CHAR(255), Sequence SHORT","Action");
  int seq=100;
  foreach(string a in "CostInitialize FileCost CostFinalize InstallValidate InstallInitialize ProcessComponents UnpublishFeatures StopServices DeleteServices RemoveRegistryValues RemoveShortcuts RemoveFiles InstallFiles CreateShortcuts WriteRegistryValues InstallServices StartServices RegisterUser RegisterProduct PublishFeatures PublishProduct InstallFinalize".Split(' ')){
   Row("InstallExecuteSequence","Action,Sequence",a,seq);seq+=100;
  }
  Table("AdminExecuteSequence","Action CHAR(72) NOT NULL, Condition CHAR(255), Sequence SHORT NOT NULL","Action");
  seq=100;
  foreach(string a in "CostInitialize FileCost CostFinalize InstallValidate InstallInitialize InstallAdminPackage InstallFiles InstallFinalize".Split(' ')){
   Row("AdminExecuteSequence","Action,Sequence",a,seq);seq+=100;
  }
  db.Commit();
  File.WriteAllLines("out\\files.sha256",files.Select(f=>Hash(f)+"  "+f));
 }
 static void Archive(string type,IEnumerable<string> paths){
  string name=stem+type;
  using(var z=new ZipArchive(File.Create("out\\"+name+".zip"),ZipArchiveMode.Create)){
   foreach(string f in paths)z.CreateEntryFromFile(f,name+"/"+f.Replace('\\','/'));
  }
 }
 [STAThread] static void Main(string[] args){
  if(args.Length==0){Build();return;}
  if(Setup.CompletionCode(false,false,false,false,false)!=1||
     Setup.CompletionCode(true,false,false,false,false)!=1||
     Setup.CompletionCode(true,false,false,true,false)!=3010||
     Setup.CompletionCode(true,true,true,true,false)!=44||
     Setup.CompletionCode(true,true,false,false,false)!=43||
     Setup.CompletionCode(true,false,false,false,true)!=42)
   throw new Exception("Setup completion protocol");
  if(Setup.UpdateExitCode(42)!=0||Setup.UpdateExitCode(3010)!=3010||Setup.UpdateExitCode(1223)!=1223||
     Setup.UpdateExitCode(0)!=1||Setup.UpdateExitCode(1)!=1||Setup.UpdateExitCode(43)!=1)
   throw new Exception("Update result mapping");
  Console.WriteLine("12 setup completion checks OK");
  int end=-1;
  if(Setup.Transaction(()=>0,()=>{},state=>{end=state;return 0;})!=0||end!=1)throw new Exception("Commit failed");
  foreach(int scenario in new[]{1,2,3,4}){
   end=-1;
   try{
    Setup.Transaction(()=>{if(scenario==1)throw new IOException();return scenario==2?1603:0;},
      ()=>{throw new IOException("bad package");},state=>{end=state;return scenario==4?1603:0;});
    throw new Exception("Expected rollback");
   }catch(IOException error){
    if(end!=0||error.Message.Contains("doğrulanamadı")!=(scenario==4))throw;
   }
  }
  if(Setup.Transaction(()=>3010,()=>{},state=>0)!=3010)throw new Exception("Reboot lost");
  Console.WriteLine("6 transaction simulations OK");
  string check="out\\check-"+Guid.NewGuid().ToString("N");
  Directory.CreateDirectory(check);
  string extracted=check+"\\payload.msi";
  var release=System.Reflection.Assembly.Load(File.ReadAllBytes("out\\"+stem+"Setup.exe"));
  using(var input=release.GetManifestResourceStream("payload"))
  using(var output=File.Create(extracted))input.CopyTo(output);
  using(var checks=new StreamReader(release.GetManifestResourceStream("checks")))Setup.CheckList(Environment.CurrentDirectory,checks);
  Setup.Verify(extracted);
  File.Delete(extracted);
  Setup.Extract(extracted);
  Setup.Verify(msi);
  var removed=new List<string>();
  Setup.ClearPreferences(false,removed.Add);
  if(removed.Count!=0)throw new Exception("Unexpected preference deletion");
  Setup.ClearPreferences(true,removed.Add);
  if(removed.Count()!=19||removed.Distinct().Count()!=19||!removed.Contains("EarlyStart")||!removed.Contains("LastCheck")||!removed.Contains("WindowPosition")||removed.Contains("Other"))throw new Exception("Preference cleanup scope");
  Console.WriteLine("Preference retention / opt-in deletion OK");
  string app=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"vibeport","vibeport.exe");
  if(!Setup.MatchesLogin(app,"--login")||Setup.MatchesLogin(app,"--other")||Setup.MatchesLogin(app+".other","--login"))throw new Exception("Task ownership");
  Console.WriteLine("3 login cleanup checks OK");
  if(!Setup.OldAction(Setup.OldExe,"--login")||Setup.OldAction(Setup.OldExe,"--other")||Setup.OldAction("other.exe","--login")||
     !Setup.OldRun("\""+Setup.OldExe+"\" --login")||Setup.OldRun("\""+Setup.OldExe+"\" --login extra"))throw new Exception("Legacy action mismatch");
  if(!Setup.CanDefer(Setup.OldHome,"WinDivert64.sys",5)||!Setup.CanDefer(Setup.OldHome,"WinDivert64.sys",32)||Setup.CanDefer("other","WinDivert64.sys",5)||Setup.CanDefer(Setup.OldHome,"other",5)||Setup.CanDefer(Setup.OldHome,"WinDivert64.sys",2))throw new Exception("Deferred file scope");
  Console.WriteLine("5 legacy login and 5 locked file checks OK");
  Setup.CheckFiles(Environment.CurrentDirectory);
  string list=File.ReadAllText("out\\files.sha256");
  foreach(string bad in new[]{"",list+list,list.Replace("vibeport.exe","..\\other.exe"),"XX"+list.Substring(2),list.Replace("WinDivert.dll","vibeport.exe")}){
   try{Setup.CheckList(Environment.CurrentDirectory,new StringReader(bad));throw new Exception("Invalid manifest accepted");}
   catch(InvalidDataException){}
  }
  Console.WriteLine("5 malformed manifest tests OK");
  if(!Trust.TrustedAddress(new Uri("https://go.microsoft.com/")))throw new Exception("Microsoft address refused");
  foreach(string link in new[]{"http://go.microsoft.com/","https://download.microsoft.com.invalid/","https://user@download.microsoft.com/","https://go.microsoft.com:8080/","file:///C:/download"}){
   if(Trust.TrustedAddress(new Uri(link)))throw new Exception("Invalid download address accepted");
  }
  Console.WriteLine("6 download address tests OK");
  CheckDatabase(msi);
  using(var f=File.OpenWrite(extracted))f.WriteByte(0);
  try{Setup.Verify(extracted);throw new Exception("Accepted damaged file");}catch(InvalidDataException){}
  using(var p=Process.Start(Path.Combine(Environment.SystemDirectory,"expand.exe"),"out\\app.cab -F:* "+check)){p.WaitForExit();if(p.ExitCode!=0)throw new Exception("CAB extract");}
  for(int i=0;i<files.Length;i++){
   string path=check+"\\F"+i;
   if(Hash(path)!=Hash(files[i]))throw new Exception("Mismatch "+path);
   File.Delete(path);
  }
  File.Delete(extracted);Directory.Delete(check);
  string login="\""+app+"\" --login";
  if(!Setup.TransferLogin(false,true,null,login)||Setup.TransferLogin(false,true,login,login)||Setup.TransferLogin(false,false,null,login)||Setup.TransferLogin(true,true,null,login))throw new Exception("Duplicate startup");
  try{Setup.TransferLogin(false,true,"other",login);throw new Exception("Conflict");}catch(IOException){}
  Console.WriteLine("5 startup transfer tests OK");
  if(!Setup.OwnerMatches("SID","DOMAIN\\user","SID","DOMAIN\\user")||
     Setup.OwnerMatches("OTHER","SID","SID","DOMAIN\\user")||
     Setup.OwnerMatches("SID",null,"SID","DOMAIN\\user")||
     Setup.OwnerMatches("SID","OTHER","SID","DOMAIN\\user"))throw new Exception("Task owner");
  Console.WriteLine("4 task ownership checks OK");
  if(!Setup.AutoUpdate(new[]{"--update"})||Setup.AutoUpdate(new string[0])||Setup.AutoUpdate(new[]{"--update","extra"})||Setup.AutoUpdate(new[]{"--install"}))throw new Exception("Update launch flags");
  if(Setup.ParseInstalled("2.9.20")!=Setup.ParseInstalled("2.9.20.0")||Setup.ParseInstalled("2.9.19.10")<=Setup.ParseInstalled("2.9.19.2"))throw new Exception("Version order");
  foreach(string v in new[]{"2.9.19","2.9.19.10","2.9.20.0","2.9.20.1","2.10.0","unknown"}){
   using(var u=new Setup(true,Setup.ParseInstalled(v))){
    u.SetEnglish(true);
    string wanted=v.StartsWith("2.9.19")?"Update":v=="2.9.20.0"?"Repair":"Close";
    if(!u.Controls.Cast<System.Windows.Forms.Control>().Any(c=>c.Text==wanted))throw new Exception("Setup state "+v);
    u.SetEnglish(false);
    if(v=="2.9.19"||v=="2.10.0"){
     u.ShowInTaskbar=false;u.StartPosition=System.Windows.Forms.FormStartPosition.Manual;u.Location=new System.Drawing.Point(-20000,-20000);u.Show();
     using(var bmp=new System.Drawing.Bitmap(u.Width,u.Height)){u.DrawToBitmap(bmp,u.ClientRectangle);bmp.Save(v=="2.9.19"?"out\\update.png":"out\\blocked.png");}
    }
   }
  }
  Console.WriteLine("Version and setup screen checks OK");
  foreach(bool installed in new[]{false,true})
  using(var ui=new Setup(installed))
  using(var b=new System.Drawing.Bitmap(ui.Width,ui.Height)){ui.ShowInTaskbar=false;ui.StartPosition=System.Windows.Forms.FormStartPosition.Manual;ui.Location=new System.Drawing.Point(-20000,-20000);ui.Show();ui.SetEnglish(false);ui.DrawToBitmap(b,new System.Drawing.Rectangle(0,0,b.Width,b.Height));b.Save(installed?"out\\maintenance.png":"out\\preview.png");ui.SetEnglish(true);ui.DrawToBitmap(b,new System.Drawing.Rectangle(0,0,b.Width,b.Height));b.Save(installed?"out\\maintenance-en.png":"out\\preview-en.png");
  if(!ui.Controls.Cast<System.Windows.Forms.Control>().Any(c=>c.Text==(installed?"Repair":"Install")))throw new Exception("English setup");
  ui.SetEnglish(false);if(installed){ui.RemovalScreen();ui.DrawToBitmap(b,new System.Drawing.Rectangle(0,0,b.Width,b.Height));b.Save("out\\uninstall.png");ui.SetEnglish(true);ui.DrawToBitmap(b,new System.Drawing.Rectangle(0,0,b.Width,b.Height));b.Save("out\\uninstall-en.png");if(!ui.Controls.Cast<System.Windows.Forms.Control>().Any(c=>c.Text=="Yes, uninstall"))throw new Exception("English removal");}else{ui.PreviewProgress();ui.DrawToBitmap(b,new System.Drawing.Rectangle(0,0,b.Width,b.Height));b.Save("out\\progress.png");}}
  Console.WriteLine("Payload, corruption check and 15 CAB files OK");
  var portable=files.Where(f=>f!="Remove.exe"&&f!="VibeportService.exe").ToArray();
  File.WriteAllLines("files.sha256",portable.Select(f=>Hash(f)+"  "+f));
  Archive("Portable",portable.Concat(new[]{"files.sha256"}));
  var code=new[]{"src","installer","tests"}.SelectMany(d=>Directory.GetFiles(d,"*.cs",SearchOption.TopDirectoryOnly).Where(f=>Path.GetExtension(f)==".cs"));
  var assets=new[]{"src\\vibeport.ico","src\\vibeport.manifest","installer\\setup.manifest","docs\\RELEASE.md",".github\\ISSUE_TEMPLATE\\bug.yml",".github\\ISSUE_TEMPLATE\\feature.md",".github\\workflows\\windows.yml","build.cmd","build-setup.cmd","Measure.cs",".gitignore",".gitattributes","SECURITY.md"};
  Archive("kaynak",code.Concat(assets).Concat(new[]{"docs\\extras.png","docs\\extras-en.png","docs\\notice1.png","docs\\notice2.png","docs\\cover.png","docs\\active.png","docs\\mini-active.png","docs\\welcome.png","docs\\setup.png","docs\\about0.png","docs\\UPDATE-TEST.md","tools\\ReleaseCheck.cs","tools\\check-release.cmd",".github\\workflows\\release-check.yml"}).Concat(portable.Skip(1)));
  File.WriteAllLines("out\\SHA256SUMS.txt",new[]{"Setup.exe","Portable.zip","kaynak.zip"}.Select(f=>Hash("out\\"+stem+f)+"  "+stem+f));
 }
}
