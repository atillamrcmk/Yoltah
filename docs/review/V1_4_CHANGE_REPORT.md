# YOLTAH V1.4 değişiklik notu

Sürüm `1.4.0`. V1.3 paketi `artifacts/publish/v1.3/` altında durur. Proje sıfırdan yazılmadı.

## Eklenen hesap

`Yoltah.RuleEngine.TransferFinance` personel harcırahı, damga, yakıt tahmini, gider paylaşımı, mutabakat ve doğrulama durumunu ayırır. Para `decimal`dır. Ara adımda kuruşa yuvarlanmaz. Damga ve eşit payın son adımı iki haneye yuvarlanır.

Ortak konaklama servisi `SharedCost` yerinde kaldı. Sevk gideri onu çağırmaz.

## Ekran

Sevk ve nakil içine “Sevk gideri” sekmesi eklendi. İç sekmeler: genel mali bilgiler, personel harcırahları, yakıt ve HGS, gider paylaşımı, avans ve mahsup, hesaplama dökümü, mevzuat ve doğrulama. Eski Görev, Personel, Ortak gider ve Sonuçlar sekmeleri durur.

Brüt, net, özel pay ve devlet payı ayrı yazılır. Paylaşım “Taslak” veya “Kesin tutar yok” olarak görünür. Referans dökümü, belgede görülen yakıt payını formül diye üretmez.

## Çıktı

PDF ve Excel dökümü resmî belge değildir. 2024 gündelik tablosu ve 1,5 kat konaklama açıklaması kopyalanmadı.

## Test

Yeni testler `tests/Yoltah.RuleEngineTests/TransferFinanceTests.cs` içindedir. Golden sayılar belgeyle aritmetik karşılaştırma içindir.

## Açılış ve bellek

V1.3 ölçümü gizlenmedi. Aynı makinede yayınlanan V1.3 ilk pencere 26,9 saniye ve 182 MB, sonraki açılış 2,1 saniye ve 170 MB idi. Yüz ekran geçişinden sonra küme 307 MB, tepe 314 MB idi. 30 dakika ve 125/150/200 DPI ölçülmedi. Ayrıntı `docs/testing/V13_WPF_PERFORMANCE.md` içindedir. V1.4 bu süreyi düzeltmiş değildir.

## Kesin olmayanlar

Doğrulanmayan paylaşım kuralı tahakkuka bağlanmadı. Ayrıntı `docs/legal/TRANSFER_UNVERIFIED_RULES.md` içindedir.
