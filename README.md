# YOLTAH

Yolluk ve harcırah hesaplama için yerel Windows masaüstü uygulaması. Ceza infaz kurumu mutemetlik ve personel birimlerinin işini kolaylaştırmak üzere yazılmıştır. Adalet Bakanlığı veya Ceza ve Tevkifevleri Genel Müdürlüğü ürünü değildir. Kesinleşen kayıt, harcama yetkilisinin imzası veya muhasebe sistemindeki ödeme emri yerine geçmez.

## Çalıştırma

Geliştirme makinesinde:

```powershell
dotnet run --project src/Yoltah.Desktop/Yoltah.Desktop.csproj
```

Kurum bilgisayarında ayrı .NET Runtime kurulmadan:

`artifacts/publish/win-x64/Yoltah.exe`

İlk açılışta yönetici oluşturulur. Varsayılan parola yoktur. Parola en az 10 karakter olmalı, harf ve rakam içermelidir.

Veri tabanı `%LOCALAPPDATA%\YOLTAH\yoltah.db` dosyasındadır. Program klasörünün yanına `portable.flag` koyulursa ve `data` klasörü yazılabilirse veri orada tutulur.

## Derleme

.NET SDK 10.0.404 ve Windows x64 gerekir. Ayrıntı `docs/deployment/OFFLINE_DEPLOYMENT_TR.md` içindedir.

```powershell
dotnet test YOLTAH.slnx
dotnet publish src/Yoltah.Desktop/Yoltah.Desktop.csproj -c Release -r win-x64 --self-contained true -o artifacts/publish/win-x64
```

## Sınır

Doğrulanmamış personel statüsü, jandarma tutarı ve memur eşin sürekli görev formülü kesin ödeme üretmez. Resmî Örnek 27, 28 ve 29 formlarının boş nüshası elde edilemediği için PDF hesap dökümü taslaktır.
