# Değişiklikler

## 2.9.20

- Kurulu sürümde Windows ile başlat etkinleştirildiğinde varsayılan yöntem erken başlangıçtır. Mevcut başlangıç kayıtları korunur. Yeni oturum açma görevlerinde işlem önceliği 4 olarak ayarlandı.

- Kurucu, otomatik güncelleme tamamlanmadığında başarı bildirmez. Yeniden başlatma gerektiğinde sonuç kodu korunur.
- Güncelleme denetimi, GitHub özetini hem paket hem de SHA256SUMS.txt için zorunlu tutar. Dosyanın tamamı doğrulanır.
- Otomatik kontrolü kapatmak bekleyen zamanlayıcıyı ve devam eden otomatik sorguyu iptal eder.
- İlk bağlantı süresi Hakkında penceresi açıkken güncellenir. Ekran ölçeği değiştiğinde kullanılmayan çizim kaynakları bırakılır.

## 2.9.19

- Tepsi menüsü ilk sağ tıklamada oluşturulur. Metin biçimleri ve sistem animasyonu tercihi ihtiyaç anında yüklenir.
- Başlangıç tercihleri tek seferde okunur. İsteğe bağlı 30 saniyelik beklemeden sonra ayarlar yeniden kontrol edilir.
- Otomatik güncelleme kontrolü 60 saniye ertelenir. Elle kontrol ve çıkış bekleyen işlemi iptal eder.
- F1 → Genel bölümüne oturum, istemci ve ilk otomatik bağlantı süreleri eklendi.

## 2.9.18

- Gizlenen veya simge durumuna küçültülen ana pencere çizimi durdurur. Görseller, yazı tipleri ve metin fırçası gerektiğinde yeniden oluşturulur.
- Mini düğmeleri tek animasyon zamanlayıcısını paylaşır. Mini ve bildirim kapanınca pencere referansları bırakılır.
- Sayaç metni saniye değişince biçimlendirilir. Hakkında belgeleri pencere açıkken bir kez okunur. Karşılama tercihi diğer ayarlarla birlikte yüklenir.

## 2.9.17

- Windows ile başlatma artık önceki oturumdan kalan kayda bakarak güvenli başlangıç sorusu göstermez. İsteğe bağlı güvenli başlangıç için uygulama kapalıyken `vibeport.exe --safe` kullanılabilir.
- Otomatik bağlantı pencerenin çizilmesini beklemez. Çakışma kontrolü arka planda çalışır ve motor hazır olduğunda ilk hizmet sınaması zamanlayıcıyı beklemeden başlar.

## 2.9.16

- Bildirim kartı küçüldü. Kart hafifçe yukarı kayarak belirir, iki saniye görünür kalır ve yumuşakça kaybolur.
- Hafif görünümde veya hareket efektleri kapalıyken bildirimler animasyonsuz gösterilir.
- GitHub sürüm taslakları artık bu sürüme ait değişiklikleri otomatik olarak içerir.

## 2.9.15

- Arka planda oturum açılışı, ana pencereyi göstermeden başlar. İsteğe bağlı 30 saniyelik gecikme korunur.
- Tercihler tek oturumda okunur, çakışan uygulamalar tek işlem listesinde kontrol edilir.
- Mini ve tepsi durumunda gereksiz yenilemeler azaltıldı. Kapatma simgeleri geometrik olarak ortalandı.
- Başarı, uyarı ve güncelleme bildirimleri yenilendi.

## 2.9.14

- Ek seçenekler ekranındaki üç ayar ve yedekleme düğmeleri ana uygulamanın görünümüne uyarlandı.

## 2.9.13

- Kurulu sürümde Güncelleştir komutu paketi doğrular, kurulumu başlatır ve başarılı güncellemeden sonra uygulamayı yeniden açar.

## 2.9.12

- Önceki metalik düğüm simgesi ve Mini’nin düz köşeleri geri geldi.
- Dil ve gizlilik ekranından Bağlantı’ya geçerken arada Ayarlar görünmez.
- Hakkında ve lisanslar ekranı yenilendi. Ana ekranın alt kartları 14 piksel yukarı taşındı.

## 2.9.11

- Yeni V simgesi, ana ekranda ayrı durum kartları, yuvarlatılmış Mini ve kapatılabilir bildirimler eklendi.
- İlk normal açılışta kısa bir rehber gösterilir. Otomatik ve güvenli başlangıçta rehber açılmaz.
- Ayarlar ve güncelleme kontrolleri gruplandı. Güncelleme penceresi kurulu ve yeni sürümü birlikte gösterir.
- Onay pencerelerinde Vazgeç ilk odaktadır. Başarısız testten sonra yeniden sınama yolu gösterilir.
- Mini düğmelerinin geçişleri yalnızca etkileşim sırasında çalışır. Hafif modda ve hareket efektleri kapalıyken geçişler devre dışıdır.

## 2.9.10

- Ayar yedekleri geçici dosyaya yazılır. Geçersiz veya farklı türde bir dosyanın üzerine yazılmaz. Kaydetme hatasında değişen tercihler geri alınır ve geri alma hatası ayrıca bildirilir.
- Başlangıçta taşınabilir kopya ile kurulu istemci ayrılır. Görev aktarımı ve eski görev temizliği kullanıcı kimliğini kontrol eder.
- İptal edilen denetimin kaynakları işlem sonlandıktan sonra serbest bırakılır. Önceki oturumun geciken hata yanıtı yeni oturumu kapatmaz.
- Güncelleme sorgusu, indirme yönlendirmesi ve SHA-256 denetimlerinde geçersiz veriler reddedilir.
- Kurucu, beklenmeyen mevcut sürücüyü güncellemeye çalışmadan durur. Yeni istemci kapanamazsa zorla sonlandırmak yerine işlemi durdurur.
- Mini açıkken yinelenen bildirim kartları gösterilmez. Ekran ayarları değiştiğinde aktif monitör korunur.

## 2.9.9

- Sistem tepsisinden Vibeport Mini, sessiz mod, gecikmeli başlangıç ve hafif görünüm eklendi.
- Tercih aktarımı, sürüm notları, ilk çalıştırmada dil algılama ve beklenmedik kapanma sonrası güvenli başlangıç seçeneği eklendi.
- Gizlenen ana pencere çizim önbelleğini bırakır.

## 2.9.8

- İlk bağlantıda ana ekran ve sistem tepsisi doğrudan Bağlanıyor gösterir. Yeniden deneniyor yalnızca başarısız bir denemeden sonra görünür.

## 2.9.7

- Setup kurulu sürümü karşılaştırır ve Kur, Güncelle veya Onar seçeneğini gösterir. Daha yeni bir kurulumun üzerine yazılmaz.

## 2.9.6

- MSI ve uygulama sürümü eşitlendi. Başarısız güncellemelerde sürüm ve dosya özeti farkı gösterilir.

## 2.9.5.2

- Yalnızca aynı sürücü korunur. Uygulama dosyaları onarımda yeniden kurulur.

## 2.9.5.1

- Güncellemede doğrulanmış sürücü dosyasının gereksiz yere yeniden yazılmasını önlemek için MSI sürüm karşılaştırması eklendi.

## 2.9.5

- Kurulum ve kaldırma sihirbazına Türkçe ve İngilizce dil seçimi eklendi.
- Kurulu sürümü güncellerken MSI işlemi dosya ve kayıt doğrulaması başarılı olana kadar açık kalır. Hata durumunda geri alma istenir.
- Sistem tepsisi menüsü, bildirimler ve animasyonların yeniden çizim alanları yenilendi.

## 2.9.3

- Kilitli eski sürücü dosyasının silinmesi sonraki normal açılışa bırakılır. Tekrar onarım gerekmez.

## 2.9.2

- Kurulum ve onarım sonrası eski başlangıç kayıtları ve doğrulanmış 2.6.0 / 2.6.1 dosyaları temizlenir. Aynı oturumda eski ve yeni istemcinin birlikte çalışması engellenir. Kullanıcı belgeleri korunur.

## 2.9.1

- Kurulu hizmet yalnızca bağlantı için başlatılır. Tam çıkışta ve bağlantı kesildiğinde otomatik durur. Aktif tepsi bağlantısı korunur.

## 2.9.0

- Kurulu istemci, hizmetin çalıştığını ve işlem kimliğini denetler. Kurulum eksikse yönetici izniyle taşınabilir moda geçmez.
- Bağlantı kapalıyken düzenli durum sorgusu durur. Tepside kararlı kurulu bağlantı daha seyrek kontrol edilir. Ağ değişimi ve uykudan dönüş bildirimleri birleştirilir.
- Ana ekranın sabit görseli yeniden kullanılır. Pencere gizlendiğinde, küçültüldüğünde veya ayarlara geçildiğinde bu önbellek bırakılır.
- Başlatma arka planda yapılır. Başlatma sırasında gelen çıkış isteği işlem sonunda uygulanır.
- Yeni sürüm elle indirilebilir. Paket boyutu, SHA-256 listesi ve varsa GitHub özeti kontrol edilir. Kurulum kullanıcıya bırakılır.
- Türkçe ve İngilizce arayüze varsayılan ayarlar, klavye kısayolları, lisanslar ve sürüm geçmişi eklendi.

## 2.8.0

- Kurulu arayüz normal kullanıcıyla çalışır. Ağ işlemlerini Windows hizmeti yürütür. Taşınabilir sürümün izin modeli korunur.
- Kurulum ve onarım sonunda arayüz otomatik açılır. Ana pencere ve kurulum ekranları açılışta ortalanır.
- Kaldırma ekranında yalnızca mevcut kullanıcının tercihlerini silme seçeneği eklendi.

## 2.7.2.6

- Kurulu ve taşınabilir kopyalar aynı bilgisayarda ikinci bir uygulama örneği açmaz. Aynı oturumda elle başlatma açık pencereyi öne getirir.
- Art arda başlatma istekleri tekilleştirilir. Otomatik başlangıç çalışan pencereyi öne getirmez.

## 2.7.2.5

- Pencere ilk açılışta ana ekranın kullanılabilir alanında ortalanır. Sürükleme bitince konumu Windows hesabına kaydedilir.
- Çözünürlük değişince göreli konum korunur. Kayıtlı ekran bulunamazsa pencere ana ekrana döner.

## 2.7.2.4

- Güncelleme denetimi üç ve dört bileşenli sürümleri sayısal olarak karşılaştırır. Eksik dördüncü bileşen sıfır sayılır.
- Arayüz, tanı kayıtları, paket adları ve GitHub yayın etiketleri tam sürüm numarasını kullanır.

## 2.7.2.3

- Onarım ve kaldırma sırasında istemci, sistem tepsisinde çalışan kurulu uygulamayı da kapatır.
- Başarılı kaldırmadan sonra istemci, bu kuruluma ait oturum açma görevini temizlemeyi dener. Farklı bir yürütülebilir dosyaya veya parametreye bağlı görevleri korur.

## 2.7.2 • Dosya sürümü 2.7.2.2

- Windows Ayarları ve Denetim Masası üzerinden kaldırma işlemi vibeport istemcisinde onaylanır. Taşınabilir paket ayrı bir kaldırıcı içermez.

## 2.7.2 • Dosya sürümü 2.7.2.1

- Kurulum paketi dosya adlarını ve SHA-256 değerlerini kontrol eder. Yeniden başlatma beklenirken doğrulama tamamlanmış gibi gösterilmez.
- Onarım veya kurulum hatasından sonra seçenekler Windows’taki gerçek kurulum kaydına göre yenilenir.
- Başlangıç görevinin kullanıcı ve tetikleyici bilgileri denetlenir. Arka planda çalış ayarı oturum açarken de uygulanır.
- Bakım işlemi eski hizmetin çalıştırılabilir dosyasını bağımsız değişkenlerinden ayırır.
- Bozuk ayar değerlerinde varsayılanlar korunur. Kaynak arşivi yalnızca belirlenmiş dosya türleri ve proje belgeleriyle oluşturulur.

## 2.7.2 • Yayın adayı

- Güncelleme bildirimi bulunan sürümü gösterir ve sürüm karşılaştırması derlenen uygulamanın numarasını kullanır.
- Ayar hataları bağlantı ekranından ayrıldı. Tercih değişiklikleri mevcut ağ hatasını silmez.
- Windows başlangıç görevi tam uygulama yolu ve çalıştırma parametresiyle denetlenir. Farklı bir kurulumun dosyaları ezilmez.
- Yerel test adlarının genel DNS hizmetine gönderilmesi ve geçersiz nokta dizilerinin varsayılan ad sayılması engellendi.
- Medya doğrulaması boş sonuçları başarılı saymaz. Beklenen kayıt ve HTTPS görsel adresi aranır.
- Tanı kapatıldığında kayıt işlemi durur. İlgisiz masaüstü dosyaları için ek biçim denetimi eklendi.
- Kullanıcı rehberi, ayarların varsayılan değerleri, sorun çözme ve kaldırma adımları yeniden yazıldı.

## 2.7.1

Bakım sonuçları ayarlarda ortalanır ve 3,5 saniye sonra kapanır. Ana ekranın bağlantı durumu korunur.

## 2.7.0

- Yeni vibeport adı, pencere yazısı, simge dosyaları ve bağımsız kullanıcı ayarları.
- Türkçe ve İngilizce arayüz, sistem tepsisi ve test penceresi.
- İsteğe bağlı GitHub sürüm sorgusu ve yerel tanı.
- Yeniden kullanılan yazı biçimleri, kısmi çizim ve yumuşatılmış anahtar hareketleri.
- Taşınabilir paket ve isteğe bağlı kurulum, kaldırma, SHA-256 dosyaları.
- Windows otomatik derleme, test ve taslak sürüm iş akışı.

## 2.6.1

Ortalanmış bağlantı düğmesi, düşük bellekli dalga önbelleği ve sayaç güncellemesi.

## 2.6.0

Siyah-gümüş arayüz, üç boyutlu düğüm ve sekiz bölümlü gösterge.
