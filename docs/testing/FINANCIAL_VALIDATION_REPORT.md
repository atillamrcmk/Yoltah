# Mali doğrulama

Beklenen tutarlar üretim çıktısından kopyalanmadı. 2026 cetvelinde 5–15. derece gündeliği 850,00 TL kabul edildi.

| Senaryo | Bağımsız hesap | Test |
|---|---|---|
| Aynı güzergâh, 400 km, yalnız kişisel yer değiştirme | 20 × 850 = 17.000. Mesafe 400 × 850 × %5 = 17.000. Birinci toplam 34.000. İkinci eş yarım mesafe 8.500. Toplam 25.500 | `Personal_relocation_for_two_spouses_on_the_same_route_matches_the_half_distance_split` |
| Memur eş + bir çocuk | Eş 10 kat, aile gündeliği ve taşıtına yazılmaz. Çocuk 10 kat kalır | `Same_route_spouse_is_not_paid_again_as_a_family_member` |
| Atanmayan memur eş | 10 kat durur | `Spouse_who_is_not_appointed_remains_a_family_member` |
| 4/B, 2028, şartlar tam | Dönem dışı. Kesin toplam boş | `Article_47_does_not_apply_outside_2026_and_2027` |
| Ortak fatura 3.000 TL, pay 1.500 + 1.500, gündelik 850 | Tavan 850 × 1,6 = 1.360. Ödenebilir 1.360 + 1.360 = 2.720. Fatura aşılmaz. İkinci kayıt kesinleşmez | `Ortak_fatura_limiti_asar_ve_ikinci_kayitta_engellenir` |

Farklı güzergâh, 7898 aslı gelmediği için kesin tutara kapalıdır. V1.0 düzeltme testinin eski ikilide çalıştırılması bu turda yapılmadı.
