using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace Vibeport {
 internal partial class MainWindow {
  void Announce(){
   string[] labels=english?
    new[]{"Home","Settings","Minimize","Close",On||requested?"Disconnect":"Connect","Domain check","Quit","Retest TLS","Maintenance",optionsPage?"Back":"Language and privacy","Encrypted DNS","Extra splitting","Compatibility","Prefer TCP","Launch at sign-in","Run in background","Motion","Reconnect","Language","Diagnostics","Check on startup","Updates","About and licenses","Restore defaults","More options"}:
    new[]{"Bağlantı","Ayarlar","Küçült","Kapat",On||requested?"Bağlantıyı kes":"Bağlan","Alan adı testi","Çıkış","TLS testini yenile","Bakım",optionsPage?"Geri":"Dil ve gizlilik","Şifreli DNS","Ek bölme","Uyumluluk","TCP tercihi","Windows ile başlat","Arka planda çalış","Hareket efektleri","Yeniden bağlan","Dil","Yerel tanı","Açılışta kontrol et","Güncellemeler","Hakkında ve lisanslar","Varsayılana döndür","Ek seçenekler"};
   if(focus<0||focus>=labels.Length)return;
   string title=labels[focus];
   if(focus>=10&&focus<=17)title+=opts[focus-10]?Both(", açık",", on"):Both(", kapalı",", off");
   if(focus==18)title+=english?", English":", Türkçe";
   if(focus==19||focus==20)title+=(focus==19?diagnostics:autoUpdate)?Both(", açık",", on"):Both(", kapalı",", off");
   AccessibleName="vibeport · "+title;
   if(!preview&&IsHandleCreated)AccessibilityNotifyClients(AccessibleEvents.NameChange,-1);
  }

  async void DownloadUpdate(){
   if(updating||downloading||release==null||exiting)return;
   bool installed=ServiceHost.ClientMode;
   var candidate=release;
   string file=Updates.Package(candidate,installed);
   string dir;
   if(installed){
    string root=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    if(String.IsNullOrEmpty(root)||root.StartsWith(@"\\")){preferenceError=Both("Yerel klasör bulunamadı.","Local folder unavailable.");Invalidate();return;}
    dir=Path.Combine(root,"vibeport","Updates",Guid.NewGuid().ToString("N"));
   }else{
    using(var dialog=new FolderBrowserDialog{Description=Both("ZIP için klasör seç.","Choose a ZIP destination.")+"  "+file}){
     if(dialog.ShowDialog(this)!=DialogResult.OK||exiting)return;
     dir=dialog.SelectedPath;
    }
   }
   downloading=true;preferenceError="";Invalidate();
   using(var stop=CancellationTokenSource.CreateLinkedTokenSource(lookupStop.Token)){
    downloadStop=stop;
    try{
     if(installed)Directory.CreateDirectory(dir);
     var expected=await Updates.Download(candidate,installed,dir,stop.Token);
     if(exiting||IsDisposed)return;
     if(installed){
      applying=true;downloadStop=null;Invalidate();
      bool restart=await System.Threading.Tasks.Task.Run(()=>Updates.StartUpdate(candidate,dir,expected,stop.Token));
      if(!exiting)preferenceError=restart?Both("Güncellemeyi tamamlamak için Windows’u yeniden başlat.","Restart Windows to finish the update."):Both("Kurulum kapandı. Sürümü yeniden denetleyebilirsin.","Setup closed. Check the version again.");
     }else preferenceError=Both("SHA-256 doğrulandı. Kaydedildi  ·  ","SHA-256 verified. Saved  ·  ")+file;
    }catch(Exception ex){
     preferenceError=stop.IsCancellationRequested||ex is OperationCanceledException?Both("Güncelleme iptal edildi.","Update canceled."):
      Both("Güncelleme tamamlanamadı. Paketi ve bağlantını kontrol et.","Update incomplete. Check the package and connection.");
    }finally{
     downloadStop=null;downloading=applying=false;if(!exiting&&!IsDisposed)Invalidate();
     if(installed){
      try{File.Delete(Path.Combine(dir,file));Directory.Delete(dir);}catch(IOException){}catch(UnauthorizedAccessException){}
     }
    }
   }
  }
  bool applying;
  void ResetPreferences(){
   if(changing||updating||downloading)return;
   if(!Prompt(this,english,Both("Ayarları sıfırla","Reset preferences"),Both("Dil, otomatik başlatma ve ağ ayarları varsayılana dönecek. Etkin bağlantı yeniden başlatılacak. Tanı dosyaları korunacak. Devam edilsin mi?",
    "Reset language, startup and network options? An active connection will restart. Existing reports will be kept."),
    Both("Sıfırla","Reset")))return;
   try{
    var defaults=DefaultOptions().Concat(new[]{SystemEnglish,false,false,false,false,false}).ToArray();
    if(changing||exiting)return;
    ApplySettings(defaults,true);
    preferenceError=Both("Varsayılan ayarlar geri yüklendi.","Defaults restored.");
   }catch(AggregateException){preferenceError=Both("Bazı ayarlar geri alınamadı. Tercihleri kontrol et.","Some changes could not be undone. Review preferences.");}
   catch{preferenceError=Both("Ayarlar sıfırlanamadı.","Reset failed.");}
   Animate();
  }
  internal static string ReadNotice(string file){
   try{
    string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,file);
    var f=new FileInfo(path);
    if(!f.Exists||f.Length>1048576||(f.Attributes&FileAttributes.ReparsePoint)!=0)return file;
    return File.ReadAllText(path).Replace("\r\n","\n").Replace("\n","\r\n");
   }catch(IOException){return file;}catch(UnauthorizedAccessException){return file;}
  }
  void About(){
   using(var dialog=new AboutPanel(this))dialog.ShowDialog(this);
  }
  internal sealed class AboutPanel:Form {
   readonly float scale;
   readonly Button[] tabs=new Button[5];
   readonly TextBox reader;
   readonly string[] documents=new string[5];
   readonly Font normal,strong;
   readonly Bitmap badge;
   readonly bool en;
   readonly string[] titles;
   int current;
   int S(int x){return (int)Math.Round(x*scale);}
   void Place(Control c,int x,int y,int w,int h){
    c.SetBounds(S(x),S(y),S(w),S(h));Controls.Add(c);
   }
   readonly string[] startup;
   readonly LaunchTimes measured;
   void RefreshReadyTime(){
    startup[2]=(en?"Client → connected":"İstemci → bağlı")+"   "+LaunchTimes.Format(measured.ReadyMs);
    if(current==0&&!Disposing&&!IsDisposed)Invalidate();
   }
   internal AboutPanel(MainWindow owner){
    en=owner.english;Text=owner.Both("Hakkında ve lisanslar","About and licenses");
    if(owner.launchTimes!=null){
     long wait,client;
     owner.launchTimes.Snapshot(owner.login,out wait,out client);
     startup=new[]{
      owner.Both("Oturum → işlem","Sign-in → process")+"   "+LaunchTimes.Format(wait),
      owner.Both("İşlem → istemci","Process → client")+"   "+LaunchTimes.Format(client),
      owner.Both("İstemci → bağlı","Client → connected")+"   "+LaunchTimes.Format(owner.launchTimes.ReadyMs)};
    }
    BackColor=Art.Gray(13);ForeColor=Color.White;Icon=owner.Icon;
    AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;
    StartPosition=FormStartPosition.CenterParent;ShowInTaskbar=false;DoubleBuffered=true;KeyPreview=true;
    var area=Screen.FromControl(owner).WorkingArea;
    using(var g=Graphics.FromHwnd(IntPtr.Zero))scale=Math.Min(g.DpiX/96f,Math.Min(area.Width/760f,area.Height/564f));
    ClientSize=new Size(S(720),S(524));Round(this,S(22));badge=Art.Badge(S(72));
    normal=new Font("Segoe UI",Math.Max(9,S(15)),GraphicsUnit.Pixel);
    strong=new Font("Segoe UI Semibold",Math.Max(10,S(16)),GraphicsUnit.Pixel);
    Font=normal;
    titles=new[]{owner.Both("Genel","Overview"),owner.Both("Sürümler","Releases"),"MIT","WinDivert",owner.Both("Gizlilik","Privacy")};
    for(int i=0;i<tabs.Length;i++){
     int index=i;
     tabs[i]=PanelButton(titles[i],i==0,()=>SelectTab(index));
     Place(tabs[i],30+134*i,91,124,40);
    }
    reader=new TextBox{Multiline=true,ReadOnly=true,BorderStyle=BorderStyle.None,ScrollBars=ScrollBars.Vertical,
     BackColor=Art.Gray(22),ForeColor=Art.Gray(224),Visible=false,MaxLength=0,ShortcutsEnabled=true};
    Place(reader,53,173,614,296);
    var close=PanelButton("×",false,Close);close.AccessibleName=en?"Close":"Kapat";close.Font=strong;
    Place(close,650,23,40,40);CancelButton=close;
    KeyDown+=(s,e)=>{
     if(e.KeyCode==Keys.Escape){e.SuppressKeyPress=true;Close();}
     else if(e.Control&&e.KeyCode==Keys.Tab){
      e.SuppressKeyPress=true;SelectTab((current+(e.Shift?4:1))%5);tabs[current].Focus();
     }
    };
    ActiveControl=tabs[0];
    measured=owner.launchTimes;
    if(measured!=null)measured.ConnectionMeasured+=RefreshReadyTime;
   }
   internal void SelectTab(int index){
    if(index==current)return;
    current=index;
    for(int i=0;i<tabs.Length;i++){
     ((PanelAction)tabs[i]).primary=i==index;
     tabs[i].Invalidate();
    }
    reader.Visible=index!=0;
    reader.AccessibleName=titles[index];
    if(documents[index]==null)documents[index]=index==0?"":index==1?ReadNotice("CHANGELOG.md"):index==2?ReadNotice("LICENSE"):
     index==3?ReadNotice("THIRD-PARTY.md")+"\r\n\r\n"+ReadNotice("LICENSE-windivert.txt"):ReadNotice("PRIVACY.md");
    reader.Text=documents[index];reader.Select(0,0);reader.ScrollToCaret();Invalidate();
   }
   void LineText(Graphics g,string text,int x,int y,int w,int color,bool bold=false){
    TextRenderer.DrawText(g,text,bold?strong:normal,new Rectangle(S(x),S(y),S(w),S(28)),Art.Gray(color),
     TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
   }
   protected override void OnPaint(PaintEventArgs e){
    base.OnPaint(e);var g=e.Graphics;var saved=g.Save();
    g.ScaleTransform(scale,scale);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
    using(var outline=Art.Corners(719,523,22))using(var pen=new Pen(Art.Gray(60)))g.DrawPath(pen,outline);
    Art.Wordmark(g,31,26,1.03f);Art.Line(g,52,30,73,690,73);
    Art.Box(g,30,151,660,342,18,22,43);
    if(current==0){Art.Line(g,49,55,272,665,272);Art.Star(g,206,63,301,9);}
    g.Restore(saved);
    LineText(g,Text,190,28,308,235,true);
    LineText(g,"v"+DisplayVersion(Updates.Current),540,28,108,176);
    if(current!=0)return;
    g.DrawImageUnscaled(badge,S(52),S(176));
    LineText(g,"vibeport   /   "+(ServiceHost.ClientMode?"Windows Service":"Portable"),143,172,490,246,true);
    LineText(g,(en?"Developer":"Geliştirici")+"   ·   vibekiddie",143,199,480,192);
    LineText(g,"github.com/"+Updates.Repository,143,225,510,175);
    LineText(g,en?"Keyboard shortcuts":"Klavye kısayolları",82,287,440,244,true);
    string[] keys={"F1","Ctrl + ,","Ctrl + U","Ctrl + Q","Tab / Shift + Tab","Enter / Space","Esc"};
    string[] actions=en?new[]{"About","Settings","Check updates","Quit","Move focus","Select","Back"}:
     new[]{"Hakkında","Ayarlar","Güncelleme kontrolü","Tamamen çık","Odak değiştir","Seç","Geri"};
    if(startup!=null){
     using(var separator=new Pen(Art.Gray(49)))g.DrawLine(separator,S(55),S(441),S(665),S(441));
     for(int i=0;i<startup.Length;i++)LineText(g,startup[i],52+i*210,450,208,176);
    }
    for(int i=0;i<keys.Length;i++){
     int x=i<4?53:373,y=318+(i%4)*30;
     LineText(g,keys[i],x,y,i<4?100:155,242);LineText(g,actions[i],x+(i<4?103:157),y,i<4?208:145,181);
    }
   }
   protected override void Dispose(bool disposing){
    if(disposing&&!IsDisposed){if(measured!=null)measured.ConnectionMeasured-=RefreshReadyTime;badge.Dispose();normal.Dispose();strong.Dispose();}
    base.Dispose(disposing);
   }
  }
 }
}
