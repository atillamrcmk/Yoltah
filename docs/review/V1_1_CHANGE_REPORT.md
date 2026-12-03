# V1.1 değişiklik raporu

Sürüm dizesi `1.1.0`. `v1.0.0` etiketi duruyor. Bu turdaki değişiklikler henüz commit edilmedi.

## Düzeltilen

Düzeltme taslağı konaklama, yol ve diğer gider, personel anlık görüntüsü, görev alanları, önceki gün teyidi ve sonuç JSON’unu taşır. Yeni hesap `SupersedesId` ile eskiye bağlanır ve taslak kalır. Avans tablosuna ikinci satır yazılmaz. Belge yolu yeni taslağa bağlanır. Aynı girdilerle `RecalculateDraftAsync` önceki toplamı kuruş olarak tekrar üretir. Entegrasyon testi `Duzeltme_taslagi_konaklama_ve_yol_giderini_tasir` bunu 56.667 + 10.000 + 2.500 kuruş üzerinden kontrol eder. Test, düzeltmeden önce v1.0 ikilisinde çalıştırılmadı. İddia, v1.0 kodunun bu satırları kopyalamadığı ve yeni testin güncel kodda geçtiğidir.

4/B sürekli görev, şu şartların hepsi işaretliyse 5. derece gündeliği kullanır: kısmi zamanlı değil, idare 6245’e tabi, kanun veya sözleşme zaten sürekli görev yolluğu vermiyor, atama 1 Ocak 2026 ile 31 Aralık 2027 arasında, harici güvenlik değil. 2026 cetvelinde bu gündelik 850 TL’dir. Kişinin kendi ek göstergesi kullanılmaz. Eksik işarette önizleme durur, tutar sıfırlanmaz, kesin toplam boş kalır. Geçici 4/B hâlâ kesin değildir.

Aynı yerden aynı yere atanan memur eş, birinci kayıtta 10 kat aile kaleminde kalır. İkinci mesafe yazılmaz. (c) yarısı, eşin kendi kaydındaki işaretle hesaplanır. Güzergâh belirsizse veya eşler farklı yere atanırsa kesin toplam boştur.

Ortak fatura, kişi tutarları fatura toplamına eşitse dağıtılır. Eşit bölüşüm istenirse kuruş artığı toplamı büyütmez ve sonuç kesinleşmez. Aynı fatura numarası veya aynı gün hem ortak hem bireysel konaklama engel üretir. Sevk ekranında bu faturayı girecek form henüz yoktur.

Personel araması geçici ve sürekli görev ekranındadır. 300 ms gecikme vardır. Aynı veri tabanını açan ikinci pencere kapanır.

Excel okuma 8 MB ve 5.000 satırla sınırlıdır. Formül hücresi, bilimsel gösterim ve sayı türündeki sicil reddedilir. Dışa aktarılan metin `=`, `+`, `-`, `@` ile başlıyorsa kesme işareti alır. Sistem klasörüne yazılmaz. Bozuk dosya okunamazsa içe aktarma kayıt yazmadan Türkçe hataya döner.

`System.Security.Cryptography.Pkcs` 10.0.13’e sabitlendi. `dotnet list package --vulnerable --include-transitive` çözümde açık paket bildirmedi. NU1901–NU1904 gizlenmedi.

Karşılaştırma şablonu `samples/Mutemetlik_Karsilastirma_Sablonu.xlsx`. Örnek satır sentetiktir. Gerçek mutemetlik hesabı yoktur.

## Test

PKCS 10.0.13 sonrası son tur: kural motoru 57, birim 1, entegrasyon 4. Başarısız test yok. Toplam 62. Şablon testi bu tura dâhildir.

## Bu turda yapılmayan

FlaUI ile ekran dolaşması ve `docs/testing/screenshots/` görüntüleri yok. WPF bellek, soğuk başlangıç ve 100.000 satır ölçümü yok. 4 GB makine testi yok. KGM Excel’i indirilmedi. Örnek 27, 28 ve 29 güncel form diye işaretlenmedi. 5275 madde taraması yapılmadı. Yayın klasörü bu turda yeniden üretilmedi. Kurum doğrulaması olmadığı için resmî kullanıma hazır denemez.
