# V1.5 arayüz kabulü

Tarih: 3 Aralık 2026. Çalıştırılan dosya: `artifacts/publish/v1.5/win-x64/Yoltah.exe`, dosya sürümü 1.5.0.0. Veri klasörü sentetiktir. Kullanıcının gerçek veri tabanı açılmadı.

Görüntüler `docs/testing/screenshots/v1.5/` altındadır. Pencere 1440×860.

| Adım | Durum |
|---|---|
| Sentetik dört personel, toplu hesap | PASS. `v15-toplu.png`. Personel A kesin tutarsız, B 580,00, C ve D 566,67. |
| Tarife seçiminin ekranda görünmesi | PASS, aynı görüntü. 3600 ek gösterge 870 TL, 1400 ek gösterge 850 TL. |
| REF-002 mutabakat uyarısı | PASS. `v15-mutabakat.png`. 7,23 / 7,10 / 0,13 TL ayrı satır. |
| Hesaplama dökümü | PASS. `v15-dokum.png`. Gündelik 20.460,00, yakıt 20.258,70, genel 60.638,70. Yasal konaklama “Ödeme oluşmadı”. |
| Toplu taslak PDF ve Excel | PASS. Düğme `artifacts/publish/v1.5/win-x64/toplu-cikti/` altına pdf ve xlsx yazdı. |
| Personel modülünde kayıt oluşturma | NOT TESTED. |
| Yakıt ve konaklama kutularına elle yazma | NOT TESTED. REF-002 düğmesi ham girdiyi kodda kurar. |
| Taslak kaydet, yeniden aç, düzeltme taslağı | NOT TESTED. |
| Sevk PDF ve Excel kaydet penceresi | NOT TESTED. |
| 1024×768, 1366×768, 1920×1080 | NOT TESTED. |
| %125, %150, %200 DPI | NOT TESTED. |

Sekmeler üst üste binmiyor. Eksik 4/B tutarı 0,00 TL olarak görünmüyor.
