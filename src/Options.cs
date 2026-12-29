using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
namespace Vibeport {
    internal partial class MainWindow {
        bool english,optionsPage,diagnostics,autoUpdate,updating;
        readonly CancellationTokenSource lookupStop=new CancellationTokenSource();
        Version latest;
        Updates.Release release;
        bool downloading;
        CancellationTokenSource downloadStop;
        bool updateError;
        string preferenceError="";
        string L(string s){return english?Language.Translate(s):s;}
        string Both(string tr,string en){return english?en:tr;}
        void SetLabels(){
            AccessibleName=L("vibeport bağlantı yöneticisi");
            if(menu==null){UpdateTray();return;}
            menu.Items[2].Text=L("vibeport’u aç");diagnose.Text=L("Bağlantıyı sına");menu.Items[9].Text=L("Çıkış");
            traySettings.Text=Both("Ayarlar","Settings");trayAbout.Text=Both("Hakkında","About");
            UpdateTray();
        }
        void Option(int id){
            if(id==9){ClearNote();preferenceError="";optionsPage=!optionsPage;focus=9;hot=-1;Cursor=Cursors.Default;hits.Clear();Animate();return;}
            if(id==22){if(!preview)About();return;}
            if(id==23){if(!preview)ResetPreferences();return;}
            if(id==21){
                if(!preview){
                    if(downloading){if(downloadStop!=null)downloadStop.Cancel();}
                    else if(release!=null&&latest>Updates.Current)ReleaseInfo();
                    else CheckUpdates(false);
                }
                return;
            }
            string key=id==18?"English":id==19?"Diagnostics":"Updates";
            bool value=!(id==18?english:id==19?diagnostics:autoUpdate);
            try{
                if(!preview)Preferences.Save(key,value);
                if(id==18){english=value;SetLabels();}
                if(id==19){
                    diagnostics=value;
                    UpdateCadence();
                    if(!value){
                        if(session!=null && session.Services!=null)session.Services.Log.Enabled=false;
                        if(services!=null)services.Log.Enabled=false;
                    }
                }
                if(id==20){autoUpdate=value;if(!value)StopAutoUpdates();}
                if(keyboard)Announce();
                preferenceError="";
            }catch{preferenceError=Both("Ayar kaydedilemedi. Windows izinlerini kontrol et.","Could not save settings. Check Windows permissions.");}
            Animate();
        }
        CancellationTokenSource automaticLookup;
        void StopAutoUpdates(){
            CancelStartupUpdate();
            if(automaticLookup!=null)automaticLookup.Cancel();
        }
        async void CheckUpdates(bool automatic){
            CancelStartupUpdate();
            if(preview || exiting || updating || downloading || !Updates.Configured)return;
            updating=true;updateError=false;release=null;latest=null;preferenceError="";Invalidate();
            var request=automatic?CancellationTokenSource.CreateLinkedTokenSource(lookupStop.Token):null;
            automaticLookup=request;
            try{
                var candidate=await Updates.Latest(automatic?request.Token:lookupStop.Token);
                if(exiting||(automatic&&(!autoUpdate||request.IsCancellationRequested)))return;
                var version=Updates.VersionOf(candidate);
                release=candidate;
                FinishUpdate(version);
                if(automatic && autoUpdate && latest>Updates.Current && tray!=null)
                    Notify(UpdateText());
            }catch{updateError=!exiting&&(!automatic||!request.IsCancellationRequested);}
            finally{
                automaticLookup=null;
                if(request!=null)request.Dispose();
                updating=false;if(!exiting)Invalidate();
            }
        }
        void FinishUpdate(Version version){
            latest=version;updating=false;updateError=false;
        }
        string UpdateText(){
            if(!Updates.Configured)return Both("Yayın adresi ayarlanmadı.","Release source is not configured.");
            if(applying)return Both("Kurulum başlatılıyor. Windows onayı gerekebilir.","Starting setup. Windows may ask for permission.");
            if(downloading)return Both("Paket indiriliyor ve SHA-256 kontrol ediliyor…","Downloading and checking SHA-256…");
            if(updating)return Both("GitHub kontrol ediliyor…","Checking GitHub…");
            if(updateError)return Both("Sürüm alınamadı. İnterneti ve GitHub yayınlarını kontrol et.","Check your connection and the GitHub releases page.");
            if(latest==null)return "github.com/"+Updates.Repository+"/releases";
            return latest>Updates.Current?Both("Yeni sürüm ","New release ")+CompareRelease(Updates.Current,latest):
                Both("Güncel sürümü kullanıyorsun.","You have the latest version.");
        }
        void Options(Graphics g){
            TextLine(g,"Tercihler",43,88,500,58,29,246,false,true);
            TextLine(g,"vibeport "+DisplayVersion(Updates.Current),714,98,154,36,15,172,true);
            Art.Box(g,39,157,822,193,20,22,43);
            Art.Box(g,39,357,822,193,20,22,43);
            for(int i=0;i<4;i++){
                int id=18+i,y=158+(i/2)*200+(i%2)*95;
                if(i%2!=0)Art.Line(g,44,63,y,837,y);
                float h=Hover(id);
                if(h>0)Art.Box(g,46,y+5,808,88,15,22+(int)(11*h));
                string title=i==0?"Dil":i==1?"Yerel tanı kaydı":i==2?"Açılışta kontrol et":"Güncellemeleri denetle";
                string desc=i==0?Both("Arayüz dilini değiştir.","Change the display language."):
                    i==1?Both("Masaüstüne ve kayıt defterine yazılır. Otomatik paylaşılmaz.","Saved to Desktop and the registry. Never uploaded automatically."):
                    i==2?Both("GitHub’a yalnızca sürüm sorgusu gönderilir. Kurulum onayını bekler.","Check GitHub for releases. Installation stays manual."):UpdateText();
                TextLine(g,title,68,y+15,528,33,17,235,false,true);
                TextLine(g,desc,68,y+48,548,30,14,178);
                string caption=i==0?Both("Türkçe  /  EN","English  /  TR"):i==3?applying?Both("Kuruluyor…","Installing…"):downloading?Both("İptal et","Cancel"):updating?"…":release!=null&&latest>Updates.Current?Both("Yenilikler","What’s new"):"Şimdi kontrol et":(i==1?diagnostics:autoUpdate)?"Açık":"Kapalı";
                bool bright=i==1?diagnostics:i==2?autoUpdate:false;
                Art.Box(g,644,y+27,187,44,22,bright?231:39+(int)(24*h),bright?238:65);
                TextLine(g,caption,644,y+27,187,44,15,bright?15:244,true,true);
                if(page==1)Hit(id,48,y+4,804,90);
            }
            for(int i=0;i<2;i++){
                int id=22+i,x=i==0?40:465;
                Art.Box(g,x,561,395,42,16,30+(int)(22*Hover(id)),55);
                TextLine(g,i==0?Both("Hakkında ve lisanslar","About & licenses"):Both("Varsayılana döndür","Restore defaults"),x,561,395,42,15,227,true,true);
                if(page==1)Hit(id,x,561,395,42);
            }
            TextLine(g,"Geri",40,601,123,50,16,(int)(183+72*Hover(9)),true,true);
            TextLine(g,preferenceError==""?Both("Değişiklikler otomatik kaydedilir.","Changes are saved automatically."):preferenceError,191,600,660,54,14,172);
            if(page==1)Hit(9,40,601,123,50);
        }
    }
}
