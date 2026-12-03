# Kararlar

1. .NET 10 ve WPF. Electron, Blazor ve WebView yok.
2. Para `decimal` ve kuruş `long`. `float` yok.
3. Tarife veritabanında. 2026 dilimleri tohumdur, formülün içine gömülü değildir.
4. Doğrulanmayan statü toplam üretmez.
5. Resmî form boş nüshası olmadığı için PDF “taslak döküm” diye işaretlenir.
6. Yedek `BackupDatabase` API’si ile alınır. İsteğe bağlı AES-GCM. Düz dosya kopyası değildir.
7. Parola PBKDF2-SHA256, 210.000 tur. Varsayılan yönetici yoktur.
8. Kırpma ve Native AOT uygulanmadı. WPF ile doğrulanmadı.
9. ReadyToRun bu sürümde açılmadı. Açılış ölçümü yapılmadan paket şişirilmedi.
10. Yerel dosyaya erişen kişiye karşı değiştirilemez kayıt vaadi yoktur. Denetim kaydı uygulama içindir.

## İşletim sistemi

Microsoft’un .NET 10 destek listesi Windows 11 24H2 ve sonrası ile Windows 10’un belirli LTSC/Enterprise sürümlerini kapsar. Tüketici Windows 10’un destek dışı sürümlerinde ve Windows 8.1 veya 7’de çalışacağı varsayılmamıştır. WPF hedefi `net10.0-windows` güncel bir Windows 10/11 derlemesi ister. Bu deponun derlendiği makine Windows 11 Pro 10.0.26300’dür.
