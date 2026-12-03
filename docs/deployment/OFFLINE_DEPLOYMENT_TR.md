# Kurulum

Paket kendi çalışma zamanını taşır. Hedef makinede .NET Runtime, Office, Python veya yönetici hakkı gerekmez. Ağ kapalıyken açılır.

```powershell
dotnet publish src/Yoltah.Desktop/Yoltah.Desktop.csproj `
  -c Release -r win-x64 --self-contained true `
  -p:PublishReadyToRun=false `
  -o artifacts/publish/win-x64
```

Çıktı klasöründe `Yoltah.exe` vardır. Kullanıcı verisi program klasöründe değildir. Güncelleme `yoltah.db` dosyasını silmez. Taşınabilir kip için exe yanına boş `portable.flag` koyun ve `data` klasörünün yazılabilir olduğundan emin olun.

İlk açılış veri tabanını oluşturur. Dosya bozuksa yeni boş taban açılmaz; mesaj yedekten dönüşü söyler.

Yedek, Ayarlar ekranındadır. Geri yüklemeden önce çalışan verinin yedeği alınır. Parolalı paket başlığı `YLTB` olur.
