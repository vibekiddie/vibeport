# GitHub güncelleme kontrolü

[Son kararlı yayın](https://github.com/vibekiddie/vibeport/releases/latest) için **Actions → Verify latest public update → Run workflow** yolunu kullan. Aynı kontrol Windows üzerinde `tools\check-release.cmd` ile çalışır. GitHub’da kararlı yayın yapıldığında iş akışı ayrıca tetiklenir.

Kontrol, uygulamanın kendi sürüm okuyucusunu ve indirme kodunu kullanır. Test programının sürümü 0.0.0.0 olduğundan son yayını yeniden indirebilir. Kurucuyu çalıştırmaz. Herkese açık kararlı bir yayın ve GitHub erişimi gerektirir. Taslaklar ve ön sürümler son kararlı yayın sayılmaz.

1. Etiketin sürümü ile Setup dosyasının sürümünü karşılaştırır.
2. Setup ve Portable dosyalarının boyutlarını ve özetlerini GitHub verisi ve SHA256SUMS.txt ile karşılaştırır. Test iki paketin ve SHA256SUMS.txt dosyasının GitHub özetini ister. Çevrimdışı kontrol için proje kökünden `tools\check-release.cmd out out\release.json` çalıştır. JSON dosyasında yayın etiketi, taslak ve ön sürüm bilgileri ile üç dosyanın adı, boyutu ve SHA-256 özeti bulunmalıdır. Yerel verilerle yapılan bu test gerçek bir GitHub yayınının kaynağını doğrulamaz.
3. Sonuçta iki **Verified** satırı ve sıfır çıkış kodu beklenir.

## Canlı kurulum sınaması

Yalıtılmış Windows ortamında otomatik güncellemeyi destekleyen önceki kurulu sürümle başla. Ctrl+U ile sürümü sorgula, Yenilikler ekranında eski ve yeni sürümleri karşılaştır. Güncelleştir seçeneğiyle yönetici onayını bir kez reddet ve eski sürümün çalıştığını kontrol et. Tekrar denediğinde onay ver, gereksiz ikinci bir kurulum adımı olmadan güncellenmesini ve yeniden açılmasını kontrol et. Ayarlar ile Windows başlangıç tercihinin korunduğunu doğrula.

2.9.12 kurucuyu elle açmayı gerektirir. Tam otomatik geçiş sınaması için 2.9.13 veya sonraki bir sürümden daha yeni bir kararlı yayına geçmek gerekir.