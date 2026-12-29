using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Vibeport {
 internal partial class MainWindow {
  MiniPanel mini;
  void ShowMini(){
   if(exiting||preview||!Enabled)return;
   if(mini!=null&&!mini.IsDisposed){mini.Close();return;}
   if(notice!=null&&!notice.IsDisposed)notice.Close();
   var panel=new MiniPanel(this);
   mini=panel;
   panel.Disposed+=delegate(object sender,EventArgs args){if(ReferenceEquals(mini,sender))mini=null;};
   try{panel.Show();if(!panel.IsDisposed)panel.Activate();}
   catch{panel.Dispose();throw;}
  }
  sealed class PanelAction:Button {
   bool hover,pressed;
   int level;
   void Highlight(bool inside){
    hover=inside;
    var panel=FindForm() as MiniPanel;
    if(panel==null||!panel.AnimateHover||!Visible||!Enabled){
     level=inside?8:0;Invalidate();return;
    }
    if(level!=(inside?8:0))panel.StartFade();
   }
   internal bool Step(){
    int target=hover?8:0;
    if(level==target||!Visible||IsDisposed)return false;
    level+=hover?1:-1;
    Invalidate();
    return level!=target;
   }
   protected override void OnVisibleChanged(EventArgs e){
    base.OnVisibleChanged(e);
    if(!Visible){hover=pressed=false;level=0;}
   }
   internal bool primary;
   internal PanelAction(){DoubleBuffered=true;SetStyle(ControlStyles.ResizeRedraw,true);}
   protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);Highlight(true);}
   protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);pressed=false;Highlight(false);}
   protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);pressed=true;Invalidate();}
   protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);pressed=false;Invalidate();}
   protected override void OnPaint(PaintEventArgs e){
    var g=e.Graphics;g.Clear(Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
    float f=level/8f;f=f*f*(3-2*f);
    int shade=!Enabled?43:primary?(pressed?200:236+(int)(19*f)):(pressed?51:27+(int)(17*f));
    Art.Box(g,1,1,Width-2,Height-2,(Height-2)/2,shade,Focused&&ShowFocusCues?126:primary?shade:54);
    if(Text=="×"){
     float x=Width*.5f,y=Height*.5f,r=Math.Min(Width,Height)*.122f;
     using(var p=new Pen(Art.Gray(235),Math.Max(1.4f,r*.32f))){
      p.StartCap=p.EndCap=LineCap.Round;
      g.DrawLine(p,x-r,y-r,x+r,y+r);g.DrawLine(p,x-r,y+r,x+r,y-r);
     }
     return;
    }
    TextRenderer.DrawText(g,Text,Font,ClientRectangle,Art.Gray(!Enabled?149:primary?13:235),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
   }
  }
  static Button PanelButton(string text,bool primary,Action handler){
   var b=new PanelAction{primary=primary,Text=text,FlatStyle=FlatStyle.Flat,UseVisualStyleBackColor=false,Cursor=Cursors.Hand,
    BackColor=Art.Gray(primary?237:30),ForeColor=Art.Gray(primary?15:232),UseMnemonic=false};
   b.FlatAppearance.BorderColor=Art.Gray(primary?245:55);
   b.FlatAppearance.MouseOverBackColor=Art.Gray(primary?255:47);
   b.Click+=delegate{handler();};return b;
  }
  internal sealed class MiniPanel:Form {
   readonly MainWindow app;
   internal bool AnimateHover{get{return app.Moving;}}
   Timer fade;
   internal void StartFade(){
    if(!Visible||Disposing||IsDisposed)return;
    if(fade==null){
     fade=new Timer{Interval=16};
     fade.Tick+=delegate{
      bool moving=false;
      if(Visible)for(int i=0;i<Controls.Count;i++){
       var button=Controls[i] as PanelAction;
       if(button!=null)moving|=button.Step();
      }
      if(!moving)fade.Stop();
     };
    }
    fade.Start();
   }
   readonly Timer clock=new Timer{Interval=1000};
   readonly Label status,elapsed;
   readonly Button power;
   readonly float z;
   readonly Font regular,strong;
   int S(int x){return (int)Math.Round(x*z);}
   void Put(Control control,int x,int y,int width,int height){
    control.SetBounds(S(x),S(y),S(width),S(height));Controls.Add(control);
   }
   internal MiniPanel(MainWindow owner){
    app=owner;Text="vibeport Mini";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;
    StartPosition=FormStartPosition.Manual;TopMost=true;DoubleBuffered=true;KeyPreview=true;
    BackColor=Art.Gray(13);ForeColor=Color.White;AutoScaleMode=AutoScaleMode.None;
    var area=Screen.FromPoint(Cursor.Position).WorkingArea;
    if(area.Width<120||area.Height<100)area=Screen.PrimaryScreen.WorkingArea;
    using(var g=Graphics.FromHwnd(IntPtr.Zero))z=Math.Min(g.DpiX/96f,Math.Min(area.Width/364f,area.Height/300f));
    ClientSize=new Size(S(340),S(276));
    Location=new Point(area.Right-Width-S(12),area.Bottom-Height-S(12));
    regular=new Font("Segoe UI",S(14),GraphicsUnit.Pixel);strong=new Font("Segoe UI Semibold",S(19),GraphicsUnit.Pixel);
    Font=regular;
    Put(new Label{Text="M I N I",ForeColor=Art.Gray(156),TextAlign=ContentAlignment.MiddleRight},224,17,92,30);
    status=new Label{Font=strong,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};
    elapsed=new Label{TextAlign=ContentAlignment.MiddleLeft,ForeColor=Art.Gray(176)};
    status.BackColor=elapsed.BackColor=Art.Gray(22);
    Put(status,78,76,231,34);Put(elapsed,79,108,229,26);
    power=PanelButton("",true,()=>app.Power());power.Font=strong;
    Put(power,22,153,296,48);
    Put(PanelButton(app.Both("Ayarlar","Settings"),false,()=>Open(true)),22,213,142,40);
    Put(PanelButton(app.Both("Ana pencere","Open app"),false,()=>Open(false)),176,213,142,40);
    clock.Tick+=delegate{elapsed.Text=app.Duration();};
    Deactivate+=delegate{if(!app.preview&&!Disposing&&!IsDisposed)Close();};
    KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)Close();};
    VisibleChanged+=delegate{
     if(Disposing||IsDisposed)return;
     if(!Visible&&fade!=null)fade.Stop();
     clock.Enabled=Visible&&app.On;
    };
    Sync();
   }
   void Open(bool settings){Close();app.ShowApp();app.Page(settings);}
   internal void Sync(){
    string state=app.StateLabel();
    if(status.Text!=state){status.Text=state;Invalidate();}
    elapsed.Text=app.Duration();clock.Enabled=Visible&&app.On;
    power.Text=app.L(app.requested||app.On?"Bağlantıyı kes":"Bağlan");power.Enabled=!app.changing;
   }
   protected override void OnPaint(PaintEventArgs e){
    base.OnPaint(e);var g=e.Graphics;g.ScaleTransform(z,z);g.SmoothingMode=SmoothingMode.AntiAlias;
    Art.Wordmark(g,24,19,.84f);Art.Box(g,21,72,298,67,16,22,44);
    using(var p=new Pen(Art.Gray(65)))g.DrawRectangle(p,0,0,339,275);
    using(var p=new Pen(Art.Gray(app.Ready?245:130),2)){
     g.DrawArc(p,36,92,28,28,-65,310);g.DrawLine(p,50,88,50,102);
     if(app.Ready)g.FillEllipse(Brushes.White,46,103,8,8);
    }
   }
   protected override void Dispose(bool disposing){
    if(disposing&&!IsDisposed){if(fade!=null)fade.Dispose();clock.Stop();clock.Dispose();regular.Dispose();strong.Dispose();}
    base.Dispose(disposing);
   }
  }
 }
}
