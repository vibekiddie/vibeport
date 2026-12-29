using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Text;
namespace Vibeport {
 internal partial class MainWindow {
  bool quiet,delayed,lite,safe;
  internal static bool AutoEnglish(string lang){return !String.Equals(lang,"tr",StringComparison.OrdinalIgnoreCase);}
  internal static bool SystemEnglish {get{return AutoEnglish(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);}}
  bool Light {get{return lite||safe;}}
  void BeginSession(){
   if(login&&!safe){if(!requested)Power();}else Animate();
   ScheduleStartupUpdate();
  }
  Timer startupUpdate;
  void CancelStartupUpdate(){
   if(startupUpdate==null)return;
   startupUpdate.Stop();startupUpdate.Dispose();startupUpdate=null;
  }
  void ScheduleStartupUpdate(){
   if(!autoUpdate||safe||exiting||startupUpdate!=null)return;
   startupUpdate=new Timer{Interval=60000};
   startupUpdate.Tick+=StartupUpdateDue;
   startupUpdate.Start();
  }
  void StartupUpdateDue(object sender,EventArgs e){
   if(sender!=startupUpdate)return;
   CancelStartupUpdate();
   if(!exiting&&autoUpdate&&!safe)CheckUpdates(true);
  }
  static class Schema {
   internal static readonly string[] Names=keys.Concat(new[]{"English","Diagnostics","Updates","Quiet","Delay","Lite"}).ToArray();
  }
  static string[] transferKeys {get{return Schema.Names;}}
  bool[] Values(){return opts.Concat(new[]{english,diagnostics,autoUpdate,quiet,delayed,lite}).ToArray();}
  internal static string EncodeSettings(bool[] values){
   if(values.Length!=transferKeys.Length)throw new InvalidDataException();
   return "vibeport/1\n"+String.Join("\n",transferKeys.Select((k,i)=>k+"="+(values[i]?"1":"0")));
  }
  internal static bool[] DecodeSettings(string text){
   if(text==null||text.Length>2048)throw new InvalidDataException();
   string[] lines=text.Replace("\r\n","\n").TrimEnd('\n').Split('\n');
   if(lines.Length!=transferKeys.Length+1||lines[0]!="vibeport/1")throw new InvalidDataException();
   var flags=new bool[transferKeys.Length];
   for(int i=0;i<flags.Length;i++){
    string part=transferKeys[i]+"=";
    if(lines[i+1]==part+"1")flags[i]=true;
    else if(lines[i+1]!=part+"0")throw new InvalidDataException();
   }
   return flags;
  }
  internal static bool[] LoadProfile(string path){
   if(!String.Equals(Path.GetExtension(path),".vbp",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
   using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
    if(file.Length>2048)throw new InvalidDataException();
    using(var reader=new StreamReader(file,new UTF8Encoding(false,true),false))return DecodeSettings(reader.ReadToEnd().TrimStart('\uFEFF'));
   }
  }
  internal static void SaveProfile(string path,bool[] values){
   if(!String.Equals(Path.GetExtension(path),".vbp",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
   path=Path.GetFullPath(path);
   bool exists=File.Exists(path);
   if(exists){
    if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException();
    LoadProfile(path);
   }
   string tmp=Path.Combine(Path.GetDirectoryName(path),".vibeport-"+Guid.NewGuid().ToString("N")+".tmp");
   byte[] bytes=Encoding.UTF8.GetBytes(EncodeSettings(values));
   bool created=false;
   try{
    using(var file=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
     created=true;file.Write(bytes,0,bytes.Length);file.Flush(true);
    }
    if(exists)File.Replace(tmp,path,null);else File.Move(tmp,path);
    created=false;
   }finally{if(created)File.Delete(tmp);}
  }
  internal static void PersistProfile(bool[] before,bool[] after,Action<string,bool> save,Action<bool> startup){
   if(before==null||after==null||before.Length!=transferKeys.Length||after.Length!=before.Length)throw new InvalidDataException();
   int next=0;
   try{
    for(;next<after.Length;next++)if(next!=4&&before[next]!=after[next])save(transferKeys[next],after[next]);
    if(before[4]!=after[4])startup(after[4]);
   }catch(Exception original){
    Exception rollback=null;
    for(int i=next-1;i>=0;i--)if(i!=4&&before[i]!=after[i])try{save(transferKeys[i],before[i]);}catch(Exception ex){rollback=ex;}
    if(rollback!=null)throw new AggregateException(original,rollback);
    throw;
   }
  }
  void ApplySettings(bool[] after,bool reset=false){
   bool[] before=Values();
   bool reconnect=requested&&(reset||Enumerable.Range(0,8).Any(i=>(i<4||i==7)&&before[i]!=after[i]));
   PersistProfile(before,after,Preferences.Save,v=>Preferences.Startup=v);
   if(reconnect)Halt();
   if(reset){host=Health.DefaultHost;warning="";retries=0;}
   Array.Copy(after,opts,8);
   english=after[8];diagnostics=after[9];autoUpdate=after[10];if(!autoUpdate)StopAutoUpdates();quiet=after[11];delayed=after[12];lite=after[13];
   if(!diagnostics){
    if(session!=null&&session.Services!=null)session.Services.Log.Enabled=false;
    if(services!=null)services.Log.Enabled=false;
   }
   if(quiet&&notice!=null&&!notice.IsDisposed)notice.Close();

   SetLabels();DropArt();Invalidate();
   if(reconnect)StartEngine();
  }
  static Form Sheet(string title,int w,int h){
   var win=new Form{Text=title,StartPosition=FormStartPosition.CenterParent,ShowInTaskbar=false,
    BackColor=Art.Gray(15),ForeColor=Color.White,MinimizeBox=false,MaximizeBox=false,
    AutoScaleMode=AutoScaleMode.None,KeyPreview=true};
   var work=Screen.FromPoint(Cursor.Position).WorkingArea;
   using(var g=Graphics.FromHwnd(IntPtr.Zero)){
    float z=g.DpiX/96f;
    win.ClientSize=new Size(Math.Min((int)(w*z),work.Width-40),Math.Min((int)(h*z),work.Height-90));
   }
   win.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)win.Close();};
   return win;
  }
  sealed class PreferenceRow:CheckBox {
   internal string hint;
   internal Font heading;
   bool over;
   internal PreferenceRow(){DoubleBuffered=true;Cursor=Cursors.Hand;BackColor=Art.Gray(22);}
   protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);over=true;Invalidate();}
   protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);over=false;Invalidate();}
   protected override void OnPaint(PaintEventArgs e){
    var g=e.Graphics;float z=Width/538f;
    g.Clear(BackColor);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
    var state=g.Save();g.ScaleTransform(z,Height/70f);
    if(over||Focused&&ShowFocusCues)Art.Box(g,0,0,537,69,13,32,Focused&&ShowFocusCues?145:36);
    Art.Box(g,477,23,44,24,12,Checked?244:66);
    Art.Dot(g,Checked?18:204,Checked?509:489,35,9);
    g.Restore(state);
    var flags=TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis;
    TextRenderer.DrawText(g,Text,heading,new Rectangle((int)(16*z),Height/10,(int)(450*z),Height*4/10),Color.White,flags);
    TextRenderer.DrawText(g,hint,Font,new Rectangle((int)(16*z),Height/2,(int)(450*z),Height*4/10),Art.Gray(181),flags);
   }
  }
  sealed class ExtraSheet:Form {
   internal readonly Font heading,body;
   readonly float z;
   int S(int n){return (int)Math.Round(z*n);}
   internal void Put(Control c,int x,int y,int w,int h){
    c.SetBounds(S(x),S(y),S(w),S(h));Controls.Add(c);
   }
   internal ExtraSheet(MainWindow app){
    Text=app.Both("Ek seçenekler","More options");Icon=app.Icon;
    FormBorderStyle=FormBorderStyle.None;AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.CenterParent;
    ShowInTaskbar=false;DoubleBuffered=true;KeyPreview=true;BackColor=Art.Gray(13);ForeColor=Color.White;
    var area=Screen.FromControl(app).WorkingArea;
    using(var g=Graphics.FromHwnd(IntPtr.Zero))z=Math.Min(g.DpiX/96f,Math.Min(area.Width/644f,area.Height/634f));
    ClientSize=new Size(S(604),S(594));Round(this,S(22));
    body=new Font("Segoe UI",Math.Max(9,S(14)),GraphicsUnit.Pixel);
    heading=new Font("Segoe UI Semibold",Math.Max(10,S(17)),GraphicsUnit.Pixel);Font=body;
    Put(new Label{Text=Text,TextAlign=ContentAlignment.MiddleLeft,Font=heading},184,19,314,43);
    var x=PanelButton("×",false,Close);x.AccessibleName=app.Both("Kapat","Close");x.Font=heading;Put(x,536,21,40,40);CancelButton=x;
    Put(new Label{Text=app.Both("Görünüm ve başlangıç","Display and startup"),Font=heading,TextAlign=ContentAlignment.MiddleLeft},54,83,326,34);
    Put(new Label{Text=app.Both("Ayar yedeği","Settings backup"),Font=heading,TextAlign=ContentAlignment.MiddleLeft},54,363,492,34);
   }
   protected override void OnPaint(PaintEventArgs e){
    base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;g.ScaleTransform(z,z);
    using(var path=Art.Corners(603,593,22))using(var p=new Pen(Art.Gray(61)))g.DrawPath(p,path);
    Art.Wordmark(g,28,24,1.02f);Art.Line(g,48,28,73,576,73);
    Art.Star(g,210,39,100,9);Art.Star(g,210,39,380,9);
    Art.Box(g,27,124,550,231,18,22,44);
    Art.Line(g,45,49,201,555,201);Art.Line(g,45,49,277,555,277);
    Art.Box(g,27,403,550,112,18,22,44);
   }
   protected override void Dispose(bool disposing){
    if(disposing&&!IsDisposed){heading.Dispose();body.Dispose();}base.Dispose(disposing);
   }
  }
  void Extras(){
   if(preview||changing)return;
   using(var d=CreateExtras())d.ShowDialog(this);
  }
  internal Form CreateExtras(){
    var d=new ExtraSheet(this);
    var choices=new[]{Both("Sessiz mod","Quiet mode"),Both("Gecikmeli başlangıç","Delayed startup"),Both("Hafif görünüm","Lite mode")};
    var hints=new[]{Both("Masaüstü bildirimlerini gizle.","Hide desktop notifications."),Both("Windows oturumu açıldığında 30 saniye bekle.","Wait 30 seconds after signing in to Windows."),Both("Hareket efektlerini ve arka plan dalgalarını kapat.","Disable motion effects and background waves.")};
    var values=Values();
    if(preview||ServiceHost.ClientMode){
     Button mode=null;
     bool early=preview||Preferences.SelectedMode(opts[4],opts[4]&&UserSignIn.Early,Preferences.PreferEarly);
     Func<string> caption=()=>early?Both("Erken başlat · Açık","Early start · On"):Both("Erken başlat · Kapalı","Early start · Off");
     mode=PanelButton(caption(),false,delegate{
      if(preview)return;
      try{
       Preferences.SelectMode(opts[4],!early,v=>UserSignIn.Change(v),v=>Preferences.Save(Preferences.EarlyKey,v));
       early=!early;
       mode.Text=caption();
      }catch(Exception){
       Prompt(d,english,Both("Başlangıç","Startup"),Both("Başlangıç değiştirilemedi. Görev Zamanlayıcı erişimini ve mevcut başlangıç kaydını kontrol et.","Could not change startup. Check Task Scheduler access and your current startup entry."),null);
       return;
      }
      if(!opts[4]){
       Prompt(d,english,Both("Başlangıç","Startup"),Both("Tercih kaydedildi. Windows ile başlat hâlâ kapalı.","Preference saved. Start with Windows remains off."),null);
       return;
      }
      if(early&&delayed){
       Prompt(d,english,Both("Başlangıç","Startup"),Both("Erken başlatma açık. Gecikmeli başlangıç da açık olduğu için bağlantı 30 saniye bekler.","Early start is on. Delayed startup still adds a 30-second wait."),null);
       return;
      }
      Prompt(d,english,Both("Başlangıç","Startup"),early?
       Both("Erken başlatma etkin. Bir sonraki oturumda bağlantı süresini F1 ekranından kontrol edebilirsin.","Early start enabled. Check F1 after your next sign-in."):
       Both("Normal Windows başlangıcına dönüldü.","Standard Windows startup restored."),null);
     });
     mode.AccessibleDescription=Both("Oturum açılışında çalışacak yöntemi değiştir.","Switch the sign-in launch method.");
     d.Put(mode,392,82,178,36);
    }
    for(int i=0;i<3;i++){
     int j=11+i;
     var c=new PreferenceRow{Text=choices[i],hint=hints[i],AccessibleName=choices[i],AccessibleDescription=hints[i],heading=d.heading,Checked=values[j]};
     c.CheckedChanged+=delegate{
      if(c.Checked==values[j])return;
      try{Preferences.Save(transferKeys[j],c.Checked);values[j]=c.Checked;}
      catch{c.Checked=values[j];Prompt(d,english,Both("Kaydetme hatası","Save failed"),Both("Windows izinlerini kontrol edip tekrar dene.","Check Windows permissions and try again."));return;}
      quiet=values[11];delayed=values[12];lite=values[13];
      if(quiet&&notice!=null&&!notice.IsDisposed)notice.Close();
      if(j==13){DropArt();Animate();Invalidate();}
     };
     d.Put(c,33,129+i*76,538,70);
    }
    var message=new Label{ForeColor=Art.Gray(185),BackColor=Art.Gray(22),TextAlign=ContentAlignment.MiddleLeft,Text=Both("Dosyada yalnızca ayarlar bulunur. Tanı kayıtları aktarılmaz.","Only preferences are saved. Diagnostic logs are excluded.")};
    var actions=new Panel{BackColor=Art.Gray(22)};
    d.Put(actions,43,457,518,42);
    foreach(bool importing in new[]{false,true}){
     var button=PanelButton(importing?Both("Ayarları içe aktar","Import settings"):Both("Ayarları dışa aktar","Export settings"),false,delegate{
      using(FileDialog file=importing?(FileDialog)new OpenFileDialog():new SaveFileDialog{FileName="vibeport.vbp"}){
       file.Filter="vibeport (*.vbp)|*.vbp";file.DefaultExt="vbp";file.RestoreDirectory=true;
       if(file.ShowDialog(d)!=DialogResult.OK)return;
       try{
        if(!importing){
         SaveProfile(file.FileName,Values());
         message.Text=Both("Ayarlar kaydedildi.","Settings exported.");return;
        }
        bool[] flags=LoadProfile(file.FileName);
        Func<bool,string> state=v=>v?Both("Açık","On"):Both("Kapalı","Off");
        string prompt=Both("Ayarlar değiştirilsin mi? Bağlantı yeniden başlayabilir.","Replace settings? The connection may restart.")+
         "\n\n"+Both("Windows ile başlat","Launch at sign-in")+" · "+state(flags[4])+
         "\n"+Both("Yerel tanı","Local diagnostics")+" · "+state(flags[9])+
         "\n"+Both("Güncelleme sorgusu","Startup update check")+" · "+state(flags[10]);
        if(!Prompt(d,english,Both("Ayarları içe aktar","Import preferences"),prompt,Both("İçe aktar","Import")))return;
        if(changing||exiting||downloading||updating){
         message.Text=Both("Devam eden işlem bitince tekrar dene.","Try again when the current operation finishes.");return;
        }
        ApplySettings(flags);d.Close();
       }catch(AggregateException){message.Text=Both("Bazı ayarlar geri alınamadı. Tercihleri kontrol et.","Some changes could not be undone. Review preferences.");}
       catch(InvalidDataException){message.Text=Both("Geçerli bir .vbp yedeği veya yeni bir dosya adı seç.","Select a valid .vbp backup or a new filename.");}
       catch(Exception){message.Text=Both("İşlem başarısız. Dosyayı ve izinleri kontrol et.","Operation failed. Check the file and permissions.");}
      }
     });
     int width=actions.Width*252/518;
     button.SetBounds(importing?actions.Width-width:0,0,width,actions.Height);
     button.Font=d.heading;actions.Controls.Add(button);
    }
    d.Put(message,47,409,510,44);
    var close=PanelButton(Both("Bitti","Done"),true,()=>d.Close());close.Font=d.heading;d.Put(close,420,531,157,42);
    d.Put(new Label{Text=Both("Değişiklikler otomatik kaydedilir.","Changes are saved automatically."),ForeColor=Art.Gray(177),TextAlign=ContentAlignment.MiddleLeft},30,530,373,44);
    return d;
  }
  internal static string DisplayVersion(Version v){return v.ToString(v.Revision>0?4:v.Build>=0?3:2);}
  internal static string CompareRelease(Version from,Version to){
   return DisplayVersion(from)+"   →   "+DisplayVersion(to);
  }
  void ReleaseInfo(){
   if(release==null||updating||downloading)return;
   var candidate=release;
   bool fetch=false;
   using(var d=Sheet("vibeport  /  "+release.tag_name,565,450))
   using(var font=new Font("Segoe UI",10f)){
    d.Padding=new Padding(16);d.Font=font;
    var notes=new TextBox{ReadOnly=true,Multiline=true,Dock=DockStyle.Fill,ScrollBars=ScrollBars.Vertical,BackColor=Art.Gray(22),ForeColor=Color.White,BorderStyle=BorderStyle.None};
    notes.Text=String.IsNullOrWhiteSpace(release.body)?Both("Bu sürüm için not yayımlanmamış.","No release notes provided."):release.body.Replace("\r\n","\n").Replace("\n","\r\n");
    var get=PanelButton(ServiceHost.ClientMode?Both("Güncelleştir","Update now"):Both("İndir ve doğrula","Download & verify"),true,()=>{fetch=true;d.Close();});
    get.Dock=DockStyle.Bottom;get.Height=font.Height*3;
    var head=new Label{Text=Both("Yenilikler","What's new")+"    ·    "+CompareRelease(Updates.Current,Updates.VersionOf(candidate)),Dock=DockStyle.Top,Height=font.Height*3,TextAlign=ContentAlignment.MiddleLeft};
    d.Controls.Add(notes);d.Controls.Add(head);d.Controls.Add(get);d.ShowDialog(this);
   }
   if(fetch&&!exiting&&candidate==release)DownloadUpdate();
  }
 }
}
