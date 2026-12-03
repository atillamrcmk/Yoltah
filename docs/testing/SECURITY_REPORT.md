# Güvenlik taraması

1.2 yayın klasöründeki `System.Security.Cryptography.Pkcs.dll` ürün sürümü 10.0.15’tir. NuGet sabiti 10.0.13’tür. Etkilenen üst sınır 10.0.12 olduğu için 10.0.15 yama çizgisinin üstündedir. Uyarılar gizlenmedi.

Kaynakta `HttpClient` veya `https://` çağrısı yoktur. Çalışma zamanı telemetri eklenmedi.

# Güvenlik taraması

Tarih: 3 Aralık 2026. Komut: `dotnet list YOLTAH.slnx package --vulnerable --include-transitive`.

| Paket | Önceki | Bağımlılık | Uyarı | Düzeltme |
|---|---|---|---|---|
| System.Security.Cryptography.Pkcs | 8.0.1, sonra denenen 9.0.1 | PDFsharp 6.2.1 üzerinden transitifti, artık doğrudan sabit | GHSA-846f-f764-76mx yüksek, CVE-2026-84008. GHSA-2fmv-rv2c-59x7 orta | 10.0.13 |

9.0.1 her iki uyarıyı da taşıyordu. 10.0.13 sonrası çözüm taraması açık paket bildirmedi. NU1901, NU1902, NU1903 ve NU1904 gizlenmedi. Uygulama `SignedCms` çağırmaz. 1.2 yayın klasöründeki PKCS dosyasının ürün sürümü 10.0.15’tir. Eski v1.0 klasörü `artifacts/publish/archive-v1.0/win-x64` altına alındı.

Excel: 8 MB, 5.000 satır, formül hücresi reddi, sayı sicil reddi, bilimsel kilometre reddi, sistem klasörüne yazma reddi. Bozuk dosya mevcut kayıtları değiştirmez.

Parolalar önceki PBKDF2 düzenindedir. İkinci süreç aynı veri tabanı yolunda mutex ile kapanır. Bu, dosyayı başka bir programın açmasını engellemez.
