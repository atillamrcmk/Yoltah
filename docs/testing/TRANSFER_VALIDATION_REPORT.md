# Sevk gideri doğrulama raporu

Tarih: 3 Aralık 2026. Golden testler hukuki onay değildir.

Test koşusu: kural motoru 76, birim 1, entegrasyon 5. Başarısız 0. Performans testleri bu koşuya alınmadı. Eski 66 teste 16 sevk testi eklendi.

Pencere: `artifacts/publish/v1.4/win-x64/Yoltah.exe`, sentetik `artifacts/ui-v14`. Sevk gideri sekmesi açıldı. Referans dökümü brüt 44.710,00, net 44.370,65, özel pay taslak 76.125,14, devlet payı taslak 4.739,61 gösterdi. Görüntüler `docs/testing/screenshots/v1.4/` altındadır. 1024 genişlik bu yeni sekmede ayrıca ölçülmedi.

## Belgeyle eşleşen aritmetik

Aşağıdaki tutarlar, test girdileri ve `DV-REF-2026-08` oranı ile yeniden üretildi. Eşleşme, belgenin hukuken doğru olduğunu göstermez.

- PERSONNEL-001: 2.550,00 gündelik, 2.720,00 konaklama, 5.270,00 brüt, 40,00 damga, 5.230,00 net.
- PERSONNEL-002: 2.550,00 brüt, 19,35 damga, 2.530,65 net. Konaklama personele yazılmadı.
- PERSONNEL-003: sürücüler 10.540 / 80,00 / 10.460. Yedi refakat grubu 34.170 / 259,35 / 33.910,65. Hepsi 44.710 / 339,35 / 44.370,65.
- ALLOCATION-001: yakıt payları 31.415,14 ve 4.739,61. Özel 76.125,14. Devlet 4.739,61. Genel 80.864,75. Damga genel toplama eklenmedi.
- 25 litre/100 km = 0,25 litre/km.

## Mevzuatla doğrulanan çerçeve

- Personel harcırahı ile nakil gideri ayrı işlem olarak tutuldu. `SharedCost` sevk motoru yapılmadı.
- Protokol madde 21, 22 ve 23 bu oturumda okundu. Madde 22 istek dışı nakilde yolu ve jandarma harcırahını Bakanlık avansına bağlar. Madde 23 kumanyadır. Bu maddelerden paylaşım formülü açılmadı.
- 5275’ten mali formül açılmadı.
- Damga oranı sürümlü tarifededir.
- Paylar havuzu aşamaz. Negatif gider ve ikinci kez aynı fatura reddedilir. Sıfır payda bölme yapmaz.
- Konaklama hem harcırahın içinde hem ayrı gider olursa mutabakat kapanmaz.

## Kurum teyidi bekleyenler

- Belgedeki paylaşımın istek dışı nakilde kamu giderini özel sevke yükleyip yüklemediği.
- Madde 21(4)(a) ile referans belgedeki pay tablosunun aynı işlem olup olmadığı.
- CTE 167 ve 167/2’nin bu paylaşımla ilişkisi.
- 0,00759 oranının kâğıdı ve kesinti anı.
- Avans ve mahsup yuvarlamasındaki bir kuruş.
- Jandarma gündelik tutarı. Test girdisi kadro kuralı değildir.
- Yakıt payının üretim formülü. Özgün Excel bulunamadı.

## Kapalı kalan sonuç

Sevk dökümü kesin tahakkuk değildir. PDF ve Excel çıktısı resmî onaylı belge değildir. Kişisel borç üretilmez.
