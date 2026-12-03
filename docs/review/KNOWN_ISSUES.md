# Bilinen sınırlar (V1.1)

Güncel liste `docs/testing/KNOWN_ISSUES.md` ile birlikte okunur.

Pilotu engelleyenler:

- Gerçek WPF kabul dolaşması ve ekran görüntüsü yok.
- Yayınlanmış uygulamanın başlangıç ve bellek ölçümü yok.
- KGM cetveli yok. Mesafe elle girilir ve hukuki mesafe sayılmaz.
- Örnek 27, 28 ve 29 güncel resmî form olarak basılmaz.
- 5275 ve jandarma tutarı yok.
- 4/B geçici görev sözleşme hükmü okunmadan kesinleşmez.
- Ortak sevk faturası servistedir, sevk ekranında henüz yoktur.
- Şema hâlâ `EnsureCreated`. Eski kullanıcı dosyası için ayrı migrasyon denemesi yapılmadı.

Pilotu tek başına engellemeyenler:

- Düzeltme taslağı satır kaybı kapatıldı.
- Doğrulanmış 4/B sürekli görev ve aynı yere atanan eş hesabı açıldı.
- PKCS 10.0.13 ile çözüm taraması temiz.
- İkinci pencere aynı veri tabanını açmaz.
- Excel formül ve boyut sınırları durur.
