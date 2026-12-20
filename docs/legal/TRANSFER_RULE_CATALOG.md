# Sevk gideri kural kataloğu

Durumlar birbirinin yerine geçmez. “Belgede gözlendi” satırı hukuki onay değildir.

| Kod | Konu | Dayanak | Durum | Motor |
|---|---|---|---|---|
| SVK-SINIF | Devlet, özel, karma, kanuni istisna, inceleme bekleyen | Sınıf kaydı. Her sınıfın ödeme sorumluluğu metin olarak ayrı | Kurum teyidi bekliyor. Kesin hesaba kapalı | `FinancialValidationService.Describe` |
| SVK-HARCIRAH | Gündelik × gün. Konaklama yalnız `PaidToPersonnel` iken eklenir | 6245 ve H Cetveli genel çerçevesi. Test gündeliği dış girdi | Aritmetik doğrulandı. Jandarma tutarı mevzuattan seçilmedi | `PersonnelAllowanceCalculator` |
| SVK-KONAKLAMA | Kurum konaklaması personele ödenmez | Mali durum alanı. Metinden tahmin yok | Aritmetik doğrulandı | `LodgingFunding` |
| SVK-DAMGA | Oran `DV-REF-2026-08` = 0,00759. Sonuç iki hane, 0’dan uzak | Kurum referans aritmetiği. 488 satırı teyit edilmedi | Belgede gözlendi. Aritmetik doğrulandı. Mevzuat dayanağı doğrulanmadı | `StampDutyCalculator` |
| SVK-MAHSUP | Daha önce damgalanan matrah tekrar damgalanmaz | Kesinti anı kurum teyidi bekler. Bir kuruşluk yuvarlama farkı not edildi | Kurum teyidi bekliyor. Kesin hesaba kapalı | `AlreadyStampedGross` |
| SVK-YAKIT | km, litre/100 km, litre/km, TL/litre. Gerçekleşen ayrı | Tüketim ve fiyat tarihli girdi olmalı. Güzergâh planı yok | Birim dönüşümü test edildi. Fiyat kaynağı bu sürümde katalog değil | `FuelExpenseCalculator` |
| SVK-PAY | Açık paylar havuzu aşamaz. Aynı fatura iki kez yazılamaz. Sıfır payda bölmez | Bütünlük kontrolü. Hukuki paylaşım formülü değil | Aritmetik doğrulandı. Kesin hesaba kapalı | `ExpenseAllocationService` |
| SVK-ESIT | Personel brütünün özel sevk sayısına eşit taslak bölünmesi | 44.710 / 5 = 8.942 belgede gözlendi | Belgede gözlendi. Mevzuat dayanağı doğrulanmadı | `EqualDraft` |
| SVK-YAKIT-PAY | 31.415,14 ve 4.739,61 | Özgün Excel formülü yok. Tutarlar girdi | Belgede gözlendi. Formül doğrulanmadı | Referans dökümü |
| SVK-TOPLAM | Devlet + özel = genel toplam. Damga brüte eklenmez. Konaklama ikinci kez eklenmez | Belge toplamları | Aritmetik doğrulandı. Kesin hesaba kapalı | `TransferReconciliationService` |
| SVK-IADE | İade ve mahsup ayrı kavram | Kayıt türleri `Refund` ve `Settlement` | Bu sürümde tahakkuk üretmez | Tür ayrımı |
