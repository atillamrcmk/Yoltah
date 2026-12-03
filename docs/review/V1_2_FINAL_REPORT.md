# YOLTAH 1.2 sonuç

Sürüm damgası `1.2.0`. Bilgi sürümü `1.2.0+61564d128c028a563dd7bd74f6e8cbac2e56258b`. Bu damga v1.0 etiketinin commit’idir. 1.2 değişiklikleri commit edilmedi. İkili, bu çalışma ağacından derlendi. `v1.0.0` etiketi duruyor.

Paket: `artifacts/publish/v1.2/win-x64/Yoltah.exe`
ZIP: `artifacts/publish/v1.2/YOLTAH-v1.2-win-x64.zip` (76.075.500 bayt)
Eski yayın: `artifacts/publish/archive-v1.0/win-x64`

Otomatik test: kural 60, birim 1, entegrasyon 5. Başarısız yok. Toplam 66.

| Görev | Durum | Gerçek test kanıtı | Kalan sorun |
|---|---|---|---|
| Memur eş mükerrer aile gideri | PASS | `Same_route_spouse_is_not_paid_again_as_a_family_member`, `Personal_relocation_for_two_spouses_on_the_same_route_matches_the_half_distance_split` | 7898 aslı yok. Farklı güzergâh kesin değil |
| Güncel EXE | PASS | Dosya sürümü 1.2.0.0. PKCS ürün sürümü 10.0.15 | Commit damgası hâlâ 61564d1 |
| Ortak gider ekranı | PASS | `Ortak_fatura_limiti_asar_ve_ikinci_kayitta_engellenir` ve `docs/testing/screenshots/v1.2/05-sevk.png` | Ekrandan tıklayarak fatura girilmedi |
| e-Yolluk sınırı | PASS | Hakkında metni ve `docs/legal/E_YOLLUK_WORKFLOW.md` | Yazının Adalet uygulaması teyit edilmedi |
| 4/B geçici görev | FAIL | Motor yine kesin tutar üretmiyor | Sözleşme alanları forma konmadı |
| KGM cetveli | BLOCKED | İndirme yapılmadı | 81 il matrisi yok |
| 5275 | BLOCKED | Bu turda metin taranmadı | Mali kural açılmadı |
| Arayüz kabulü | PASS | 12 PNG, `docs/testing/screenshots/v1.2/ui-log.txt` | 1366 ve DPI ayrı ölçülmedi. Hesap kaydı ekrandan tamamlanmadı |
| WPF bellek ve açılış | FAIL | İlk pencere 18,2 sn; sonraki açılış 1,7 sn; küme 172 MB | 3 sn soğuk hedefi tutmadı. 30 dk ve 100 geçiş yok |
| 100.000 kayıt arama | PASS | 10.000 personelde p95 4,2 ms. Servis katmanı | WPF ızgarası üzerinden değil |
| Karşılaştırma aracı | NOT TESTED | Şablon duruyor | Satır satır karşılaştırma ekranı yok |
| Resmî form 27/28/29 | BLOCKED | Güncel şablon indirilmedi | PDF hâlâ hesap dökümü |

Kurum örneğiyle tahakkuk doğrulaması yapılmadı. Uygulama resmî tahakkuka hazır değildir.
