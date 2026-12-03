# Kural kataloğu

Kural kümesi: `6245-2026.1`. Tarife sürümü: `H-2026.1`. Para birimi kuruştur. Yuvarlama `APP-ROUND-KURUS` teknik politikasıdır; kanunda karşılığı gösterilmediği için hukuki durumu inceleme bekler. Aynı gündelik dilimindeki kesirler toplanır, yarım kuruş sıfırdan uzağa bir kez yuvarlanır. Konaklama her gece için fatura ile tavanın küçüğüdür.

| Kod | Durum | Hüküm | Formül | Test |
|---|---|---|---|---|
| HK-03 | Verified | 6245 m. 3/g, Tebliğ 41 | İl veya ilçe sınırı mahalli sayılmaz. Doğrulanmış içerde gündelik 0. Doğrulanmamışsa kesin sonuç yok. | Motor |
| HK-07 | Verified | 6245 m. 7 | Kadro 1–4 ve aylık derece numarası daha büyükse kadro; aksi halde aylık. Unvan tutar belirlemez. | Motor |
| HK-33-A | Verified | m. 33/a, H Cetveli | Her takvim günü o günün yürürlükteki dilimi. | Motor, yıl sınırı |
| HK-33-B | Verified | m. 33/b, dipnot 2 | Taban 890 TL. Türkiye 1,3; bölge 1,1; il 0,9. Kapsam kullanıcı beyanıdır. | Motor |
| HK-33-D | Verified | m. 33/d, dipnot 1, AYM 2015/108 | 1–10: ×1,60; 11–90: ×0,50; 91–180: müstahak gündeliğin %40’ı. Belge yoksa veya ücretsizse 0. Gündelik 0 ise tavan 0. | Motor |
| HK-39 | Verified | m. 39 | 13.00 ve 19.00 dilime dâhilse 1/3 veya 2/3. Gece (dönüş ertesi gün 00.00 ve sonrası) tam. | Sınır saat testleri |
| HK-42 | Verified | m. 42 | Gün 1–90 katsayı 1; 91–180 katsayı 2/3; sonrası 0. Ara verme sıfırlamaz. Önceki gün teyitsizse kesinleşmez. 33/b hariç. | Motor |
| HK-43 | SourceVerified / PendingInstitutionalReview | m. 43 | Seyahat günü, hareketten varışa her 24 saat ve artan kesirdir. Metin bunu yalnız sürekli göreve sınırlamaz. Motor geçici görevde madde 39 kullanır ve madde 43’ü ikinci gündelik olarak eklemez. Bu ayrım kurum teyidi bekler. | Motor |
| HK-10 | Verified | m. 10 | Yol, yevmiye, aile ve yer değiştirme ayrı kalem. | Motor |
| HK-14 | Verified | m. 14 | Taşıt tutarı beyan edilir. | Motor |
| HK-44 | Verified | m. 44 | Hak sahibi fert için yolculuk gündeliği ve taşıt, yer değiştirme kaleminden ayrı. | Motor |
| HK-45 | SourceVerified / ImplementationVerified | m. 45 | 20 kat, fert 10 kat, aile tavanı 40 kat, km × gündelik × %5. | Motor |
| HK-45-ES | SourceVerified / PendingInstitutionalReview | m. 45 son fıkra; ASBÜ örneği; MEB 05.10.2026 aktarımı | Aynı güzergâhta memur eş bu kayıtta 10 kat, aile gündeliği ve aile taşıtı olarak yazılmaz. (c) yarısı eşin kendi kaydındadır. 7898 sayılı yazının aslı yok. Farklı güzergâh kesinleşmez. | Motor |
| HK-47-KARAR | SourceVerified / ImplementationVerified | 2025/1 Hakem Kurulu Kararı m. 47 | Sürekli görevde, kısmi zamanlı olmayan, 6245’e tabi idarede, kanunen veya sözleşmeyle sürekli görev yolluğu almayan 4/B personel için 5. derece gündeliği. 2026’da 850 TL. 1 Ocak 2026 – 31 Aralık 2027. Geçici göreve uygulanmaz. | Motor |
| HK-47 | Verified | m. 47 | Kayıt yoksa kilometre üretilmez. | Uygulama |
| HK-59 | Verified | m. 59 | Vade dönüş + 1 ay. Aşım uyarıdır. | Motor |
| HK-37 | Verified | m. 37 | Kurs türü tek başına hak doğurmaz. | Metin |
| HK-36 | PendingReview | m. 36 | Erbaş ve er tutarı üç bakanlıkça belirlenir. Otomatik tutar yok. | Engel |
| HK-08 | PendingReview | m. 8 | 4/B ve diğer statü otomatik tutar üretmez. | Entegrasyon |
| HK-45-ES | PendingReview | m. 45 son | Memur eşte (c) yarım ile 10 kat çakışması kilitler. | Motor |
| HK-PROTOKOL | PendingReview | Protokol m. 21–22 | Ödeme sorumluluğu vardır, formül yoktur. Jandarma tutarı hesaplanmaz. | Engel |
| APP-ROUND-KURUS | PendingReview | Kanunda yok | Kuruş, tek yuvarlama. | Birim |

Kesinleşebilir sonuç için bütün kalemler `Verified` olmalı ve engel bulunmamalıdır. `PendingReview` toplamı boş bırakır.
