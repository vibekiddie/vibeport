using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
partial class Setup {
 static bool DefaultEnglish {get{return System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en";}}
 bool english,translating;
 Pill lang;
 static readonly string[,] words={
  {"Sürücü paketle eşleşmiyor. Yüklü sürümü kaldırıp yeniden kur.","Driver mismatch. Uninstall the current version and install again."},
  {"Güncelle","Update"},
  {"Güncelleme hazır","Update available"},
  {"vibeport güncelleniyor…","Updating vibeport…"},
  {"Güncelleme tamamlandı","Update complete"},
  {"Güncelleme tamamlanmadı","Update incomplete"},
  {"Daha yeni sürüm kurulu","Newer version installed"},
  {"Sürüm doğrulanamadı","Version unavailable"},
  {"Bu paket daha eski. Kurulu sürüm korunacak.","This package is older. Your current version will be kept."},
  {"Kurulu sürüm belirlenemedi. Kurulum durduruldu.","Setup stopped because the installed version could not be determined."},
  {"Aynı sürüm kurulu. Dosyaları onarabilir veya uygulamayı kaldırabilirsin.","This version is already installed. Repair the files or remove the app."},
  {"Güncelleme sırasında uygulama kapanır. Ayarların korunur.","The app will close during the update. Your preferences will be kept."},
  {"Masaüstü kısayolu","Desktop shortcut"},
  {"Paket bütünlüğü kontrol ediliyor.","Checking package integrity."},
  {"Uygulama dosyaları kaldırılıyor.","Removing application files."},
  {"Dosyalar ve kısayollar hazırlanıyor.","Preparing files and shortcuts."},
  {"Değişiklikler kaydediliyor.","Saving changes."},
  {"Dosyalar doğrulanıyor.","Verifying files."},

  {"Küçült","Minimize"},
  {"vibeport kurulu","vibeport is installed"},
  {"vibeport kurulumu","Install vibeport"},
  {"Uygulama dosyalarını onar veya vibeport’u kaldır.","Repair application files or remove vibeport."},
  {"Tüm kullanıcılar için   ·   ","All users   ·   "},
  {"vibeport Network   ·   İsteğe bağlı Windows hizmeti","vibeport Network   ·   On-demand Windows service"},
  {".NET Framework 4.8 indirilecek     ·     WinDivert 2.2 pakete dahil",".NET Framework 4.8 will download     ·     WinDivert 2.2 included"},
  {"Kullanıcı tercihlerimi de sil","Also delete my preferences"},
  {"Kullanıcı tercihlerin korunur.","Your preferences will be kept."},
  {"Kaldır","Uninstall"},
  {"Onar","Repair"},
  {"Kur","Install"},
  {"vibeport Network   ·   Windows hizmeti","vibeport Network   ·   Windows service"},
  {"Masaüstündeki tanı dosyaları korunur.","Desktop diagnostic files will be kept."},
  {"Vazgeç","Cancel"},
  {"Evet, kaldır","Yes, uninstall"},
  {"vibeport kaldırılsın mı?","Remove vibeport?"},
  {"Açık vibeport oturumu kapatılacak.\nUygulama dosyaları ve kısayollar kaldırılacak.","The running app will close.\nApplication files and shortcuts will be removed."},
  {"vibeport • Kaldır","vibeport • Uninstall"},
  {"Uygulama, ağ hizmeti ve kısayollar kaldırılacak.\nMasaüstündeki tanı dosyaları korunacak.","The app, network service and shortcuts will be removed.\nDesktop diagnostic files will be kept."},
  {"Açık vibeport oturumu otomatik kapatılacak.","The running app will close automatically."},
  {"vibeport kuruluyor…","Installing vibeport…"},
  {".NET Framework 4.8 gerekiyor",".NET Framework 4.8 required"},
  {"İşleniyor…","Working…"},
  {"Bitir","Finish"},
  {"Kurulum dosyaları ve kısayollar kaldırıldı.","Application files and shortcuts removed."},
  {" dosyanın bütünlüğü doğrulandı"," files verified"},
  {"Kapanışta kullanıcı tercihlerin silinecek.","Your preferences will be deleted on exit."},
  {"Kullanıcı tercihlerin korundu.","Your preferences were kept."},


  {"Paket doğrulanamadı.","Package verification failed."},
  {"Bağlantılı kurulum yolu kabul edilmiyor. ","Linked installation path rejected. "},
  {"Dosya listesi geçersiz.","Invalid file list."},
  {"Dosya doğrulanamadı. Onarımı çalıştır. ","File verification failed. Run Repair. "},
  {"Beklenmeyen dosya kaydı.","Unexpected file entry."},
  {"Eski uygulama sürümü tanınmadı.","Unknown legacy version."},
  {"Başlangıç görevi tanınmadı.","Unknown startup task."},
  {"Devam eden işlem bitmedi. Uygulama korunarak işlem durduruldu.","An operation is pending. Setup stopped without closing the app."},
  {"vibeport kapatılamadı.","Could not close vibeport."},
  {"Aynı adlı farklı bir Windows hizmeti var. Kurulum durduruldu.","A different Windows service uses this name. Setup stopped."},
  {"Windows 10 veya 11 x64 gerekli.","Windows 10 or 11 x64 required."},
  {"Windows curl.exe eksik. Windows Update ile sistemi güncelleyip tekrar dene.","Windows curl.exe is missing. Run Windows Update and try again."},
  {"Windows kurulum kaydı bulunamadı.","Windows installation record missing."},
  {"Kurulum durumu değişti. Sihirbazı yeniden aç.","Installation changed. Reopen setup."},
  {"Hedef klasör dolu. Önce eski kurulumu kaldır veya klasörü yedekleyip taşı.","The folder is occupied. Remove the old installation or back up and move it."},
  {".NET Framework 4.8 gerekli",".NET Framework 4.8 required"},
  {"Microsoft yükleyicisi indirilip imzası doğrulanacak.\nİnternet bağlantısı gerekir. Bilgisayar otomatik olarak yeniden başlamaz.","Setup will download and verify the Microsoft installer.\nInternet required. Your PC will not restart automatically."},
  {"Microsoft .NET Framework 4.8 lisans koşullarını kabul ediyor musun?","Do you accept the Microsoft .NET Framework 4.8 license terms?"},
  {"Koşullar   ·   microsoft.com/useterms","Terms   ·   microsoft.com/useterms"},
  {"Kabul et ve kur","Accept and install"},
  {"Geçici klasör zaten var.","Temporary folder already exists."},
  {"vibeport kapatılıyor…","Closing vibeport…"},
  {"Sistem tepsisi kontrol ediliyor.","Checking the system tray."},
  {".NET Framework kuruluyor…","Installing .NET Framework…"},
  {"Microsoft yükleyicisi indiriliyor, doğrulanıyor ve çalıştırılıyor.","Downloading, verifying and running the Microsoft installer."},
  {"Windows’u yeniden başlatıp kurulumu tekrar aç.","Restart Windows and reopen setup."},
  {".NET kurulumu tamamlanmadı. Microsoft yükleyici kodu ",".NET installation failed. Microsoft installer code "},
  {"vibeport kaldırılıyor…","Removing vibeport…"},
  {"Dosyalar onarılıyor…","Repairing files…"},
  {"Kurulum iptal edildi.","Installation canceled."},
  {"Önceki sürümü Windows Ayarları üzerinden kaldırıp bu Setup dosyasını tekrar aç.","Remove the previous version in Windows Settings and run setup again."},
  {"Başka bir yükleme sürüyor. Bitmesini bekleyip tekrar dene.","Another installation is running. Wait for it to finish and retry."},
  {"Hata kodu ","Error code "},
  {"  ·  Kayıt dosyası\n","  ·  Log file\n"},
  {"Windows kurulum kaydı doğrulanamadı. Kurulumu tekrar aç.","Could not verify installation. Reopen setup."},
  {"Kaldırma işlemi doğrulanıyor.","Verifying removal."},
  {"Dosyalar doğrulanıyor…","Verifying files…"},
  {"Kurulan dosyalar paketle karşılaştırılıyor.","Comparing installed files with the package."},
  {"Kaldırma kaydı doğrulanamadı. Bu Setup dosyasını sakla ve Onar seçeneğini kullan.","Could not verify the uninstall entry. Keep setup and run Repair."},
  {"Yeniden başlatma gerekli","Restart required"},
  {"vibeport kaldırıldı","vibeport removed"},
  {"Onarım tamamlandı","Repair complete"},
  {"vibeport hazır","vibeport is ready"},
  {"İşlemi tamamlamak için Windows’u yeniden başlat.","Restart Windows to finish."},
  {"Kurulum sihirbazını kapatabilirsin.","You can close setup."},
  {"Başlat menüsünden vibeport’u açabilirsin.","Open vibeport from the Start menu."},
  {"Başlangıç tercihi kontrol edilemedi. Ayarları denetle.","Could not verify startup preference. Check Settings."},
  {"Eski kurulum tamamen temizlenemedi. Eski dosyaları ve görevleri kontrol et.","Legacy cleanup incomplete. Check old files and tasks."},
  {"vibeport açılıyor…","Opening vibeport…"},
  {"Kaldırma tamamlanmadı","Removal incomplete"},
  {"Onarım gerekiyor","Repair needed"},
  {"Kurulum tamamlanmadı","Installation incomplete"},
  {"Dosyalar Windows yeniden başlatıldığında güncellenecek.","Files will update when Windows restarts."},
  {"Kaldırma tamamlandı fakat kullanıcı ayarları temizlenemedi.","Removal complete, but preferences could not be deleted."},
  {"Kurulum için yönetici izni gerekiyor.","Administrator permission required."},
  {"Kurulum sihirbazı zaten açık.","Setup is already open."},
  {"Kurulum başlatılamadı. ","Could not start setup. "},
  {"Microsoft imzası doğrulanamadı.","Could not verify the Microsoft signature."},
  {"Beklenmeyen yayıncı.","Unexpected publisher."},
  {"Microsoft adresi doğrulanamadı.","Could not verify Microsoft URL."},
  {"İndirme tamamlanamadı.","Download failed."},
  {"Microsoft yükleyicisi indirilirken süre doldu.","Microsoft installer download timed out."},

  {"Microsoft yükleyicisi indirilemedi.","Could not download the Microsoft installer."},
  {"Kapat","Close"},
  {"vibeport • Kurulum","vibeport • Setup"},
  {"Güncelleme geri alındı.","Update rolled back."},
  {"Geri alma doğrulanamadı. Onar seçeneğini kullan.","Rollback not confirmed. Run Repair."},
 };
 internal static string Localize(string value,bool en){
  if(String.IsNullOrEmpty(value))return value;
  if(value.Contains("\n")){
   string[] lines=value.Split('\n');
   for(int i=0;i<lines.Length;i++)if(lines[i].Length>0){
    for(int j=0;j<words.GetLength(0);j++)if(value==words[j,en?0:1])return words[j,en?1:0];
    lines[i]=Localize(lines[i],en);
   }
   return String.Join("\n",lines);
  }
  value=value.Replace(en?"  ·  Kayıt dosyası":"  ·  Log file",en?"  ·  Log file":"  ·  Kayıt dosyası");
  int a=en?0:1;int best=-1;
  for(int i=0;i<words.GetLength(0);i++){
   string key=words[i,a];
   if(value==key)return words[i,1-a];
   if((key.EndsWith(" ")&&value.StartsWith(key,StringComparison.Ordinal))||(key.StartsWith(" ")&&value.EndsWith(key,StringComparison.Ordinal)))best=i;
  }
  return best<0?value:value.Replace(words[best,a],words[best,1-a]);
 }
 void TranslateControl(Control c){
  if(translating)return;
  translating=true;
  try{c.Text=Localize(c.Text,english);if(c.AccessibleName!=null)c.AccessibleName=Localize(c.AccessibleName,english);c.Invalidate();}
  finally{translating=false;}
 }
 internal void SetEnglish(bool en){
  english=en;lang.Text=en?"TR":"EN";lang.AccessibleName=en?"Türkçe":"English";
  Text=Localize(Text,en);
  foreach(Control c in Controls)if(c!=lang)TranslateControl(c);
 }

 static Color Gray(int n){return Color.FromArgb(n,n,n);}
 static GraphicsPath Shape(RectangleF r,float radius){
  var p=new GraphicsPath();float d=radius*2;
  p.AddArc(r.Left,r.Top,d,d,180,90);p.AddArc(r.Right-d,r.Top,d,d,270,90);
  p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.Left,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;
 }
 class Pill:Button {
  bool hover,pressed;public bool primary;
  public Pill(){FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;DoubleBuffered=true;}
  protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
  protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=pressed=false;Invalidate();}
  protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);pressed=true;Invalidate();}
  protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);pressed=false;Invalidate();}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Parent.BackColor);
   using(var path=Shape(new RectangleF(1,1,Width-2,Height-2),Height/2f-1))
   using(var b=new SolidBrush(Gray(!Enabled?45:primary?(pressed?191:hover?255:236):(pressed?57:hover?48:28))))
   using(var pen=new Pen(Gray(Focused&&ShowFocusCues?134:primary?235:52),2)){
    g.FillPath(b,path);g.DrawPath(pen,path);
   }
   if(Text=="×"){
    float x=Width*.5f,y=Height*.5f,r=Math.Min(Width,Height)*.13f;
    using(var p=new Pen(Gray(Enabled?235:150),Math.Max(1.4f,r*.32f))){
     p.StartCap=p.EndCap=LineCap.Round;
     g.DrawLine(p,x-r,y-r,x+r,y+r);g.DrawLine(p,x-r,y+r,x+r,y-r);
    }
    return;
   }
   TextRenderer.DrawText(g,Text,Font,ClientRectangle,Gray(!Enabled?150:primary?12:237),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
  }
 }
 class Switch:CheckBox {
  public Switch(){DoubleBuffered=true;Cursor=Cursors.Hand;Text="Masaüstü kısayolu";AccessibleName=Text;}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;float k=Height/42f;g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
   TextRenderer.DrawText(g,Text,Font,ClientRectangle,Gray(Enabled?229:120),TextFormatFlags.Left|TextFormatFlags.VerticalCenter);
   g.ScaleTransform(k,k);float x=Width/k-46;
   using(var path=Shape(new RectangleF(x,9,44,24),12))
   using(var b=new SolidBrush(Gray(Checked?235:65))){g.FillPath(b,path);g.FillEllipse(Checked?Brushes.Black:Brushes.White,x+(Checked?23:3),12,18,18);}
   g.ResetTransform();if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle,Color.White,BackColor);
  }
 }
 Bitmap art;
 float scale;
 bool repair,remove;
 Label status,details,info,note;
 Switch desktop,erase;
 bool fitReady,fitPending;
 Pill next,cancel,uninstall;
 bool confirm,netConsent,removeOnly;
 class Track:Control {
  public int stage;
  public Track(){DoubleBuffered=true;}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   float w=(Width-24)/4f;
   for(int i=0;i<4;i++)using(var path=Shape(new RectangleF(i*(w+8),1,w-1,Height-2),(Height-2)/2f))
   using(var b=new SolidBrush(Gray(i<stage?236:54)))g.FillPath(b,path);
  }
 }
 Track progress;
 void Step(int n){
  if(busy && progress.stage>n)return;
  progress.stage=n;progress.Invalidate();
  info.Text="0"+n+"    /    04";
  details.Text=n==1?"Paket bütünlüğü kontrol ediliyor.":n==2?(remove?"Uygulama dosyaları kaldırılıyor.":"Dosyalar ve kısayollar hazırlanıyor."):n==3?"Değişiklikler kaydediliyor.":"Dosyalar doğrulanıyor.";
 }
 bool busy,done,restart;
 int S(int n){return (int)Math.Round(n*scale);}
 Font Face(int px,bool bold){return new Font(bold?"Segoe UI Semibold":"Segoe UI",px*scale,FontStyle.Regular,GraphicsUnit.Pixel);}
 T Add<T>(T c,int x,int y,int w,int h,int px,bool bold=false) where T:Control {
  c.Tag=new int[]{x,y,w,h,px,bold?1:0};c.SetBounds(S(x),S(y),S(w),S(h));c.Font=Face(px,bold);Controls.Add(c);return c;
 }
 Label Center(string s,int y,int h,int px,int shade,bool bold=false){
  return Add(new Label{Text=s,TextAlign=ContentAlignment.MiddleCenter,ForeColor=Gray(shade),UseMnemonic=false},20,y,660,h,px,bold);
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);var g=e.Graphics;g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;
  g.InterpolationMode=InterpolationMode.HighQualityBicubic;
  g.DrawImage(art,new Rectangle(0,41,700,226),0,96,900,291,GraphicsUnit.Pixel);
  g.DrawImage(art,new Rectangle(23,17,126,33),32,19,144,38,GraphicsUnit.Pixel);
  using(var pen=new Pen(Gray(42))){g.DrawRectangle(pen,0,0,699,589);g.DrawLine(pen,65,370,635,370);g.DrawLine(pen,65,470,635,470);}
 }
 protected override void Dispose(bool disposing){if(disposing&&art!=null)art.Dispose();base.Dispose(disposing);}
 void Fit(Screen target=null){
  var screen=target??Screen.PrimaryScreen;
  if(screen==null||screen.WorkingArea.Width<100||screen.WorkingArea.Height<100)return;
  Rectangle desired;float z;
  using(var g=Graphics.FromHwnd(IntPtr.Zero))desired=WindowFit.Center(screen.WorkingArea,700,590,g.DpiX,out z);
  if(target!=null)desired.Location=WindowFit.Clamp(screen.WorkingArea,desired.Size,Location);
  SuspendLayout();
  try{
   if(scale!=z){
    scale=z;
    foreach(Control c in Controls){
     var spec=c.Tag as int[];if(spec==null)continue;
     c.SetBounds(S(spec[0]),S(spec[1]),S(spec[2]),S(spec[3]));
     var old=c.Font;c.Font=Face(spec[4],spec[5]!=0);old.Dispose();
    }
    if(next!=null)next.Left=S(busy||done||(blocked&&!removeOnly)||(!repair&&!netConsent)?226:325);
   }
   if(Bounds!=desired)Bounds=desired;
  }finally{ResumeLayout(false);}
  Invalidate(true);
 }
 protected override void OnLoad(EventArgs e){if(ShowInTaskbar)Fit();base.OnLoad(e);}
 protected override void OnResizeEnd(EventArgs e){
  base.OnResizeEnd(e);
  if(fitReady&&WindowState==FormWindowState.Normal)Fit(Screen.FromRectangle(Bounds));
 }
 protected override void WndProc(ref Message m){
  base.WndProc(ref m);
  if(fitReady&&!fitPending&&IsHandleCreated&&(m.Msg==0x7E||m.Msg==0x02E0||(m.Msg==0x1A&&m.WParam==(IntPtr)47))){
   fitPending=true;
   BeginInvoke((Action)delegate{fitPending=false;if(!IsDisposed&&WindowState==FormWindowState.Normal)Fit();});
  }
  if(m.Msg==0x84&&m.Result==(IntPtr)1){
   var p=PointToClient(new Point(unchecked((int)m.LParam.ToInt64())));
   if(p.Y<S(60)&&p.X<S(500))m.Result=(IntPtr)2;
  }
 }
 void ShowChoice(){
  if(!repair)return;
  status.Text=blocked?(found==null?"Sürüm doğrulanamadı":"Daha yeni sürüm kurulu"):updating?"Güncelleme hazır":"vibeport kurulu";
  details.Text=found==null?"—":updating?Display(found)+"    →    "+Display(PackageVersion):"vibeport   "+Display(found);
  info.Text=blocked?(found==null?"Kurulu sürüm belirlenemedi. Kurulum durduruldu.":"Bu paket daha eski. Kurulu sürüm korunacak."):
      updating?"Güncelleme sırasında uygulama kapanır. Ayarların korunur.":"Aynı sürüm kurulu. Dosyaları onarabilir veya uygulamayı kaldırabilirsin.";
  note.Visible=false;uninstall.Visible=!blocked;next.Text=Primary;next.Left=S(blocked?226:325);
 }
 public Setup():this(Installed(),null,true){}
 internal Setup(bool maintenance):this(maintenance,PackageVersion,false){}
 internal Setup(bool maintenance,Version detected,bool live=false){
  found=maintenance?(live?ReadInstalled():detected):null;
  AutoScaleMode=AutoScaleMode.None;DoubleBuffered=true;
  using(var s=typeof(Setup).Assembly.GetManifestResourceStream("home"))
  using(var img=Image.FromStream(s))art=new Bitmap(img);
  Text="vibeport • Kurulum";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  FormBorderStyle=FormBorderStyle.None;MaximizeBox=false;StartPosition=FormStartPosition.Manual;Fit();
  ClientSize=new Size(S(700),S(590));BackColor=Gray(12);ForeColor=Gray(248);
  repair=maintenance;
  Add(new Label{Text="2.9.20   /   x64",TextAlign=ContentAlignment.MiddleLeft,ForeColor=Gray(156)},159,19,122,30,13);
  var min=Add(new Pill{Text="−",AccessibleName="Küçült",TabStop=false},596,15,35,35,18);
  min.Click+=delegate{WindowState=FormWindowState.Minimized;};
  cancel=Add(new Pill{Text="×",AccessibleName="Kapat",TabStop=false},642,15,35,35,21);
  cancel.Click+=delegate{Close();};CancelButton=cancel;
  status=Center(repair?"vibeport kurulu":"vibeport kurulumu",263,50,34,248,true);
  details=Center(repair?"Uygulama dosyalarını onar veya vibeport’u kaldır.":"Tüm kullanıcılar için   ·   "+folder,312,51,15,185);
  info=Center(Ready()?"vibeport Network   ·   İsteğe bağlı Windows hizmeti":".NET Framework 4.8 indirilecek     ·     WinDivert 2.2 pakete dahil",376,40,15,195);
  erase=Add(new Switch{Text="Kullanıcı tercihlerimi de sil",AccessibleName="Kullanıcı tercihlerimi de sil",Visible=false},182,417,336,42,15);
  desktop=Add(new Switch{Visible=!repair},225,417,250,42,15);
  note=Center("Kullanıcı tercihlerin korunur.",417,42,15,205);note.Visible=repair;
  progress=Add(new Track{Visible=false},150,435,400,8,12);
  uninstall=Add(new Pill{Text="Kaldır",Visible=repair},131,503,176,54,17,true);
  next=Add(new Pill{Text=repair?"Onar":"Kur",primary=true},repair?325:226,503,248,54,17,true);
  next.Click+=delegate(object sender,EventArgs e){
   if(removeOnly||blocked){Close();return;}
   if(netConsent){Run(sender,e);return;}
   if(confirm){confirm=false;erase.Visible=erase.Checked=false;uninstall.Text="Kaldır";ShowChoice();return;}
   Run(sender,e);
  };AcceptButton=next;
  uninstall.Click+=delegate(object sender,EventArgs e){
   if(removeOnly){Run(uninstall,e);return;}
   if(netConsent){Close();return;}
   if(confirm){Run(uninstall,e);return;}
   confirm=true;note.Visible=false;erase.Visible=true;info.Text="Masaüstündeki tanı dosyaları korunur.";next.Text="Vazgeç";uninstall.Text="Evet, kaldır";
   status.Text="vibeport kaldırılsın mı?";
   details.Text="Açık vibeport oturumu kapatılacak.\nUygulama dosyaları ve kısayollar kaldırılacak.";
  };
  ShowChoice();
  lang=Add(new Pill(),504,15,78,35,13,true);
  lang.Click+=delegate{SetEnglish(!english);};
  foreach(Control c in Controls)if(c!=lang)c.TextChanged+=delegate(object sender,EventArgs e){TranslateControl((Control)sender);};
  SetEnglish(DefaultEnglish);
  fitReady=true;
  FormClosing+=delegate(object s,FormClosingEventArgs e){if(busy&&e.CloseReason==CloseReason.UserClosing)e.Cancel=true;};
 }
 internal void RemovalScreen(){
  removeOnly=true;repair=true;
  Text=Localize("vibeport • Kaldır",english);
  status.Text="vibeport kaldırılsın mı?";
  details.Text="Uygulama, ağ hizmeti ve kısayollar kaldırılacak.\nMasaüstündeki tanı dosyaları korunacak.";
  desktop.Visible=false;note.Visible=true;
  uninstall.Visible=true;next.Left=S(325);
  RemovalButtons();ActiveControl=next;
 }
 void RemovalButtons(){
  uninstall.Text="Evet, kaldır";next.Text="Vazgeç";
  info.Text="Açık vibeport oturumu otomatik kapatılacak.";
  note.Visible=false;erase.Visible=true;
 }
 internal void PreviewProgress(){Working(true);status.Text="vibeport kuruluyor…";Step(2);}
 void Working(bool active){
  erase.Visible=false;
  busy=active;desktop.Enabled=next.Enabled=cancel.Enabled=uninstall.Enabled=!active;progress.Visible=active;
  desktop.Visible=!active&&!repair&&!done;note.Visible=repair&&!active;uninstall.Visible=repair&&!active&&!done;
  uninstall.Text="Kaldır";next.Left=S(active||done||!repair?226:325);
  if(active){progress.stage=0;Step(1);}
  else info.Text=Ready()?"vibeport Network   ·   İsteğe bağlı Windows hizmeti":".NET Framework 4.8 gerekiyor";
  next.Text=active?"İşleniyor…":done?"Bitir":Primary;
  if(!done)note.Text="Kullanıcı tercihlerin korunur.";
  if(removeOnly&&!active&&!done){uninstall.Visible=true;next.Left=S(325);RemovalButtons();}
  if(done){
   desktop.Visible=uninstall.Visible=false;next.Left=S(226);
   info.Text=remove?"Kurulum dosyaları ve kısayollar kaldırıldı.":PayloadFiles.Length+" dosyanın bütünlüğü doğrulandı";
   note.Visible=true;note.Text=remove?(erase.Checked?"Kapanışta kullanıcı tercihlerin silinecek.":"Kullanıcı tercihlerin korundu."):"vibeport    /    2.9.20    •    x64";
  }
 }
}
