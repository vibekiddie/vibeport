using System;
using System.Drawing;
using System.Windows.Forms;
namespace Vibeport {
 internal sealed class TrayStyle:ToolStripProfessionalRenderer {
  internal TrayStyle():base(new MenuColors()){RoundedEdges=false;}
  protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
   if(!e.Item.Selected||!e.Item.Enabled)return;
   e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   Art.Box(e.Graphics,4,2,e.Item.Width-8,e.Item.Height-4,9,43,57);
  }
  protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
   e.TextColor=Art.Gray(!e.Item.Enabled?134:e.Item.Selected?255:219);
   var area=new Rectangle(16,0,Math.Max(1,e.Item.Width-29),e.Item.Height);
   TextRenderer.DrawText(e.Graphics,e.Text,e.TextFont,area,e.TextColor,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
  }
 }
 internal sealed class Notice:Form {
  readonly Timer timer=new Timer();
  readonly System.Diagnostics.Stopwatch elapsed=new System.Diagnostics.Stopwatch();
  const int EnterMs=170,ExitMs=140;
  internal const int HoldMs=2000;
  int restingY;
  bool animate;
  enum Phase { Entering, Holding, Leaving }
  Phase phase;
  void Hold(){
   phase=Phase.Holding;elapsed.Reset();timer.Interval=HoldMs;timer.Start();
  }
  internal static double Ease(double t){
   t=Math.Max(0,Math.Min(1,t));return 1-(1-t)*(1-t)*(1-t);
  }
  protected override void OnVisibleChanged(EventArgs e){
   if(!Visible&&!Disposing&&!IsDisposed&&timer!=null){timer.Stop();elapsed.Reset();}
   base.OnVisibleChanged(e);
  }
  void Advance(object sender,EventArgs args){
   if(Disposing||IsDisposed)return;
   if(!Visible){timer.Stop();elapsed.Reset();return;}
   if(phase==Phase.Holding){
    if(!animate){Close();return;}
    phase=Phase.Leaving;elapsed.Restart();timer.Interval=16;return;
   }
   bool enter=phase==Phase.Entering;
   double t=elapsed.Elapsed.TotalMilliseconds/(enter?EnterMs:ExitMs);
   if(!enter&&t>=1){Close();return;}
   double amount=Ease(enter?t:1-t);
   Top=restingY+(int)Math.Round(gap*.85*(1-amount));
   Opacity=amount;
   if(enter&&t>=1)Hold();
  }
  readonly Font body=new Font("Segoe UI Semibold",11);
  string message;
  Rectangle content;
  int gap;
  bool hover;
  int kind;
  bool OverClose(Point p){return p.X>=Width-gap*5&&p.Y<gap*5;}
  protected override void OnMouseMove(MouseEventArgs e){
   base.OnMouseMove(e);
   bool hot=OverClose(e.Location);if(hover!=hot){hover=hot;Invalidate();}
  }
  protected override void OnMouseLeave(EventArgs e){
   base.OnMouseLeave(e);if(hover){hover=false;Invalidate();}
  }
  readonly Action open;
  protected override bool ShowWithoutActivation {get{return true;}}
  protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x08000080;return p;}}
  internal Notice(Action show){
   open=show;FormBorderStyle=FormBorderStyle.None;TopMost=true;ShowInTaskbar=false;
   StartPosition=FormStartPosition.Manual;BackColor=Art.Gray(14);DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;
   Cursor=Cursors.Hand;
   MouseUp+=ClickCard;
   timer.Tick+=Advance;
  }
  void ClickCard(object sender,MouseEventArgs e){
   bool dismiss=sender==this&&OverClose(e.Location);
   Close();if(!dismiss&&e.Button==MouseButtons.Left)open();
  }
  internal void Present(string message,bool preview=false,int type=0,bool motion=true){
   kind=type;hover=false;
   this.message=message;AccessibleName="vibeport · "+message;
   var screen=Screen.FromPoint(Cursor.Position);if(screen==null)return;
   var area=screen.WorkingArea;if(area.Width<160||area.Height<120)return;
   timer.Stop();elapsed.Reset();
   gap=Math.Max(7,(int)Math.Round(body.Height*.45));
   int w=Math.Max(60,Math.Min(38*gap,area.Width-gap*2));
   int box=Math.Max(25,w-9*gap);
   int lines=TextRenderer.MeasureText(message,body,new Size(box,0),TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix).Height;
   int h=Math.Min(area.Height-gap*2,Math.Max(11*gap,lines+8*gap));
   restingY=area.Bottom-gap-h;
   animate=motion&&!preview;
   bool entrance=animate&&!Visible;
   Bounds=new Rectangle(area.Right-gap-w,restingY+(entrance?(int)Math.Round(.85*gap):0),w,h);
   Opacity=entrance?0:1;
   MainWindow.Round(this,2*gap);
   content=new Rectangle(7*gap,5*gap,box,Math.Max(1,h-6*gap));
   Invalidate();
   if(preview)return;
   if(!Visible)Show();
   if(!Visible||Disposing||IsDisposed)return;
   if(!entrance){Hold();return;}
   phase=Phase.Entering;elapsed.Restart();timer.Interval=16;timer.Start();
  }
  protected override void OnPaint(PaintEventArgs e){
   base.OnPaint(e);
   if(gap==0)return;
   var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   using(var p=Art.Corners(Width-1,Height-1,2*gap))using(var pen=new Pen(Art.Gray(61)))g.DrawPath(pen,p);
   TextRenderer.DrawText(g,message,body,content,Art.Gray(235),TextFormatFlags.WordBreak|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
   float u=gap,x=Width-2.65f*u,y=2.6f*u,r=.47f*u;
   Art.Wordmark(g,2*u,1.33f*u,u*.079f);
   Art.Dot(g,hover?61:32,x,y,1.42f*u);
   Art.Line(g,233,x-r,y-r,x+r,y+r,u*.14f);
   Art.Line(g,233,x-r,y+r,x+r,y-r,u*.14f);
   Art.Line(g,46,2*u,4.8f*u,Width-2*u,4.8f*u);
   x=3.9f*u;y=(Height+4*u)/2;
   Art.Circle(g,104,x,y,1.66f*u,u*.11f);
   if(kind==1){
    Art.Line(g,250,x-.79f*u,y,x-.2f*u,y+.56f*u,.18f*u);
    Art.Line(g,250,x-.2f*u,y+.56f*u,x+.82f*u,y-.56f*u,.18f*u);
   }else if(kind==2){
    Art.Line(g,245,x,y-.8f*u,x,y+.17f*u,.2f*u);Art.Dot(g,245,x,y+.74f*u,.14f*u);
   }else Art.Star(g,247,x,y,1.1f*u);
  }
  protected override void Dispose(bool disposing){
   if(disposing&&!IsDisposed){timer.Dispose();body.Dispose();}
   base.Dispose(disposing);
  }
 }
 internal partial class MainWindow {
  Notice notice;
  ToolStripLabel trayStatus;
  ToolStripMenuItem traySettings, trayAbout;
  void Notify(string text,int kind=0){
   if(quiet||preview||exiting||tray==null||(mini!=null&&mini.Visible))return;
   try{
    if(notice==null||notice.IsDisposed){
     notice=new Notice(ShowApp){Icon=Icon};
     notice.Disposed+=delegate(object sender,EventArgs args){if(ReferenceEquals(sender,notice))notice=null;};
    }
    notice.Present(text,false,kind,Moving);
   }catch(System.ComponentModel.Win32Exception){
    if(notice!=null)notice.Dispose();
    notice=null;
   }
  }
  void BuildMenu(){
   if(menu!=null||exiting)return;
   menu=new ContextMenuStrip{ShowImageMargin=false,BackColor=Art.Gray(16),ForeColor=Art.Gray(239),Renderer=new TrayStyle(),Padding=new Padding(5)};
   menu.Items.Add("vibeport’u aç",null,(s,e)=>ShowApp());
   toggle=new ToolStripMenuItem("Bağlan",null,(s,e)=>Power());
   diagnose=new ToolStripMenuItem("Bağlantıyı sına",null,(s,e)=>{ShowApp();ScheduleCheck();});
   traySettings=new ToolStripMenuItem("Ayarlar",null,(s,e)=>{ShowApp();Page(true);});
   trayAbout=new ToolStripMenuItem("Hakkında",null,(s,e)=>{ShowApp();About();});
   menu.Items.AddRange(new ToolStripItem[]{toggle,diagnose,new ToolStripSeparator(),traySettings,trayAbout,new ToolStripSeparator(),new ToolStripMenuItem("Çıkış",null,(s,e)=>Quit())});
   trayStatus=new ToolStripLabel("vibeport"){Padding=new Padding(14,9,14,9),TextAlign=ContentAlignment.MiddleLeft,Enabled=false};
   menu.Items.Insert(0,trayStatus);
   menu.Items.Insert(1,new ToolStripSeparator());
   foreach(ToolStripItem item in menu.Items)if(item is ToolStripMenuItem){
    item.Padding=new Padding(14,8,18,8);item.TextAlign=ContentAlignment.MiddleLeft;
   }
   SetLabels();
   if(tray!=null)tray.ContextMenuStrip=menu;
  }
 }
}
