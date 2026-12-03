# V1.3 WPF açılış

Makine: Windows NT 10.0.26300, 16 mantıksal işlemci, yaklaşık 16 GB bellek. 4 GB kurum bilgisayarı değildir. DPI %100.

Ölçüm `acilis-olcum.txt` ve arayüz koşucusunun pencere süresi. Süreç başlangıcından ilk `OnStartup` satırına kadar olan süre, çalışma zamanı ve WPF yükünü birlikte içerir. Kaynak sözlüklerinin `OnStartup` içindeki payı ayrıca 15 ms’nin altındadır. Bağımlılık kabı yoktur.

| Çalıştırma | Süreçten koda | Veri tabanı | İlk çizim | Pencere (koşucu) | Küme |
|---|---:|---:|---:|---:|---:|
| Yeni derlemenin ilk açılışı | 25,8 sn | 3,8 sn | 30,6 sn | 20 sn içinde görünmedi | — |
| Aynı dosyaların sonraki açılışı | 0,31 sn | 1,4 sn | 2,2 sn | 2,4 sn / 3,1 sn / 4,2 sn | 180–181 MB |
| Ekranlar ve 100 geçiş sonrası | — | — | — | — | 307 MB, tepe 314 MB |

İlk 25,8 saniye kodun ilk satırından öncedir. Aynı dosyalar ikinci kez açılınca bu süre 0,3 saniyeye iner. ReadyToRun paketi ayrıca üretilmedi. Kırpma ve Native AOT uygulanmadı.

100 sayfa geçişi aynı pencerede yapıldı. Küme 181 MB’den 307 MB’ye çıktı. Çöp toplama zorlanmadı. 30 dakika ölçülmedi.

Yayınlanan `artifacts/publish/v1.3/win-x64/Yoltah.exe` aynı makinede ölçüldü. İlk pencere 26,9 saniye ve 182 MB. Hemen sonraki açılış 2,1 saniye ve 170 MB. Bu satırlar paket üretildikten sonra yazıldı. Paketin bilgi sürümü `1.3.0+9cd7d3520494304cc224ae6b8f4c07d3044c9ddf` olarak kaldı.

Hedefler: soğuk ilk açılış yaklaşık 3 saniye değil. Sıcak açılış 3 saniyeye yakın. Boşta 150 MB ve kullanımda 250 MB tercihlerinin üstünde.
