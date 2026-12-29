using System;
using System.Text.RegularExpressions;
using System.Text;
using System.ServiceProcess;
using System.Windows.Forms;
using System.Net;
using System.IO;
using Microsoft.Win32;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace Vibeport {
    internal static class Previous {
        static readonly string FileName=Path.Combine(Environment.SystemDirectory,@"drivers\etc\hosts");
        static readonly Encoding Raw=Encoding.GetEncoding(28591);
        static readonly Regex Managed=new Regex(@"(?m)^[0-9.]+ ([a-zA-Z0-9.-]+) # AstraRbx-v1( joined)?\r\n");
        static string Read() {
            var f=new FileInfo(FileName);
            if(!f.Exists || f.Length>8*1024*1024 || (f.Attributes&FileAttributes.ReparsePoint)!=0) throw new IOException("hosts okunamadı.");
            return Raw.GetString(File.ReadAllBytes(FileName));
        }
        internal static string Address(){return Managed.Match(Read()).Groups[1].Value;}
        internal static string Clean(string s) {
            var list=Managed.Matches(s);
            if(list.Count!=1) throw new IOException("Tek bir eski kayıt bulunamadı.");
            Match m=list[0];
            int delta=m.Groups[2].Success && m.Index+m.Length==s.Length && m.Index>=2 && s.Substring(m.Index-2,2)=="\r\n"?2:0;
            return s.Remove(m.Index-delta,m.Length+delta);
        }
        static void Replace(string before,string after) {
            string tmp=FileName+".vibeport-"+Guid.NewGuid().ToString("N");
            try {
                using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
                    byte[] b=Raw.GetBytes(after);
                    f.Write(b,0,b.Length);f.Flush(true);
                }
                if(Read()!=before) throw new IOException("hosts başka bir uygulama tarafından değiştirildi.");
                File.Replace(tmp,FileName,null);
            } finally {if(File.Exists(tmp))File.Delete(tmp);}
            Native.DnsFlushResolverCache();
        }
        internal static async Task<bool> Unpin(Resolver resolver,string domain) {
            if(Preferences.Running("Astra")) throw new IOException("Önce eski Astra penceresini kapat.");
            string old=Read(),clean=Clean(old);
            if(domain!=Managed.Match(old).Groups[1].Value || domain!=Health.Normalize(domain))throw new IOException("Kayıt değişti.");
            Replace(old,clean);
            bool passed=false;
            try {
                await Task.Delay(850);
                var test=await Health.Test(resolver,true,domain,CancellationToken.None);
                passed=test.All;
                return passed;
            } finally {if(!passed) Replace(clean,old);}
        }
        internal static bool MatchesService(string command){
            if(String.IsNullOrWhiteSpace(command)||command.Length>32768)return false;
            string s=command.TrimStart();
            if(s.Length==0)return false;
            string path;
            if(s[0]=='"'){
                int end=s.IndexOf('"',1);
                if(end<2 || (end+1<s.Length&&!Char.IsWhiteSpace(s[end+1])))return false;
                path=s.Substring(1,end-1);
            }else{
                int end=s.IndexOfAny(new[]{' ','\t'});
                path=end<0?s:s.Substring(0,end);
            }
            return Regex.IsMatch(path,@"\A[A-Za-z]:\\(?:[^\\/:*?""<>|\x00-\x1f]+\\)*goodbyedpi\.exe\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        }
        internal static bool Registered {
            get {
                string value=Registry.GetValue(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\GoodbyeDPI","ImagePath","") as string;
                return MatchesService(value);
            }
        }
        internal static void RemoveService() {
            using(var svc=new ServiceController("GoodbyeDPI"))
                if(!Registered || svc.Status!=ServiceControllerStatus.Stopped)throw new IOException("Önce eski hizmeti durdur.");
            using(var sc=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"sc.exe"),"delete GoodbyeDPI"){
                UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Environment.SystemDirectory}))
                if(!sc.WaitForExit(5000) || sc.ExitCode!=0) throw new IOException("Hizmet kaydı kaldırılamadı.");
        }
    }
    internal partial class MainWindow {
        bool Ask(string message){return Prompt(this,english,Both("Bakım","Maintenance"),L(message),Both("Devam et","Continue"));}
        string maintenanceNote="";
        readonly System.Windows.Forms.Timer noteTimer=new System.Windows.Forms.Timer{Interval=3500};
        void ClearNote(){
            noteTimer.Stop();
            if(maintenanceNote=="")return;
            maintenanceNote="";
            Invalidate();
        }
        void ShowNote(string message,bool pending=false){
            if(exiting || optionsPage || target!=1 || (!preview && !Visible))return;
            noteTimer.Stop();
            maintenanceNote=message;
            if(!pending)noteTimer.Start();
            Invalidate();
        }
        async void Maintenance(){
            if(preview || changing)return;
            ClearNote();
            if(engine==null || report==null || !report.All || checking){Prompt(this,english,Both("Bakım","Maintenance"),L("Önce bağlantıyı başlat ve başarılı bir test sonucunu bekle."));return;}
            changing=true;UpdateTray();
            try {
                string domain=Previous.Address();
                if(domain.Length>0){
                    if(!dnsActive){Prompt(this,english,Both("Bakım","Maintenance"),L("Önce şifreli DNS’i aç."));return;}
                    if(!Ask(english?"Remove the fixed IP for "+domain+" added by Astra? It will be restored if DNS or TLS verification fails.":domain+" için önceki Astra sürümünün eklediği sabit IP kaldırılsın mı? DNS veya güvenli bağlantı testi başarısız olursa kayıt geri yüklenecek."))return;
                    ShowNote("Eski adres olmadan bağlantı sınanıyor.",true);
                    bool ok=await Task.Run(()=>Previous.Unpin(engine.Resolver,domain));
                    ShowNote(ok?"Sabit IP kaldırıldı. Güvenli bağlantı doğrulandı.":"Bağlantı doğrulanamadı. Eski IP geri yüklendi.");
                }else if(Previous.Registered){
                    if(Ask("GoodbyeDPI’ın durdurulmuş hizmet kaydı silinsin mi? Yeniden kullanmak için hizmeti tekrar kurman gerekir. WinDivert ve dosyaların korunur.")){
                        Previous.RemoveService();ShowNote("Eski hizmet kaydı kaldırıldı.");
                    }
                }else ShowNote("Kaldırılması gereken eski bir kayıt yok.");
            } catch(Exception ex){ShowNote(ex.Message);}
            finally {changing=false;if(!exiting){UpdateTray();Invalidate();}}
        }
    }
}
