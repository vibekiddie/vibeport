using System;
using System.IO;
using System.Net;
using System.Runtime.Serialization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Vibeport {
 internal static partial class Updates {
  [DataContract] internal sealed class Asset {
   [DataMember] public string name {get;set;}
   [DataMember] public long size {get;set;}
   [DataMember] public string digest {get;set;}
  }
  internal static string Package(Release r,bool installed){
   return "vibeport-"+r.tag_name.TrimStart('v','V')+(installed?"-Setup.exe":"-Portable.zip");
  }
  internal static Asset Find(Release r,string name,long limit){
   Asset found=null;
   foreach(var item in r.assets??new Asset[0]){
    if(item==null||item.name!=name)continue;
    if(found!=null||item.size<=0||item.size>limit)throw new InvalidDataException();
    found=item;
   }
   if(found==null)throw new InvalidDataException();
   return found;
  }
  internal static string ReferenceHash(string list,string name){
   string hash=null;
   using(var input=new StringReader(list)){
    string line;
    while((line=input.ReadLine())!=null){
     if(line.Length<67||line.Substring(64)!="  "+name)continue;
     if(hash!=null||!Regex.IsMatch(line.Substring(0,64),@"\A[a-fA-F0-9]{64}\z"))throw new InvalidDataException();
     hash=line.Substring(0,64);
    }
   }
   if(hash==null)throw new InvalidDataException();
   return hash;
  }
  internal static bool DownloadHost(Uri uri){
   return uri!=null&&uri.IsAbsoluteUri&&uri.Scheme=="https"&&uri.IsDefaultPort&&uri.UserInfo==""&&
    (uri.Host=="github.com"||uri.Host=="release-assets.githubusercontent.com"||uri.Host=="objects.githubusercontent.com");
  }
  internal static void VerifyDigest(Asset a,string expected,string actual){
   if(a==null||actual==null||!Regex.IsMatch(actual,@"\A[a-fA-F0-9]{64}\z")||
      !String.Equals(actual,expected,StringComparison.OrdinalIgnoreCase)||
      !String.Equals(a.digest,"sha256:"+actual,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
  }
  static string Fetch(Release r,Asset asset,Stream output,CancellationToken ct){
   Uri uri=new Uri("https://github.com/"+Repository+"/releases/download/"+r.tag_name+"/"+asset.name);
   for(int n=0;n<5;n++){
    ct.ThrowIfCancellationRequested();
    if(!DownloadHost(uri))throw new InvalidDataException();
    var req=(HttpWebRequest)WebRequest.Create(uri);
    req.AllowAutoRedirect=false;req.Timeout=15000;req.ReadWriteTimeout=15000;
    req.UseDefaultCredentials=false;req.UserAgent="vibeport/"+Current;
    using(ct.Register(req.Abort))
    using(var res=(HttpWebResponse)req.GetResponse()){
     if((int)res.StatusCode>=300&&(int)res.StatusCode<400){
      string location=res.Headers["Location"];
      Uri next;
      if(String.IsNullOrWhiteSpace(location)||!Uri.TryCreate(uri,location,out next)||!DownloadHost(next)||next==uri)
       throw new InvalidDataException();
      uri=next;continue;
     }
     if(res.StatusCode!=HttpStatusCode.OK||(res.ContentLength>=0&&res.ContentLength!=asset.size))throw new InvalidDataException();
     using(var sha=SHA256.Create())
     using(var src=res.GetResponseStream()){
      byte[] buf=new byte[32768];int len;long total=0;
      while((len=src.Read(buf,0,buf.Length))>0){
       ct.ThrowIfCancellationRequested();
       if((total+=len)>asset.size)throw new InvalidDataException();
       sha.TransformBlock(buf,0,len,buf,0);output.Write(buf,0,len);
      }
      if(total!=asset.size)throw new InvalidDataException();
      sha.TransformFinalBlock(buf,0,0);
      return BitConverter.ToString(sha.Hash).Replace("-","");
     }
    }
   }
   throw new InvalidDataException();
  }
  internal static void VerifyLocal(Stream input,Asset asset,string expected){
   if(input==null||!input.CanRead||!input.CanSeek||asset==null||input.Length!=asset.size||String.IsNullOrEmpty(asset.digest))throw new InvalidDataException();
   input.Position=0;
   using(var sha=SHA256.Create())VerifyDigest(asset,expected,BitConverter.ToString(sha.ComputeHash(input)).Replace("-",""));
  }
  internal static bool StartUpdate(Release release,string directory,string expected,CancellationToken token){
   var version=VersionOf(release);
   if(version<=Current||!ServiceHost.ClientMode)throw new InvalidDataException();
   string name=Package(release,true),path=Path.Combine(directory,name);
   var asset=Find(release,name,67108864);
   if((File.GetAttributes(directory)&FileAttributes.ReparsePoint)!=0||
      (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException();
   using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
    VerifyLocal(file,asset,expected);
    if(System.Reflection.AssemblyName.GetAssemblyName(path).Version!=version)throw new InvalidDataException();
    token.ThrowIfCancellationRequested();
    using(var process=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path,"--update"){
     UseShellExecute=false,WorkingDirectory=directory
    })){
     if(process==null)throw new IOException();
     process.WaitForExit();
     if(process.ExitCode==1223)throw new OperationCanceledException();
     if(process.ExitCode==3010)return true;
     if(process.ExitCode!=0)throw new IOException();
     return false;
    }
   }
  }
  internal static Task<string> Download(Release r,bool installed,string directory,CancellationToken token){
   return Task.Run(()=>{
    if(VersionOf(r)<=Current)throw new InvalidDataException();
    string name=Package(r,installed),dest=Path.Combine(directory,name);
    if(File.Exists(dest))throw new IOException();
    var sum=Find(r,"SHA256SUMS.txt",16384);
    var asset=Find(r,name,67108864);
    using(var limit=CancellationTokenSource.CreateLinkedTokenSource(token))
    using(var data=new MemoryStream()){
     limit.CancelAfter(120000);
     string manifest=Fetch(r,sum,data,limit.Token);VerifyDigest(sum,manifest,manifest);
     data.Position=0;string expected;
     using(var sr=new StreamReader(data))expected=ReferenceHash(sr.ReadToEnd(),name);
     string temp=Path.Combine(directory,".vibeport-"+Guid.NewGuid().ToString("N")+".part");
     bool created=false;
     try{
      using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
       created=true;
       VerifyDigest(asset,expected,Fetch(r,asset,output,limit.Token));
       output.Flush(true);
      }
      limit.Token.ThrowIfCancellationRequested();
      File.Move(temp,dest);created=false;return expected;
     }finally{if(created)File.Delete(temp);}
    }
   },token);
  }
 }
}
