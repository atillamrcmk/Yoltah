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
| HK-43 | Verified | m. 43 | Yalnız sürekli görev yolculuğu: 24 saat ve artan kesir tam gün. Geçici görevde uygulanmaz. | Motor |
| HK-10 | Verified | m. 10 | Yol, yevmiye, aile ve yer değiştirme ayrı kalem. | Motor |
| HK-14 | Verified | m. 14 | Taşıt tutarı beyan edilir. | Motor |
| HK-44 | Verified | m. 44 | Hak sahibi fert için yolculuk gündeliği ve taşıt, yer değiştirme kaleminden ayrı. | Motor |
| HK-45 | Verified | m. 45 | 20 kat, fert 10 kat, aile tavanı 40 kat, km × gündelik × %5. | Motor |
| HK-47 | Verified | m. 47 | Kayıt yoksa kilometre üretilmez. | Uygulama |
| HK-59 | Verified | m. 59 | Vade dönüş + 1 ay. Aşım uyarıdır. | Motor |
| HK-37 | Verified | m. 37 | Kurs türü tek başına hak doğurmaz. | Metin |
| HK-36 | PendingReview | m. 36 | Erbaş ve er tutarı üç bakanlıkça belirlenir. Otomatik tutar yok. | Engel |
| HK-08 | PendingReview | m. 8 | 4/B ve diğer statü otomatik tutar üretmez. | Entegrasyon |
| HK-45-ES | PendingReview | m. 45 son | Memur eşte (c) yarım ile 10 kat çakışması kilitler. | Motor |
| HK-PROTOKOL | PendingReview | Protokol m. 21–22 | Ödeme sorumluluğu vardır, formül yoktur. Jandarma tutarı hesaplanmaz. | Engel |
| APP-ROUND-KURUS | PendingReview | Kanunda yok | Kuruş, tek yuvarlama. | Birim |

Kesinleşebilir sonuç için bütün kalemler `Verified` olmalı ve engel bulunmamalıdır. `PendingReview` toplamı boş bırakır.
