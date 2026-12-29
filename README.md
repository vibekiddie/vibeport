<p align="center"><img src="docs/cover.png" width="100%" alt="vibeport · Windows x64 · Türkçe ve İngilizce"></p>

<p align="center"><strong>Windows için bağlantı yöneticisi</strong><br>
DNS, TLS ve hizmet yanıtlarını tek ekranda kontrol et.</p>

<p align="center">
<a href="KULLANIM.md">Kullanım kılavuzu</a>　·　
<a href="#ekranlar">Ekranlar</a>　·　
<a href="CHANGELOG.md">Sürüm geçmişi</a>　·　
<a href="PRIVACY.md">Gizlilik</a>　·　
<a href="#english">English</a>
</p>

## vibeport 2.9.20

**Erken başlatma** kurulu sürümde Windows ile başlat ilk kez açıldığında varsayılan yöntemdir. Mevcut tercihler korunur. **Ek seçenekler** bölümünden yöntemi değiştirebilir, ilk bağlantı sürelerini **F1 → Genel** altında görebilirsin.

> Bu depo yalnızca kaynak kodunu içerir. WinDivert.dll ve WinDivert64.sys depoya dahil edilmedi. Windows iş akışı istemciyi derler. Sürücüye bağlı testler ve kurulum paketlemesi için doğrulanmış bileşenler gerekir.

> **Dağıtım beklemede.** Önceki kurucudaki antivirüs bulguları ve sürücünün derleme kaynağı henüz açıklığa kavuşmadı. Bu çalışma kopyası genel dağıtım için onaylanmadı.

**Windows 10 ve 11 x64**　 /　 **.NET Framework 4.8**　 /　 **Türkçe ve İngilizce**

vibeport, desteklenen uygulamaların ağ trafiğini Windows üzerinde yerel olarak işler. Bir bağlantı tamamlanmadığında alan adının çözümlenip çözümlenmediğini, güvenli bağlantının kurulup kurulmadığını ve seçili hizmetlerin yanıtlarını ayrı ayrı gösterir. VPN işlevi sunmaz ve IP adresini gizlemez.

<p align="center"><img src="docs/active.png" width="820" alt="Bağlantı etkin ekranında sekiz hizmetin sonucu, DNS sağlayıcısı, TLS süresi ve oturum sayacı"></p>

> Görseller, uygulamanın önizleme modundan alınmıştır. **8/8** yalnızca sekiz denetimin geçtiğini gösterir. Görseldeki süreler ve bağlantı sonuçları örnektir.

## Hangi paketi seçmeliyim?

| | Kurulumlu | Taşınabilir |
|---|---|---|
| Paket | `Setup.exe` | `Portable.zip` |
| Windows hizmeti | Kurulur | Kurulmaz |
| Yönetici onayı | Kurulum ve güncellemede | Uygulama başlatılırken |
| Güncelleme | Uygulama içinden doğrulanmış kurulum | Doğrulanmış ZIP’i yeni klasöre çıkarma |

**Paket güvenliği** · Kurucu ve uygulama imzasızdır. SHA-256 karşılaştırması dosya bütünlüğünü denetler, yayıncının kimliğini kanıtlamaz. Paketteki sürücünün kaynak sürümü henüz kesinleştirilmedi. [Sürücü kaynağı ve lisanslar](THIRD-PARTY.md) · [Güvenlik politikası](SECURITY.md)

## Ekranlar

| İlk açılış | Mini |
|:---:|:---:|
| <img src="docs/welcome.png" width="440" alt="İlk kullanım rehberi"> | <img src="docs/mini-active.png" width="340" alt="Tepsiden açılan Mini ve bağlantı sayacı"> |
| **Başla** ile kısa rehberi kapat. | Tepsi simgesine sol tıklayarak aç. |

<details>
<summary><strong>Kurulum, ana ekran ve klavye kısayollarını göster</strong></summary>

![Bağlantı bildirimi](docs/notice1.png)
![Uyarı örneği](docs/notice2.png)

![Ek seçenekler ve ayar yedeği](docs/extras.png)
![Kurulum seçenekleri](docs/setup.png)
![Bağlan düğmesi ve durum kartları](docs/home.png)
![F1 ile açılan Hakkında ve lisanslar](docs/about0.png)

</details>

## Güncelleme

**Ctrl + U** ile son kararlı sürümü sorgula. Kurulu sürümde yeni yayın bulunduğunda **Yenilikler → Güncelleştir** seçeneği indirmeyi başlatır. Kurucu çalışmadan önce dosya boyutu, SHA-256 listesi, GitHub özeti ve sürüm bilgisi kontrol edilir. Windows yönetici onayı isteyebilir.

[Güncelleme testi](docs/UPDATE-TEST.md) · [Yayın kontrol listesi](docs/RELEASE.md)

## Hızlı başlangıç

Setup, yönetici onayıyla **vibeport Network** Windows hizmetini kurar. Kurulu arayüzü açmak ve bağlantıyı başlatmak için yeniden yönetici onayı gerekmez. Taşınabilir sürüm hizmet kurmaz ve yönetici izni ister.

Kurulum ve kaldırma ekranlarında **EN / TR** ile dil seçebilirsin. Tepsi menüsünden Ayarlar ve Hakkında ekranlarına ulaşabilirsin. Kurulu sürümü güncellerken doğrulama hatasında Windows Installer geri alma işlemini başlatır.

**Dosya sürümü 2.9.20** · İlk kurulumda **Kur**, aynı sürümde **Onar** görünür. Kurulu sürüm daha yeniyse bu paket üzerine yazmaz. Daha eski bir sürüm kuruluysa bu paketin Setup dosyasında **Güncelle** seçeneğini kullan. Dosya sürümünü Windows’ta Özellikler → Ayrıntılar bölümünden kontrol edebilirsin.

1. [Kurulum kılavuzundan](KULLANIM.md#kurulum) sana uygun paketi seç. İndirilen dosyanın SHA-256 değerini güvenilir yayın kaydıyla karşılaştır.
2. **Kurulum** için `vibeport-2.9.20-Setup.exe` dosyasını aç ve **Kur** düğmesine bas. **Taşınabilir** kullanım için `vibeport-2.9.20-Portable.zip` içeriğini ayrı klasöre çıkar.
3. Diğer ağ filtrelerini kapat. Kurulum bitince uygulama otomatik açılır. Sonraki açılışlarda Başlat menüsünü kullan. Taşınabilir pakette çıkardığın klasörden **vibeport.exe** dosyasını çalıştır. Uygulama ve kurulum dosyası imzasızdır. Yalnızca güvendiğin kaynağa yönetici izni ver.
4. **Bağlan** düğmesine bir kez bas ve sonucu bekle.

## Sonucu nasıl okurum?

| Ekrandaki bilgi | Anlamı |
| --- | --- |
| **Bağlantı etkin** | Seçili denetimler geçti. Yalnızca özel alan adı sınandıysa sonuç o hedef içindir. |
| **7/8** | Sekiz hizmetten biri doğrulanamadı. Başlığın altında hangi kontrolün kaldığını görebilirsin. |
| **8/8** | Sekiz hizmet yanıt verdi. Genel DNS ve TLS sonucu ayrıca değerlendirilir. Oturum açma, sesli görüşme veya gerçek dosya indirme sınanmaz. |
| **DNS** | Genel kontrolün kullandığı çözümleme yolunu gösterir. Her uygulamanın DNS ayarı farklı olabilir. |
| **TLS bağlantısı** | Genel hedefle bağlantı kurmak için ölçülen süre. Test bittikten sonra bu alana tıklayarak yeniden sınayabilirsin. |
| **Çalışma süresi** | Bağlantı motoru son açıldığından beri geçen süre. Motor yeniden başlatılırsa sıfırlanır. |

**Vibeport Mini** için sistem tepsisindeki simgeye sol tıkla. Sağ tık menüyü açar. **Ayarlar → Ek seçenekler** ekranında sessiz modu, gecikmeli başlangıcı ve hafif görünümü yönetebilir, tercihlerini bir .vbp dosyasına yedekleyebilirsin.

**Bağlantıyı kes** ağ işlemini durdurur. Pencerenin **×** düğmesi varsayılan olarak uygulamayı sistem tepsisine gönderir. Tamamen kapatmak için **Ayarlar → Tamamen çık** veya **Ctrl+Q** kullan.

## Ayarlar

![Ağ ve uygulama ayarları ile alan adı testi](docs/settings.png)

| Seçenek | İlk değer | İşlevi |
| --- | --- | --- |
| Şifreli DNS | Açık | Uygun ad sorgularını HTTPS üzerinden Cloudflare veya Google’a iletir. Gerekirse Windows DNS’ine döner. |
| Ek bölme | Açık | Desteklenen bağlantı başlangıçlarını daha küçük TCP parçalarıyla iletir. |
| Uyumluluk modu | Açık | Bağlantı sorunu yaşandığında ek profilleri ve doğrulama turlarını kullanabilir. |
| TCP tercihi | Kapalı | Uyumlu istemcilerin QUIC v1 yerine TCP denemesini sağlar. Bazı uygulamalar TCP’ye geçemeyebilir. |
| Windows ile başlat | Kapalı | Oturum açıldığında bağlanmayı dener. Pencere yalnızca Arka planda çalış açıksa gizlenir. |
| Arka planda çalış | Açık | Kapatınca veya küçültünce uygulamayı sistem tepsisinde tutar. |
| Hareket efektleri | Açık | Düğme, sekme ve bağlantı geçişlerini hareketlendirir. Windows animasyon ayarına uyar. |
| Yeniden bağlan | Açık | Kesintiden sonra yeniden dener. Varsayılan adreste sekiz hizmet kontrolünü de etkinleştirir. |
| Alan adı testi | www.microsoft.com | Bu oturum için farklı bir genel DNS ve TLS hedefi seçer. Kutuyu boş kaydetmek varsayılana döner. |
| Bakım | Elle | Başarılı bir kontrolden sonra eski kurulum kalıntılarını arar. Değişiklik için onay ister. |

### Dil ve gizlilik

![Dil, yerel tanı, açılışta güncelleme kontrolü ve elle sürüm sorgusu](docs/options.png)

| Seçenek | İlk değer | İşlevi |
| --- | --- | --- |
| Sessiz mod | Kapalı | Bilgi ve uyarı kartlarını gizler. |
| Gecikmeli başlangıç | Kapalı | Windows oturumu açıldıktan sonra 30 saniye bekler. |
| Hafif görünüm | Kapalı | Dalgaları ve animasyonları devre dışı bırakır. |
| Dil | Windows dili | Türkçe ile İngilizce arasında anında geçiş yapar. |
| Yerel tanı kaydı | Kapalı | Sonraki hizmet testi sonuçlarını masaüstüne ve kullanıcı kayıt defterine yazar. Raporu otomatik göndermez. |
| Açılışta kontrol et | Kapalı | Uygulama başlarken GitHub’daki son kararlı sürümü sorgular. |
| Güncellemeleri denetle | Elle | Şimdi kontrol et düğmesiyle tek seferlik sürüm sorgusu yapar. Yeni sürüm varsa kurulu sürümde **Yenilikler → Güncelleştir** ile kurulumu başlat. Windows yönetici onayı isteyebilir. |
| Hakkında ve lisanslar | F1 | Sürüm geçmişini, kısayolları, lisansları ve gizlilik metnini açar. |
| Varsayılana döndür | Onay gerekir | Başlangıcı kapatır ve tercihleri sıfırlar. Etkin bağlantı yeniden başlar. |

**Geri** önceki ayar ekranına döner. Anahtarlar kullanıcı hesabında otomatik saklanır. Özel test adresi uygulamadan çıkınca sıfırlanır.

## Kapsam ve destek

vibeport, WinDivert aracılığıyla belirli HTTP, TLS ve DNS trafiğini işler. Genel IP adresini değiştirmez ve anonimlik sağlamaz. Her siteye veya her uygulamaya erişim garanti edilmez. Yalnızca yönetme iznin olan cihazlarda ve ağlarda kullan.

- [Sorun giderme ve hata kodları](KULLANIM.md#sorun-giderme)
- [Tanı kaydını okuma](KULLANIM.md#tanı-kaydı)
- [Gizlilik](PRIVACY.md) · [Üçüncü taraf bileşenleri](THIRD-PARTY.md) · [MIT lisansı](LICENSE)

## English

Run **vibeport-2.9.20-Setup.exe** and choose **Kur** or extract the verified **Portable ZIP** into its own folder. Quit other network filters. Launch **vibeport.exe** only if you trust its origin. The app and DLL are unsigned and the driver requires administrator approval. Choose **Ayarlar → Dil ve gizlilik → Türkçe / EN** to switch to English.

Left-click the tray icon for Mini. Choose Settings → More options for quiet mode, delayed startup, lite mode and preference backups. Launch with `--safe` to skip auto-connect, startup update checks and motion for one session.

Select **Connect** and wait for the result. Click the TLS reading to test again. **8/8** covers eight service checks, not end-to-end application sessions. Closing the window normally keeps the app in the tray. Choose **Settings → Quit** to stop it. Diagnostics and startup update checks are optional and disabled initially. Press F1 for licenses and keyboard shortcuts. Ctrl+U checks releases. Choose Update now to verify and install. Windows may request elevation. Portable packages remain manual. See [Privacy](PRIVACY.md).

## Kaynaktan derleme

Windows x64 üzerinde kaynak klasöründe yalnızca istemciyi derlemek için ilk komutu kullan. Tam test ve paketleme için THIRD-PARTY.md belgesinde belirtilen bağımlılıklar ayrıca gereklidir. GitHub Actions kaynak iş akışı yalnızca ilk komutu çalıştırır.

```bat
build.cmd
build.cmd --test --timing
build.cmd --preview --motion
```

İlk komut EXE’yi oluşturur. İkincisi zamanlayıcı dahil çevrimdışı kontrolleri çalıştırır. Sonuncusu örnek verilerle PNG ekranları ve `tests/preview.gif` oluşturur. Test ekranları canlı hizmet sonucu değildir.

Kaynak paketindeki `build-setup.cmd` dosyası kurulum EXE’sini, arşivleri ve SHA-256 listesini `out` klasörüne yazar. Yayın öncesinde `docs/RELEASE.md` kontrol listesini, `SECURITY.md` güvenlik politikasını ve `CHANGELOG.md` sürüm geçmişini incele.
