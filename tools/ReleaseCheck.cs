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
   bool live=args.Length==0;
   string dir=live?Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")):args[0];
   var token=CancellationToken.None;
   Updates.Release r;
   if(live){r=Updates.Latest(token).GetAwaiter().GetResult();Directory.CreateDirectory(dir);}
   else using(var input=File.OpenRead(args[1]))r=Updates.ReadRelease(input);
   var v=Updates.VersionOf(r);
   foreach(bool setup in new[]{true,false}){
    string name=Updates.Package(r,setup),path=Path.Combine(dir,name);
    var asset=Updates.Find(r,name,67108864);
    string hash=live?Updates.Download(r,setup,dir,token).GetAwaiter().GetResult():
      Updates.ReferenceHash(File.ReadAllText(Path.Combine(dir,"SHA256SUMS.txt")),name);
    using(var input=File.OpenRead(path))Updates.VerifyLocal(input,asset,hash);
    if(setup&&AssemblyName.GetAssemblyName(path).Version!=v)throw new InvalidDataException("Setup version");
    Console.WriteLine("Verified "+name+" "+hash);
    if(live)File.Delete(path);
   }
   if(live)Directory.Delete(dir);
  }
 }
}