using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Vibeport {
 internal partial class MainWindow {
  internal static void Round(Form f,int radius){
   using(var path=Art.Corners(f.ClientSize.Width,f.ClientSize.Height,radius))f.Region=new Region(path);
  }
  internal static bool NeedsWelcome(bool login,bool safe,bool seen){return !login&&!safe&&!seen;}
  void Welcome(){
   if(preview||exiting||!NeedsWelcome(login,safe,Preferences.Read("Welcomed",false)))return;
   using(var card=new MessageCard(this,english,true,"","",null)){
    bool enabled=menu!=null&&menu.Enabled;
    if(enabled)menu.Enabled=false;
    try{card.ShowDialog(this);}finally{if(enabled&&!menu.IsDisposed)menu.Enabled=true;}
    try{Preferences.Save("Welcomed",true);}catch(UnauthorizedAccessException){}catch(System.IO.IOException){}catch(System.Security.SecurityException){}
   }
  }
  internal static bool Prompt(Form parent,bool en,string title,string message,string action=null){
   using(var card=new MessageCard(parent,en,false,title,message,action))return card.ShowDialog(parent)==DialogResult.OK;
  }
  internal sealed class MessageCard:Form {
   readonly Font body,heading;
   readonly Bitmap badge;
   readonly float z;
   int S(int n){return (int)Math.Round(z*n);}
   void Put(Control c,int x,int y,int w,int h){c.SetBounds(S(x),S(y),S(w),S(h));Controls.Add(c);}
   internal MessageCard(Form parent,bool en,bool intro,string title,string message,string action){
    if(parent!=null)Icon=parent.Icon;
    Text="vibeport";BackColor=Art.Gray(15);ForeColor=Color.White;
    DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;ShowInTaskbar=false;KeyPreview=true;
    FormBorderStyle=FormBorderStyle.None;StartPosition=parent==null?FormStartPosition.CenterScreen:FormStartPosition.CenterParent;
    var area=(parent==null?Screen.PrimaryScreen:Screen.FromControl(parent)).WorkingArea;
    using(var g=Graphics.FromHwnd(IntPtr.Zero))z=Math.Min(g.DpiX/96f,Math.Min(area.Width/544f,area.Height/408f));
    ClientSize=new Size(S(508),S(366));Round(this,S(24));badge=Art.Badge(S(40));
    body=new Font("Segoe UI",Math.Max(9,S(15)),GraphicsUnit.Pixel);
    heading=new Font("Segoe UI Semibold",Math.Max(13,S(26)),GraphicsUnit.Pixel);Font=body;
    if(intro){
     title=en?"Welcome to vibeport":"vibeport’a hoş geldin";
     message=en?"Choose Connect on the home screen to begin.\r\n\r\nLeft-click the tray icon to open Mini. Closing the window keeps the app in the tray by default. Press Ctrl+Q to quit.":"Başlamak için ana ekranda Bağlan’a tıkla.\r\n\r\nMini’yi açmak için tepsi simgesine sol tıkla. Pencereyi kapattığında uygulama varsayılan olarak tepside çalışır. Tamamen çıkmak için Ctrl+Q kullan.";
    }
    AccessibleName=title;
    Put(new Label{Text=title,Font=heading,AutoEllipsis=true,UseMnemonic=false},30,85,450,46);
    var text=new TextBox{ReadOnly=true,Multiline=true,BorderStyle=BorderStyle.None,BackColor=BackColor,ForeColor=Art.Gray(199),Text=message.Replace("\r\n","\n").Replace("\n","\r\n"),TabStop=false,AccessibleName=title};
    if(TextRenderer.MeasureText(message,body,new Size(S(437),0),TextFormatFlags.WordBreak).Height>S(134))text.ScrollBars=ScrollBars.Vertical;
    Put(text,32,137,444,136);
    var yes=PanelButton(action??(intro?(en?"Get started":"Başla"):(en?"OK":"Tamam")),true,()=>DialogResult=DialogResult.OK);
    Put(yes,action==null?30:238,289,action==null?448:240,48);
    if(action!=null){
     var no=PanelButton(en?"Cancel":"Vazgeç",false,()=>DialogResult=DialogResult.Cancel);
     Put(no,30,289,194,48);CancelButton=no;ActiveControl=no;
    }else{AcceptButton=yes;ActiveControl=yes;}
    KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)DialogResult=DialogResult.Cancel;};
   }
   protected override void OnPaint(PaintEventArgs e){
    base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(z,z);
    using(var p=Art.Corners(507,365,24))using(var pen=new Pen(Art.Gray(67)))g.DrawPath(pen,p);
    Art.Wordmark(g,32,26,.93f);g.DrawImage(badge,433,21,40,40);Art.Line(g,47,31,71,477,71);
   }
   protected override void Dispose(bool disposing){
    if(disposing&&!IsDisposed){badge.Dispose();body.Dispose();heading.Dispose();}
    base.Dispose(disposing);
   }
  }
 }
}
