# Üçüncü taraf bildirimleri

| Paket | Sürüm | Kullanım | Lisans |
|---|---|---|---|
| Microsoft.EntityFrameworkCore.Sqlite | 10.0.15 | Yerel veri tabanı | MIT |
| Microsoft.EntityFrameworkCore.Design | 10.0.15 | Tasarım zamanı | MIT |
| Microsoft.Extensions.DependencyInjection | 10.0.15 | Derleme uyumu | MIT |
| ClosedXML | 0.105.0 | Excel | MIT |
| PDFsharp | 6.2.1 | PDF | MIT |
| CommunityToolkit.Mvvm | 8.4.0 | MVVM | MIT |
| xunit | 2.9.3 | Test | Apache-2.0 |
| BenchmarkDotNet | 0.15.2 | Ölçüm projesi; bu rapordaki sayılar Stopwatch ile alındı | MIT |
| Noto Sans Regular, latin-ext | fontsource 5.2.8 | PDF gömülü yazı tipi | OFL |

PDFsharp 6.2.1, `System.Security.Cryptography.Pkcs` 8.0.1 sürümünü getirir. `dotnet` bu pakette GHSA-2fmv-rv2c-59x7 ve GHSA-846f-f764-76mx uyarılarını verdi. Uygulama bu PKCS API’sini çağırmaz. PDF üretimi için paket duruyor. Daha yeni bir PDFsharp sürümü uyarıyı kapatırsa ayrıca denenmelidir.

Yazı tipi `assets/fonts/NotoSans-Regular.ttf` dosyasındadır. Kalın kesim indirilmedi; PDF başlıkları aynı aileyle basılır.
