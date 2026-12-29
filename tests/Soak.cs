using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace Vibeport {
 internal static class Soak {
 [DllImport("user32.dll")] static extern int GetGuiResources(IntPtr process,int flag);
 [STAThread] static void Main(string[] args){
 Application.EnableVisualStyles();
 int rounds=args.Length==0?20:Int32.Parse(args[0]);
 using(var p=Process.GetCurrentProcess()){
 for(int i=1;i<=rounds;i++){
 using(var a=new MainWindow(true)){
 for(int j=0;j<100;j++)using(a.MotionSample(j/12.0,1)){}
 }
 Application.DoEvents();
 if(i==1||i%5==0||i==rounds){
 GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();p.Refresh();
 Console.WriteLine("{0} frames, {1} handles, {2} GDI, {3} USER, {4} KiB managed, {5} KiB private",i*100,p.HandleCount,GetGuiResources(p.Handle,0),GetGuiResources(p.Handle,1),GC.GetTotalMemory(false)/1024,p.PrivateMemorySize64/1024);
 }
 }
 }
 }
 }
}