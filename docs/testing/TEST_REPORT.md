# Test raporu

Tarih: 3 Aralık 2026. Komut: `dotnet test` ilgili projelere.

| Proje | Sonuç |
|---|---|
| Yoltah.RuleEngineTests | 52 başarılı |
| Yoltah.UnitTests | 1 başarılı. Üç ayrı 1/3 yuvarlamanın toplamı, tek yuvarlamadan farklıdır. |
| Yoltah.IntegrationTests | 2 başarılı. Kurulum, zayıf parola reddi, denetçi yetkisi, 8. derece 08.00–21.00 hesabının 566,67 TL kalması, personel değişince snapshot’ın durması, kesin kaydın yeniden yazılamaması, 4/B toplamının boş kalması, Excel şablonu, PDF başlığı, parolalı yedek ve geri yükleme, bozuk dosyanın silinmemesi. |

Başarısız test silinmedi. PDF sayfa numarası ve yedek dosya kilidi ilk denemede kırıldı, kod düzeltildi, aynı testler yeniden geçti.

Hesap örnekleri kural kataloğundaki cetvel tutarlarına bağlıdır. Kurum mutemetliğinden alınmış gerçek fiş bu turda yoktur. Golden dosya klasörü sonraki karşılaştırma için testlerin kendisidir.
