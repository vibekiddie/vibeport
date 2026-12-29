# Gizlilik / Privacy

**Yerel tanı** ve **açılışta güncelleme kontrolü** varsayılan olarak kapalıdır.

- Uygulama tercihleri geçerli hesapta HKCU\Software\vibeport altında saklanır. Dil ve açılış tercihleri dahildir.
- Yerel tanı açıkken varsayılan hizmet testinden sonra masaüstüne vibeport-tani.txt ve aynı kayıt anahtarına LastCheck yazılabilir. Zaman, sürüm, numaralı test sonuçları, bağlantı profilleri, hata kodları ve sayaçlar bulunur. Gezinti geçmişi, ham paketler, IP listeleri ve çerezler rapora eklenmez. Rapor paylaşılmaz. Masaüstü eşitleme açıksa rapor başka bir hizmetle eşitlenebilir.
- Tanıyı kapatmak eski kayıtları silmez. Dosyayı kendin silebilirsin. Kaldırma sırasında **Kullanıcı tercihlerimi de sil** seçeneği LastCheck değerini de temizler.
- Bağlantı testi, KULLANIM.md içinde belirtilen hizmetlere istek yapar. Özel test adresini sen seçersin. Şifreli DNS açıksa desteklenen sorgular Cloudflare veya Google'a iletilebilir. Sistem DNS'ine geri dönülebilir.
- Sürüm kontrolü elle veya izin verirsen açılışta api.github.com adresine HTTPS isteği gönderir. GitHub bağlantı IP adresini ve istemci sürümünü görebilir. Tanı raporu eklenmez. Güncelleştir seçildiğinde GitHub üzerinden paket ve SHA256SUMS.txt indirilir. Kurucu %LOCALAPPDATA%\vibeport\Updates altında saklanır ve doğrulanırsa çalıştırılır. Portable ZIP yalnızca kaydedilir.

The installed app uses a local Windows service for network processing. The desktop client controls it via a local named pipe. Login startup uses the current user Run key. Local diagnostics and startup update checks default to off. Preferences are saved under the current Windows user. Optional diagnostics write test numbers, counters, timestamps and status codes to the Desktop and the registry. Turning diagnostics off stops future writes and retains existing files. Desktop sync software may copy them. Network checks contact the public services listed in KULLANIM.md. Encrypted DNS can send queries to Cloudflare or Google and fall back to system DNS. Manual or opt-in startup update checks contact GitHub, which receives the connection IP and client version. Requested downloads contact GitHub and its release file servers for the package and checksums. Update now starts verified setup. Portable ZIPs are only saved. No report is uploaded.

Oturumun beklenmedik kapanmasını algılamak için yerel kullanıcı ayarlarında SessionOpen değeri tutulur. Tercih yedeği yalnızca sen dışa aktardığında seçtiğin klasöre yazılır. .vbp düz metindir. Tanı veya oturum kayıtları içermez.

A local SessionOpen flag detects interrupted sessions. Exported .vbp files contain plain-text preferences only. No session history or diagnostic data is exported.
