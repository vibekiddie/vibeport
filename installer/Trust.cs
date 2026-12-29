using System;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Diagnostics;
static class Trust {
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct FileInfo {public uint size;[MarshalAs(UnmanagedType.LPWStr)]public string name;public IntPtr handle,subject;}
 [StructLayout(LayoutKind.Sequential)]
 struct Data {public uint size;public IntPtr policy,sip;public uint ui,revoke,choice;public IntPtr file;public uint action;public IntPtr state,url;public uint flags,context;public IntPtr settings;}
 [DllImport("wintrust.dll",ExactSpelling=true)]
 static extern int WinVerifyTrust(IntPtr window,ref Guid policy,ref Data data);
 static void VerifyPublisher(string path){
  Guid policy=new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
  FileInfo f=new FileInfo{size=(uint)Marshal.SizeOf(typeof(FileInfo)),name=path};
  Data d=new Data{size=(uint)Marshal.SizeOf(typeof(Data)),ui=2,revoke=1,choice=1,file=Marshal.AllocHGlobal((int)f.size)};
  Marshal.StructureToPtr(f,d.file,false);
  try {
   if(WinVerifyTrust(IntPtr.Zero,ref policy,ref d)!=0)throw new InvalidDataException("Microsoft imzası doğrulanamadı.");
   using(var c=new X509Certificate2(X509Certificate.CreateFromSignedFile(path)))
    if(c.GetNameInfo(X509NameType.SimpleName,false)!="Microsoft Corporation")throw new InvalidDataException("Beklenmeyen yayıncı.");
  } finally {Marshal.DestroyStructure(d.file,typeof(FileInfo));Marshal.FreeHGlobal(d.file);}
 }
 internal static bool TrustedAddress(Uri u){
  return u!=null && u.IsAbsoluteUri && u.Scheme=="https" && u.IsDefaultPort && u.UserInfo.Length==0 &&
   (u.Host=="go.microsoft.com"||u.Host=="download.microsoft.com"||u.Host=="download.visualstudio.microsoft.com"||u.Host=="download.windowsupdate.com");
 }
 public static int Framework(string path){
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  Uri u=new Uri("https://go.microsoft.com/fwlink/?LinkId=2085155");
  var elapsed=Stopwatch.StartNew();
  for(int i=0;i<6;i++){
   if(!TrustedAddress(u))throw new InvalidDataException("Microsoft adresi doğrulanamadı.");
   var r=(HttpWebRequest)WebRequest.Create(u);r.AllowAutoRedirect=false;r.Timeout=30000;r.ReadWriteTimeout=30000;
   using(var res=(HttpWebResponse)r.GetResponse()){
    if((int)res.StatusCode>=300 && (int)res.StatusCode<400){
     string location=res.Headers["Location"];Uri next;
     if(String.IsNullOrWhiteSpace(location)||!Uri.TryCreate(u,location,out next)||!TrustedAddress(next)||next==u)
      throw new InvalidDataException("Microsoft adresi doğrulanamadı.");
     u=next;continue;
    }
    if(res.StatusCode!=HttpStatusCode.OK || res.ContentLength>16000000 || res.ContentLength==0)throw new IOException("İndirme tamamlanamadı.");
    using(var input=res.GetResponseStream())
    using(var output=File.Open(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
     byte[] b=new byte[65536];int n;
     while((n=input.Read(b,0,b.Length))>0){if(elapsed.Elapsed.TotalSeconds>180)throw new TimeoutException("Microsoft yükleyicisi indirilirken süre doldu.");if(output.Length+n>16000000)throw new InvalidDataException();output.Write(b,0,n);}
     if(output.Length==0||(res.ContentLength>=0&&res.ContentLength!=output.Length))throw new InvalidDataException("İndirme tamamlanamadı.");
    }
   }
   using(File.OpenRead(path)){
    VerifyPublisher(path);
    using(var p=Process.Start(new ProcessStartInfo(path,"/q /norestart /ChainingPackage vibeport"){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(path)})){p.WaitForExit();return p.ExitCode;}
   }
  }
  throw new IOException("Microsoft yükleyicisi indirilemedi.");
 }
}
