# V1.0 temel denetim

Denetim, `v1.0.0` etiketindeki çalışan ağaç üzerinde yapıldı. Etiket `61564d1` üzerindedir. Kullanıcı değişiklikleri geri alınmadı. Bu turda etiket öncesi 55 test yeniden çalıştı: kural motoru 52, birim 1, entegrasyon 2. Hepsi geçti.

## P0

Düzeltme taslağı görev başlığını ve personel anlık görüntüsünü kopyalıyor, konaklama ve gider satırlarını kopyalamıyordu. `PriorConfirmed` taslakta zorla kapatılıyordu. Bu, aynı girdiyle yeniden hesapta önceki toplamı bozardı. Avans satırı ayrıca kopyalanmıyordu; tutar yalnız katılımcı alanında kalıyordu. Sürekli görev kaydından taslak açılamıyordu.

## P1

- Madde 43 kataloğu, metinde olmayan “yalnız sürekli görev” sınırını doğrulanmış diye işaretliyordu.
- Memur eşin her durumunda sürekli görev sonucu tamamen kapanıyordu. Madde 45 son fıkra yalnız aynı eski ve yeni görev mahallindeki (c) yarısını söyler.
- 4/B sürekli görev, Hakem Kurulu Kararı m. 47 şartları oluşsa bile kesin tutar üretmiyordu. Geçici 4/B için sözleşme metni okunmadığı halde sıfır hak gibi anlatılıyordu.
- Ortak sevk faturası personele dağıtılamıyordu.
- `System.Security.Cryptography.Pkcs` 8.0.1 için NU1902 ve NU1903 uyarıları vardı.
- Şema `EnsureCreated` ile kuruluyor. Ayrı EF migrasyonu yok.

## P2

- Geçici görev personel kutusu ilk 100 kaydı yüklüyordu. Görev ekranında arama yoktu.
- Excel formül hücresi, sayı olarak yazılmış sicil ve sistem klasörüne yazma ayrıca kapatılmamıştı.
- Aynı veri tabanına ikinci pencere engellenmiyordu.
- PKCS uyarısı “uygulama bu API’yi çağırmaz” diye kapatılmıştı.

## P3

- Örnek 27, 28 ve 29’un eldeki nüshası YTL ibarelidir. Güncel form diye işaretlenemez.
- KGM cetveli yok. 5275 mali formülü yok. Jandarma tutarı yok.
- WPF başlangıç, bellek ve 1366×768 dolaşması ölçülmedi. Dört saniyelik süreç açılışı kabul testi değildir.
- 10.000 personel, 50.000 görev ve 100.000 hesap satırı yüklenmedi.
