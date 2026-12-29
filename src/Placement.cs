using System;
using System.Drawing;
using System.Windows.Forms;
namespace Vibeport {
 internal partial class MainWindow {
  bool layoutReady,layoutPending;
  void PlaceWindow(Screen screen=null){
   var selected=screen??Screen.PrimaryScreen;
   if(selected==null||selected.WorkingArea.Width<100||selected.WorkingArea.Height<100)return;
   float z;
   Rectangle desired;
   using(var g=Graphics.FromHwnd(IntPtr.Zero))desired=WindowFit.Center(selected.WorkingArea,W,H,g.DpiX,out z);
   if(screen!=null)desired.Location=WindowFit.Clamp(selected.WorkingArea,desired.Size,Location);
   if(layoutReady&&zoom!=z){
    DropArt();
    foreach(var f in fonts.Values)f.Dispose();
    fonts.Clear();hits.Clear();Invalidate();
   }
   zoom=z;
   if(Bounds!=desired)Bounds=desired;
  }
  protected override void OnLoad(EventArgs e){
   if(!preview)PlaceWindow();
   base.OnLoad(e);
  }
  protected override void OnResizeEnd(EventArgs e){
   base.OnResizeEnd(e);
   if(!preview&&layoutReady&&!exiting&&WindowState==FormWindowState.Normal)PlaceWindow(Screen.FromRectangle(Bounds));
  }
  protected override void WndProc(ref Message m){
   base.WndProc(ref m);
   if((m.Msg==0x007E||m.Msg==0x02E0||(m.Msg==0x001A&&m.WParam==(IntPtr)47))&&layoutReady&&!preview&&!layoutPending&&!exiting&&IsHandleCreated){
    layoutPending=true;
    BeginInvoke((Action)delegate{
     layoutPending=false;
     if(!IsDisposed&&!exiting&&Visible&&WindowState==FormWindowState.Normal)PlaceWindow(Screen.FromRectangle(Bounds));
    });
   }
  }
 }
}
