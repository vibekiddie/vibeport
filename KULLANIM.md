# vibeport 2.9.20 kullanım kılavuzu

Bu kılavuzda **açık** ve **kapalı** ifadeleri ilk kullanımdaki değerleri belirtir. Daha önce aynı Windows hesabında vibeport kullandıysan kaydedilmiş tercihlerin yüklenir.

[Kurulum](#kurulum) · [Bağlantı](#bağlantı) · [Ağ](#ağ) · [Uygulama](#uygulama) · [Dil ve gizlilik](#dil-ve-gizlilik) · [Bakım](#bakım) · [Tanı kaydı](#tanı-kaydı) · [Sorun giderme](#sorun-giderme) · [Kaldırma](#kaldırma)

## İlk açılış ve Mini

İlk normal açılışta **Başla** veya **Esc** ile rehberi kapat. Bu adım bağlantı başlatmaz. Rehberin gösterildiği bilgisi Windows hesabında saklanır. Windows ile başlatma ve güvenli başlangıç rehberi atlar.

Tepsi simgesine sol tıklayarak Mini’yi aç. Mini’de durum ve süreyi görebilir, ana pencereye veya ayarlara geçebilirsin. Bildirimdeki × yalnızca bildirimi kapatır. Bildirim gövdesine tıklarsan ana pencere açılır.

Test tamamlandıktan sonra yeniden sınamak için ana ekrandaki **TLS bağlantısı** kartını kullan. Güncelleme varsa **Yenilikler** ekranında okun solu kurulu sürümü, sağı yeni sürümü gösterir.

## Kurulum

Kurulum ve kaldırma penceresinin üst bölümündeki **EN** veya **TR** düğmesi dili değiştirir. Uygulamanın kendi dil ayarı korunur.

Kurulu sürümde **Güncelle** ile güncelleme yapılırken dosyalar ve kaldırma kaydı kontrol edilir. Kurulum veya doğrulama başarısız olursa Windows Installer geri alma işlemini başlatır. Geri alma kapalıysa güncelleme başlatılmaz. Geri alma onaylanamazsa önceki Setup dosyasını sakla ve Onar seçeneğini kullan. Tamamlanmış güncellemeyi sonradan geri alma ve taşınabilir ZIP değişimi bu işlemin kapsamı dışındadır.

Bu paketin dosya sürümü **2.9.20**. İlk kurulumda **Kur**, aynı sürümde **Onar** görünür. Kurulu sürüm daha yeniyse bu paket üzerine yazmaz. Daha eski bir sürüm kuruluysa **yeni** Setup dosyasındaki **Güncelle** seçeneğini kullan. Taşınabilir kopyayı yenilerken ZIP’i yeni bir klasöre çıkar.

Windows 10/11 x64, .NET Framework 4.8 veya üzeri, Windows curl.exe ve yönetici izni gerekir. WinDivert 2.2 DLL ve sürücü dosyaları her iki pakete dahildir. Sürücü bağlantı başlatıldığında kullanılır.

Kurulum EXE’si, uygulama ve DLL imzasızdır. İndirdiğin dosyanın SHA-256 değerini güvenilir bir kaynaktan aldığın SHA256SUMS.txt ile karşılaştır. Örneğin Komut İstemi’nde `certutil -hashfile vibeport-2.9.20-Setup.exe SHA256` kullanabilirsin. Değerler uyuşmuyorsa çalıştırma. Windows korumalarını kapatma.

### Kurulum sihirbazı

1. Önceki kurulum varsa **Güncelle** veya **Onar** açık uygulamayı kendisi kapatır. Yalnızca taşınabilir bir başlangıç kopyası varsa önce **Windows ile başlat** seçeneğini kapat, uygulamadan çık ve Program Files altındaki eski vibeport klasörünü yedekleyip taşı.
2. **vibeport-2.9.20-Setup.exe** dosyasını aç. Masaüstü kısayolunu istersen işaretle ve **Kur** düğmesine bas. Setup açılırken Windows yönetici onayı ister. Standart kullanıcı hesabında yönetici bilgileri gerekebilir. Onay vermeden kurulum başlamaz.
3. .NET eksikse izin verdiğinde Microsoft web yükleyicisi indirilir ve yayıncı imzası doğrulanır. İnternet gerekir. Lisans koşullarını incele. **Kabul et ve kur** ile onay verirsen bileşen arka planda kurulur. Yeniden başlatma istenirse bilgisayarı yeniden başlatıp Setup’ı tekrar aç. İndirme başarısız olursa [Microsoft .NET 4.8](https://dotnet.microsoft.com/en-us/download/dotnet-framework/thank-you/net48-web-installer) üzerinden kurulumu tamamla. Windows curl.exe eksikse Windows Update ile sistemi güncelle.
4. Kurulum ve onarım başarıyla tamamlandığında uygulama otomatik açılır. Yeniden başlatma gerekiyorsa Windows yeniden açıldığında Başlat menüsünü kullan. Bağlanmak için **Bağlan** düğmesine bas.
5. Kurulum adımlarını doğrudan vibeport penceresinde takip edebilirsin. Dosyalar eksilirse uygulamayı kapatıp aynı Setup dosyasını tekrar aç ve **Onar**’ı seç. Onarım kurulu dosyaları yeniden yazar. **Kaldır** seçeneği Windows Installer ile uygulamayı kaldırır. İşlem başarısız olursa gösterilen hata kodunu ve varsa kayıt yolunu not et. Bu işlemler için kurulum dosyasını sakla.

### Taşınabilir kullanım

**vibeport-2.9.20-Portable.zip** içeriğini ayrı bir klasöre çıkar. DLL ve SYS dosyalarını EXE ile birlikte tut. .NET 4.8 hazırsa **vibeport.exe** dosyasını doğrudan aç. Bu sürüm de yönetici izni ister. Tercihler Windows hesabına kaydedilir. **Windows ile başlat** seçeneği ek bir kopya oluşturabilir.

## Bağlantı

![Bağlantı ekranı](docs/home.png)

**Bağlan** düğmesi bağlantı motorunu açar ve sınamayı başlatır. Tekrar tekrar basma. Motor çalışmaya başladığında aynı düğme **Bağlantıyı kes** olur ve devam eden testi de durdurabilir.

| Durum | Ne yapmalısın? |
| --- | --- |
| Bağlantı kapalı | Başlamak için Bağlan’a bas. |
| Bağlanıyor | DNS ve güvenli bağlantı kontrollerinin bitmesini bekle. |
| Ağ yenileniyor | Windows ağ değişikliği veya uykudan dönüş bildirdi. Uygulama kısa bir beklemeden sonra bağlantıyı yeniden sınar. |
| Bağlantı etkin | Seçili testler geçti. Kullanmak istediğin uygulamayı açarak gerçek oturumu dene. |
| Tekrar sınanacak | Geçici bir hizmet hatası var. Ekrandaki geri sayım bitince yeni kontrol başlar. |
| Test başarısız | Hata satırına bak. Motor açık kalabilir. Yeniden denemek için uygun olduğunda TLS alanına tıkla. |
| Yeniden deneniyor | Bağlantı motoru başlatılamadı veya durdu. Otomatik yeniden başlatma bekleniyor. |

**DNS** alanında bağlantı kapalıyken tercih, denetimden sonra genel testin çözümleme bilgisi gösterilir. **Windows** sistem çözümleyicisini, **Sistem yedeği** şifreli denemede beklenen yanıtın alınamadığını belirtir. Sağlayıcı adı her uygulamanın tüm sorgularını doğrulamaz.

**TLS bağlantısı** altındaki milisaniye değeri genel test adresiyle TCP bağlantısı ve güvenli oturum kurma süresidir. Oyun gecikmesini veya indirme hızını ölçmez. Birden çok uygun adres varsa başarılı olan ilk bağlantı ölçülür. **—** geçerli ölçüm bulunmadığını gösterir. Motor açıkken ve test tamamlanınca bu alana tıklamak yeni bir kontrol planlar.

**Çalışma süresi** motorun son başlangıcından itibaren geçen süreyi gösterir. Ayar değişikliği motoru yeniden başlatırsa sayaç da başa döner.

### Sekiz bölüm neyi gösteriyor?

Genel testin varsayılan hedefi `www.microsoft.com` adresidir. **Yeniden bağlan** açık ve test adresi varsayılan olduğunda sekiz ek kontrol çalışır. Her başarılı kontrol, üstten başlayarak saat yönünde bir bölümü aydınlatır.

| No | Ad | Hizmet | Geçme koşulu |
| --- | --- | --- | --- |
| 1 | Sürüm | clientsettingscdn.roblox.com | Boş olmayan istemci sürümü döner. |
| 2 | Medya | thumbnails.roblox.com | Beklenen kayda ait HTTPS görsel adresi döner. Görsel dosyası indirilmez. |
| 3 | API | apis.roblox.com | Geçerli, pozitif bir evren kimliği döner. |
| 4 | Katalog | games.roblox.com | İstenen oyun kaydı döner. |
| 5 | Başlangıç | www.roblox.com | Windows güvenli bağlantıyı doğrular. |
| 6 | Ağ geçidi | discord.com | Beklenen güvenli WebSocket adresi döner. |
| 7 | Güncelleme | updates.discord.com | Güncelleme sunucusuyla TLS bağlantısı doğrulanır. Bu kontrol vibeport sürüm sorgusundan ayrıdır. |
| 8 | WebSocket | gateway.discord.gg | Güvenli bağlantı kurulur ve ilk geçerli karşılama iletisi alınır. |

**7/8** durumunda başlığın altındaki hizmet adı ve hata türüne bak. **8/8** sekiz hizmetin o kontrolde geçtiğini gösterir. Genel DNS veya TLS testi ayrıca başarısız olabilir. Özel bir hedef seçtiğinde veya Yeniden bağlan’ı kapattığında yalnızca genel kontrol yapılır. Bu durumda halka boş kalabilir.

Testler hesaba giriş yapmaz. Sesli görüşme, oturum açma, uygulama güncellemesi, dosya aktarımı veya oyun içi UDP trafiği için başarı garantisi vermez. Bir servisin yanıt biçimini değiştirmesi de başarısız test sonucuna yol açabilir.

### Bekleme süreleri

- Normal sınama süresi en fazla 30 saniyedir. Genel kontrol geçip son hizmetin yanıtı bekleniyorsa en fazla 6 saniye ek süre verilebilir.
- Uygun geçici hatalarda uyumluluk denetimi aynı sınama içinde kısa tekrarlar yapabilir. Bunlar sırasında önceki başarı, eksik kontrolün yerine geçmez.
- Yeniden bağlan açıksa geçici hizmet hatalarında sonraki tam denemeler 3, 8 ve 18 saniye sonra yapılır. Sorun sürerse aralık 45 saniyedir. Diğer başarısız denetimlerde de 45 saniyelik bekleme görülebilir.
- Motorun başlatılması başarısız olursa otomatik başlatma en fazla beş kez, sırasıyla yaklaşık 3, 6, 12, 24 ve 48 saniye sonra denenir. Çakışan filtre uyarısında önce diğer uygulamayı kapatman gerekir.

## Ağ

![Ana ayarlar](docs/settings.png)

Ayarlar anında uygulanır. Bir sorunu araştırırken tek seferde bir ayar değiştir. Her değişiklikten sonra kontrolün tamamlanmasını bekle.

### Şifreli DNS · Açık

DNS, bir alan adının IP adresini bulur. Bu ayar desteklenen genel UDP 53 sorgularını HTTPS üzerinden Cloudflare veya Google’a iletir. İlk sağlayıcı gecikirse diğeri de denenebilir. İkisi de kullanılabilir yanıt vermezse Windows’un normal DNS yolu devreye girebilir. Bu yol şifresiz olabilir.

Tek parçalı adlar ve `.local`, `.lan`, `.internal` gibi tanınan yerel son ekler bu işlemden ayrı tutulur. Her şirketin özel alan adı otomatik tanınamaz. Kurum içi adları dış sağlayıcılara göndermemen gerekiyorsa bu ayarı kapat ve kurumunun DNS kurallarını kullan. Uygulamaların kendi DNS sistemleri farklı davranabilir.

Açık bağlantıda bu ayarı değiştirmek motoru yeniden başlatır. Bazı geçişlerde Windows DNS önbelleği yenilenir. Ağ bağdaştırıcısının kalıcı DNS adresi değiştirilmez.

### Ek bölme · Açık

Desteklenen HTTP ve TLS bağlantılarının ilk iletilerinde daha küçük TCP parçaları kullanılmasına izin verir. Uygulamanın gönderdiği verinin anlamı değişmez. Her bağlantıda aynı yöntem uygulanmaz. Ayarı değiştirmek önceki profil seçimlerini temizler ve yeni bir test başlatır.

### Uyumluluk modu · Açık

Bağlantı denetiminde bir yöntem başarısız olduğunda uygun alternatifleri ve ek denemeleri değerlendirmeye izin verir. Bazı bağlantıların ilk paketlerini işleme biçimini de etkiler. Ek denemeler kontrol süresini uzatabilir. Kapatmak tüm ağ işlemlerini durdurmaz. Tamamen durdurmak için **Bağlantıyı kes** kullan.

### TCP tercihi · Kapalı

Açıldığında UDP 443 üzerindeki tanınan QUIC v1 başlangıçlarını engeller. TCP destekleyen uygulamalar bağlantıyı TCP üzerinden yeniden deneyebilir. Tüm UDP trafiğini dönüştürmez. Bu tercihi açtıktan sonra bir uygulama çalışmazsa önceki konuma dön. Değişiklik motoru yeniden başlatır.

### Alan adı testi

1. **Ayarlar → Alan adı testi** düğmesine tıkla.
2. Yalnızca alan adını yaz. Örneğin `example.com` geçerlidir. `https://example.com`, `example.com:443`, yol, sorgu ve IP adresi kabul edilmez.
3. Bağlantı kapalıysa **Kaydet** ile bu oturumun hedefini seç. Bağlantı açıksa **Şimdi sına** ile kontrolü yenile. **Vazgeç** hedefi değiştirmez.
4. Sekiz hizmet kontrolüne dönmek için alanı boş bırakıp kaydet ve **Yeniden bağlan** seçeneğinin açık olduğunu doğrula.

Özel adres yalnızca genel DNS ve TLS testini değiştirir. Ağ işlemlerini bu adresle sınırlamaz. Uygulamadan tamamen çıkınca varsayılan adres geri gelir.

## Uygulama

Kurulu ve taşınabilir sürüm aynı anda ikinci bir pencere açmaz. Aynı oturumda yeniden çalıştırırsan açık pencere öne gelir. Otomatik başlangıç açık pencereyi rahatsız etmez.

Ana pencere, kurulum ve kaldırma ekranları her açılışta ana monitörde görev çubuğunun dışında kalan alana ortalanır. Pencereyi sürükleyebilirsin. Konum kaydedilmez.

### Windows ile başlat · Kapalı

Kurulu sürümde Ek seçenekler → Erken başlat varsayılan olarak açıktır. Windows ile başlat ayrı bir seçimdir ve ilk kurulumda kapalı kalır. Açtığında seçili başlangıç yöntemi kullanılır. Mevcut normal başlangıç kaydını değiştirmek için Erken başlat düğmesini aç. Düğme geçerli durumu gösterir. Bu seçenek yalnızca kurulu sürümde bulunur. Geçiş, mevcut kaydı kaldırmadan önce Görev Zamanlayıcı kaydını doğrular. Görev yalnızca kendi oturumunda, standart kullanıcı yetkisi ve 4 önceliğiyle çalışır. Görev için ek bekleme ayarlanmaz. Windows genelinde bir değişiklik yapılmaz. Erken başlat seçeneğini kapatırsan normal Run kaydı kullanılır. Windows ile başlat seçeneğini kapatmak otomatik başlangıcı durdurur.

Bir sonraki oturum açılışında F1 → Genel bölümündeki Oturum → işlem süresini önceki ölçümle karşılaştır. Görev önceliği işlemci zamanlamasını etkiler. 15 saniye içinde çalıştırma garantisi yoktur. Bu ayarı kapatmak yalnızca otomatik açılışı kaldırır. Windows hizmeti Bağlan ile başlar. Tepside bağlantı korunur. Bağlantıyı kesince veya Çıkış ile kapatınca hizmet kısa bir beklemenin ardından durur. Oturum açılışını etkinleştirirsen uygulama bağlanmayı dener. Arka planda çalış seçeneği de açıksa pencere gizlenir.

Taşınabilir sürümde başlangıç seçeneği uygulamanın bir kopyasını Program Files altında tutar ve Görev Zamanlayıcı kullanır. Taşınabilir kullanımda yönetici izni gerekir.
### Arka planda çalış · Açık

Açıkken **×** ve küçültme düğmesi pencereyi sistem tepsisine gönderir. Bağlantı açık kalır ve görünmeyen pencerenin animasyonları durur. Kapalıyken küçültme görev çubuğunu kullanır ve **×** uygulamayı kapatır. Bu ayar, bilgisayar yeniden açıldığında uygulamayı başlatmaz.

### Hareket efektleri · Açık

Sekme geçişlerini, düğme tepkilerini, anahtar hareketlerini ve bağlantı halkasını canlandırır. Hareketsiz görünüm için kapat. Windows animasyonları uygulama açılırken kapalıysa bu tercih açık olsa bile hareketler devre dışı kalır. Ekran sabitlendiğinde animasyon zamanlayıcısı durur. Durum ve çalışma süresi güncellenmeye devam eder.

### Yeniden bağlan · Açık

Motor beklenmedik şekilde durduğunda yeniden başlatmayı, başarısız kontrolden sonra otomatik sınamayı ve varsayılan hedefte sekiz hizmet kontrolünü yönetir. Kapalıyken genel DNS ve TLS kontrolü çalışır. Windows ağ değişikliği veya uykudan dönüş bildirdiğinde açık bağlantı yeniden değerlendirilebilir. Elle bağlantıyı kesersen kendiliğinden tekrar açılmaz.

### Ayarlar → Ek seçenekler

- **Sessiz mod** uygulamanın bildirim kartlarını gizler. Oyun öncesinde açabilirsin. Hata ve durum bilgileri ana ekranda görünür kalır.
- **Windows ile başlangıçta 30 saniye bekle** seçeneği yalnızca Windows ile başlat açıksa uygulanır. Bu sırada elle açarsan bekleme biter ve normal pencere açılır.
- **Hafif görünüm** arka plandaki dalgaları, hareket efektlerini ve ek görsel önbelleğini kapatır. Önceki hareket tercihin korunur. Ana pencere gizlendiğinde büyük görsel önbellekler her iki modda da bırakılır.
- **Ayarları dışa aktar** için yeni bir .vbp adı veya geçerli bir önceki yedek seç. Farklı içerikli bir dosyanın üzerine yazılmaz. Bu işlem 14 açma ve kapatma tercihini .vbp dosyasına kaydeder. Dosyaya tanı kayıtları, özel test adresi, günlükler veya pencere konumu yazılmaz.
- **Ayarları içe aktar** dosyayı denetler ve onay ister. Windows ile başlat, tanı ve açılışta güncelleme tercihlerini onaylamadan önce kontrol et. Ağ seçenekleri değişirse etkin bağlantı yeniden başlatılabilir.

### İsteğe bağlı güvenli başlangıç

Normal başlangıçta önceki oturumla ilgili soru gösterilmez. Uygulama tamamen kapalıyken `vibeport.exe --safe` komutuyla güvenli başlangıcı elle seçebilirsin. Yalnızca o oturum için otomatik bağlantı, hareketler ve otomatik sürüm sorgusu kapanır.

**Başlangıç süreleri.** F1 → Genel ekranında 10 saniyeden kısa süreler milisaniye, diğerleri saniye olarak görünür. Oturum → işlem, Windows oturum açılışı ile Vibeport işleminin başlaması arasındaki süredir. İşlem → istemci, varsa seçilen 30 saniyelik beklemeyi de içerir. İstemci → bağlı, otomatik bağlantı isteğinden ilk tam doğrulamaya kadar geçen süredir. Oturum bilgisi alınamıyorsa, elle açılışta veya ölçüm henüz bitmediyse ilgili satırda — görünür. İlk doğrulama tamamlandığında açık F1 ekranındaki bağlantı süresi kendiliğinden güncellenir. Bu süreler dosyaya yazılmaz ve gönderilmez.

En hızlı otomatik bağlantı için Windows ile başlat açık ve Ek seçenekler → Gecikmeli başlangıç kapalı olmalıdır. Windows’un oturum açma sırası ve ağın hazır olması toplam süreyi etkiler.

### Sistem tepsisi ve klavye

Bildirim alanındaki simgeye sol tıklayarak Vibeport Mini’yi aç. Panelde durum ve süre görünür. Buradan bağlantıyı yönetebilir, ayarlara veya ana pencereye geçebilirsin. Esc veya panel dışına tıklamak Mini’yi kapatır. Sağ tıklayınca **vibeport’u aç**, **Bağlan / Bağlantıyı kes**, **Bağlantıyı sına**, **Ayarlar**, **Hakkında** ve **Çıkış** seçenekleri görünür. Sınama seçeneği yalnızca motor hazırken kullanılabilir.

| Kısayol veya hareket | Sonuç |
| --- | --- |
| Üstteki boş alanı sürükle | Pencereyi taşır. |
| Ctrl + virgül | Ayarlar ekranını açar. |
| Tab / Shift + Tab | Sonraki veya önceki kontrole gider. |
| Enter / Boşluk | Odaklanılan düğmeyi çalıştırır. Ana ekranda odak yoksa bağlantıyı açar veya keser. |
| Escape | Tercihlerden ayarlara, ayarlardan ana ekrana döner. Ana ekranda kapatma davranışını uygular. |
| Ctrl + Q / Tamamen çık | Uygulamayı ve motoru kapatır. Devam eden bakım işleminin tamamlanmasını bekle. |

## Dil ve gizlilik

![Tercihler ekranı](docs/options.png)

**Ayarlar → Dil ve gizlilik** yolunu aç. Anahtarlar kullanıcı hesabına kaydedilir. **Geri** ayarlara döner.

- **Dil · Otomatik.** Kayıtlı bir tercih yoksa Türkçe Windows’ta Türkçe, diğer dillerde İngilizce açılır. Türkçe / EN düğmesine basarak İngilizceye geç. Geri dönmek için **Settings → Language & privacy → English / TR** yolunu kullan. Windows’un kendi hata mesajları işletim sistemi dilinde kalabilir.
- **Yerel tanı kaydı · Kapalı.** Açtıktan sonra varsayılan hedefle yeni bir tam kontrol yap. Sonuçlar masaüstündeki `vibeport-tani.txt` dosyasına ve kullanıcı kayıt defterine yazılabilir. Kapatmak önceki dosyayı silmez. Dosya gönderilmez. Masaüstü eşitlemesi kullandığında raporu eşitleme hizmetin kopyalayabilir.
- **Açılışta kontrol et · Kapalı.** Açarsan istemci hazır olduktan 60 saniye sonra GitHub’dan en son kararlı sürüm etiketini sorar. Daha yeni bir sürüm bulunduğunda bildirim gösterebilir. GitHub, bağlantı IP adresini ve istemci sürümünü görebilir.
- **Güncellemeleri denetle.** **Şimdi kontrol et** yalnızca bir kez sorgular. Otomatik kontrolü açmaz. Taslak ve ön sürümler dikkate alınmaz. Sonuç uygulamanın kendi sürümü içindir. **Ctrl + U** bu ekranı açar ve denetimi başlatır.
- **Yenilikler** yeni sürümün yayın notlarını gösterir. Not yoksa bunu belirtir.
- **Güncelleştir.** Ctrl+U ile sürümü denetle. Yenilikler ekranında Güncelleştir düğmesi kurucuyu indirir. Dosya boyutu, SHA256SUMS.txt, GitHub SHA-256 özeti ve sürüm eşleşirse kurulum başlar. Bu kontroller yayıncı imzası yerine geçmez. Windows yönetici onayı gerekebilir. Bağlantı kısa süre kesilir. Başarılı kurulumdan sonra uygulama yeniden açılır. Yeniden başlatma gerekirse kurucunun uyarısını izle. Portable sürümde İndir ve doğrula ile ZIP kaydedilir.
- **Hakkında ve lisanslar.** F1 veya Ctrl + I ile sürümü, kısayolları, sürüm geçmişini, lisansları ve gizlilik metnini aç. Tab ve Shift + Tab ile odağı değiştir. Enter veya Boşluk ile seç.
- **Varsayılana döndür.** Onay verirsen dil Windows diline göre seçilir ve ek seçenekler kapanır. Windows ile başlatma, yerel tanı ve otomatik güncelleme denetimi kapanır. Ağ seçenekleri ilk değerlerine döner. Etkin bağlantı yeniden başlatılır. Önceki tanı dosyaları korunur.

Kurulu sürüm tepside kararlı bağlantıda yaklaşık 10 saniyede bir hizmeti yoklar. Mini açıkken ayrı bildirim kartları gösterilmez. Uygulamanın bildirim kartları yaklaşık beş saniye sonra kapanır. Sol tıklama pencereyi açar. Sağ tıklama kartı kapatır. Hizmet kesintisi sürerse Setup üzerinden **Onar** seçeneğini kullan.

Yayın adresi [vibekiddie/vibeport](https://github.com/vibekiddie/vibeport/releases). Henüz kararlı bir yayın bulunmuyorsa, depo özel ise veya GitHub’a erişilemiyorsa sorgu başarısız olabilir. Bu hata bağlantının tümüyle kesildiği anlamına gelmez.

## Bakım

Eski sistem kayıtlarını değiştiren bakım işlemleri yönetici izni gerektirebilir. Bu durumda uygulamadan tamamen çıkıp yönetici olarak aç. Günlük bağlantı işlemleri için buna gerek yoktur.

Eski kurulum kalıntılarını denetler. İlk kurulumda veya her bağlantıda çalıştırman gerekmez. Önce bağlan ve seçili testin başarılı olmasını bekle.

1. Araç Windows hosts dosyasında önceki Astra uygulamasına ait özel işaretli tekil bir sabit adres kaydı arar. Bu kaydın temizlenmesi için Şifreli DNS açık olmalıdır.
2. Onay verirsen işaretli satırı kaldırıp DNS ve güvenli bağlantıyı yeniden sınar. Test başarısızsa eski kaydı geri yüklemeyi dener. Başka bir uygulama aynı anda dosyayı değiştirmişse bu değişikliği ezmez.
3. İşaretli kayıt bulunmazsa eski GoodbyeDPI hizmet kaydını denetler. Yalnızca durdurulmuş, tanınan hizmetin kaydı ayrıca onay verirsen kaldırılır. Bu işlem hizmet dosyalarını veya WinDivert’i silmez. Eski hizmeti yeniden kullanmak için tekrar kurman gerekebilir.

**Kaldırılması gereken eski bir kayıt yok** normal bir sonuçtur. İşlem yapman gerekmez. Bakım sonucu ayarlarda yaklaşık 3,5 saniye görünür. Buradan çıkınca kapanır. Bakım, vibeport’u kaldırmaz.

## Tanı kaydı

Rapor üretmek için **Yerel tanı kaydı** ve **Yeniden bağlan** açık olmalı. Test adresini varsayılana döndür. Bağlan veya TLS alanından yeni bir kontrol başlat. Sonuç çıktıktan sonra dosyanın zamanına bak. Zamanlar UTC olarak yazılır.

| Alan | Nasıl okunur? |
| --- | --- |
| tcpPreference, check | TCP tercihinin durumu ve motor başladıktan sonraki hizmet denetimi sıra numarası. Üçüncü kontrol, üç kez hata alındığı anlamına gelmez. |
| firstAttempt, recorded | İlk isteği başarılı olan hizmet sayısı ve ilk sonucu kaydedilebilen hizmet sayısı. |
| passed | Tüm denemelerden sonra doğrulanan hizmet sayısı. Genel DNS ve TLS sonucu ekran üzerinden ayrıca okunur. |
| test, kind | Yukarıdaki tabloda hizmet numarası ve test türü. Json içerik, DesktopTls güvenli oturum, Socket ilk WebSocket iletisi anlamına gelir. |
| mode, phase | Bağlantı profilinin adı ve deneme aşaması. Standard ilk tur, Alternate alternatif çözümleyici, Fallback yedek profil, Recheck eksik kontrolün tekrarıdır. |
| curl, result | İstemci çıkış kodu ve kontrol sonucu. Tire işareti o ölçümde curl kullanılmadığını gösterebilir. Kod 0 olsa bile geçersiz içerik reddedilebilir. |
| sendFailures, dnsFallback, errors | Gönderim hataları, olağan DNS yoluna geri dönüşler ve motorun kaydettiği işlem hataları. Bunların sıfır olması her TLS denemesinin geçtiğini göstermez. |
| joined | Birleştirilen çok parçalı TLS başlangıçlarının sayısı. |
| captured, decoy | Her profilde işlenen paket ve üretilen ek paket sayıları. Bunlar kullanıcı veya site sayıları değildir. |
| noSample, capacityLimit, idleReleased | Ölçüm bulunmayan durumlar, hedef izleme sınırına ulaşılması ve boş izleme grubunun bırakılması. Tek başlarına bağlantı hatası sayılmazlar. |

**At check completion** denetimin bittiği anı, **Session totals** sonraki oturum toplamlarını gösterir. Sayaçlar değişmişse yaklaşık 15 ve 60 saniye sonra rapor yenilenebilir. Aynı adlı farklı bir dosya varsa rapor yazılmayabilir. Ayarlar ve isteğe bağlı **LastCheck** özeti `HKEY_CURRENT_USER\Software\vibeport` altında tutulur. [Gizlilik açıklamasını oku](PRIVACY.md).

## Sorun giderme

| Gördüğün durum | İlk kontrol |
| --- | --- |
| Windows uyarısı veya bütünlük hatası | Paketin kaynağını ve ZIP özetini doğrula. Ayrı sitelerden DLL veya sürücü toplama. Güvenlik uyarısını atlamak yerine doğrulanmış paketi edin. |
| Başka bir ağ filtresi açık | Diğer aracın sistem tepsisi ve başlangıç ayarlarını kontrol et. Aynı anda yalnızca birini çalıştır. |
| 7/8 veya başka bir eksik sonuç | Başlık altındaki hizmet ve hata koduna bak. Geri sayım varsa tamamlanmasını bekle. Test bittiğinde TLS alanından tekrar sınayabilirsin. |
| DNS / curl 6 | Ad çözülemedi. Test adının yazımını ve ağdaki DNS koşullarını kontrol et. |
| TCP / curl 7 | Sunucuya bağlantı kurulamadı. Ağın ve hedef hizmetin kullanılabilirliğini kontrol et. |
| süre / curl 28 | İstek zaman aşımına uğradı. Tekrar deneme sonucuna bak. |
| TLS-35 | Güvenli oturum kurulamadı. Tek bir kod nedeni kesin olarak belirlemez. Hangi hizmette ve hangi ağda tekrarlandığını not et. |
| sertifika / curl 60 veya 77 | Doğrulama veya sertifika dosyası sorunu. Windows saatini ve güven ayarlarını kontrol et. Sertifika kontrolünü kapatma. |
| alım-56 / veri-56 | Veri alınırken aktarım kesildi. Denetimin son sonucunu kontrol et. |
| HTTP-403 / HTTP-429 | Sunucu isteği reddetti veya istek sıklığını sınırladı. Art arda deneme yapma. |
| içerik / yanıt / WS-yanıt | Beklenen kayıt veya ileti gelmedi. Medya hizmeti boş bir liste döndürdüğünde de bu durum oluşabilir. |
| istemci | Sistem curl aracının bulunduğunu ve Windows bileşenlerinin çalıştığını kontrol et. |
| 8/8 fakat uygulama açılmıyor | Uygulamayı tamamen kapatıp yeniden başlat. Hesap, güncelleyici ve uygulama hizmet durumunu ayrıca kontrol et. |
| Başlangıç ayarı kaydedilemiyor | Başka sürüm, aynı adlı görev veya yetki sorunu olabilir. Tanımadığın görevleri silme. Önce eski kurulumu kontrol et. |
| Güncelleme bulunamadı | GitHub sürümlerini ve internet bağlantısını kontrol et. Bu sorgu sekiz hizmet kontrolünden bağımsızdır. |

Destek isterken sürüm, Windows sürümü, hata kodu, hizmet numarası ve sorunu tekrar oluşturan adımlar yeterlidir. Herkese açık bir bildirime hesap bilgisi, IP adresi, çerez, özel alan adı, tam günlük veya paket kaydı ekleme.

## Kaldırma

Windows Ayarları → Uygulamalar → vibeport → Kaldır yolunu veya Setup içindeki **Kaldır** düğmesini kullan. Uygulama, hizmet, başlangıç kaydı ve kısayollar kaldırılır. **Kullanıcı tercihlerimi de sil** varsayılan olarak kapalıdır. Açarsan başarılı kaldırma sonrasında sihirbaz kapanırken işlemi başlatan hesabın bilinen vibeport ayarları ve LastCheck silinir. Diğer hesaplar, masaüstündeki tanı dosyası ve indirdiğin arşivler korunur. Vazgeçersen ayarlar silinmez.

Taşınabilir sürümde Windows ile başlat seçeneğini kapat, uygulamadan çık ve açtığın klasörü kaldır. Başlangıç için oluşturulan ek kopyanın yalnızca bu uygulamaya ait olduğundan emin ol.
## Kapsam

vibeport belirli HTTP ve TLS başlangıçlarını, desteklenen DNS isteklerini ve isteğe bağlı QUIC v1 başlangıçlarını işler. Tüm trafiği başka bir sunucuya taşımaz, genel IP’ni değiştirmez ve anonimlik sağlamaz. Tüm siteler, protokoller, ağlar veya hesap kısıtlamaları için kesintisiz erişim vaat etmez.
