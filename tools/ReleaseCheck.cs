using System;
using System.IO;
using System.Reflection;
using System.Threading;
namespace Vibeport {
 // Standalone read-only probe. Version 0.0.0.0 lets it check the latest release.
 internal static class ServiceHost { internal static bool ClientMode {get{return false;}} }
 class ReleaseCheck {
  static int Main(string[] args){try{Run(args);return 0;}catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}}
  static void Run(string[] args){
   if(args.Length!=0&&args.Length!=2)throw new ArgumentException("Usage: check-release.cmd [directory release.json]");
   bool live=args.Length==0;
   string dir=live?Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")):args[0];
   string downloaded=null;
   try{
   var token=CancellationToken.None;
   Updates.Release r;
   if(live){r=Updates.Latest(token).GetAwaiter().GetResult();Directory.CreateDirectory(dir);}
   else using(var input=File.OpenRead(args[1]))r=Updates.ReadRelease(input);
   var v=Updates.VersionOf(r);
   string list=null;
   if(!live){
    var manifest=Updates.Find(r,"SHA256SUMS.txt",16384);
    using(var input=File.OpenRead(Path.Combine(dir,manifest.name))){
     if(input.Length!=manifest.size)throw new InvalidDataException("Manifest size");
     using(var reader=new StreamReader(input,System.Text.Encoding.UTF8,true,1024,true))list=reader.ReadToEnd();
     string digest;
     using(var sha=System.Security.Cryptography.SHA256.Create()){
      input.Position=0;
      digest=BitConverter.ToString(sha.ComputeHash(input)).Replace("-","");
     }
     Updates.VerifyDigest(manifest,digest,digest);
    }
   }
   foreach(bool setup in new[]{true,false}){
    string name=Updates.Package(r,setup),path=Path.Combine(dir,name);
    var asset=Updates.Find(r,name,67108864);
    string hash=live?Updates.Download(r,setup,dir,token).GetAwaiter().GetResult():
      Updates.ReferenceHash(list,name);
    if(live)downloaded=path;
    using(var input=File.OpenRead(path))Updates.VerifyLocal(input,asset,hash);
    if(setup&&AssemblyName.GetAssemblyName(path).Version!=v)throw new InvalidDataException("Setup version");
    Console.WriteLine("Verified "+name+" "+hash);
    if(live){File.Delete(downloaded);downloaded=null;}
   }
   }finally{
    if(live&&Directory.Exists(dir)){
     if(downloaded!=null)File.Delete(downloaded);
     Directory.Delete(dir,false);
    }
   }
  }
 }
}