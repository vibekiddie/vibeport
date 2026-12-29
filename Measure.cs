using System;
using System.Drawing;
using System.Reflection;
using System.Diagnostics;
using System.Windows.Forms;
namespace Vibeport {
 class Measure{
 [STAThread]static void Main(){
 Application.EnableVisualStyles();
 using(var app=new MainWindow(true)){
 using(app.MotionSample(6,1)){}
 long size=0;
 foreach(var f in typeof(MainWindow).GetFields(BindingFlags.NonPublic|BindingFlags.Instance)){
 if(f.FieldType==typeof(Bitmap)){var b=(Bitmap)f.GetValue(app);if(b!=null)size+=((b.Width*Image.GetPixelFormatSize(b.PixelFormat)+31)/32)*4L*b.Height;}
 if(f.FieldType==typeof(Bitmap[]))foreach(var b in (Bitmap[])f.GetValue(app))size+=((b.Width*Image.GetPixelFormatSize(b.PixelFormat)+31)/32)*4L*b.Height;
 }
 using(app.MotionSample(1.2,1)){}
 var sw=Stopwatch.StartNew();
 for(int i=0;i<60;i++)using(app.MotionSample(i/12.0,1)){}
 Console.WriteLine("cached bytes {0} average ms {1:F2}",size,sw.Elapsed.TotalMilliseconds/60);
 using(var screen=app.MotionSample(5.3,1))
 using(var g=Graphics.FromImage(screen)){
 var flags=BindingFlags.NonPublic|BindingFlags.Instance;
 var paint=typeof(MainWindow).GetMethod("OnPaint",flags);
 foreach(var clip in new[]{new Rectangle(0,0,900,682),new Rectangle(289,80,322,491),new Rectangle(686,614,180,36)}){
 var e=new PaintEventArgs(g,clip);
 g.SetClip(clip);
 sw.Restart();
 for(int i=0;i<100;i++){
 var state=g.Save();
 paint.Invoke(app,new object[]{e});
 g.Restore(state);
 }
 Console.WriteLine("area {0} ms {1:F3}",clip.Width,sw.Elapsed.TotalMilliseconds/100);
 }
 }
 }
 }
 }
}
