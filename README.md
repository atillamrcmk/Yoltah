# YOLTAH


Yolluk ve harcırah hesaplama için çevrimdışı çalışan Windows masaüstü uygulaması. Ceza infaz kurumlarının mutemetlik ve personel birimlerinin işini kolaylaştırmak üzere yazılmıştır.

> **Resmî yazılım değildir.** Adalet Bakanlığı veya Ceza ve Tevkifevleri Genel Müdürlüğü ürünü değildir; e-Yolluk, HYS, BKMYS veya UYAP yerine geçmez. Kesinleşen kayıt, harcama yetkilisinin imzası veya ödeme emri sayılmaz.

![Sevk ve nakil: toplu yolluk bildirimi](docs/images/toplu-bildirim.png)

## Neler yapar

- **Geçici görev:** 6245 sayılı Kanun m. 39'a göre 1/3, 2/3 veya tam gündelik; m. 42 süre sınırı ve belgeli konaklama tavanı.
- **Sürekli görev:** Yol, yevmiye, aile ve yer değiştirme giderleri.
- **Sevk ve nakil:** Birden fazla personel için toplu hesap, ortak gider, yakıt ve mutabakat dökümü.
- **Tarife seçimi:** 2026 H Cetvelinden derece ve ek göstergeye göre gündelik.
- **Takip:** Personel, avans ve mahsup, hesaplama geçmişi.
- **Çıktı:** PDF ve Excel taslak dökümleri.
- **Güvenlik:** Yerel SQLite veri tabanı, kullanıcı rolleri, işlem kaydı, yedekleme ve geri yükleme.

Dayanağı doğrulanmamış bir hesap kesinleştirilemez; eksik bilgi sıfır tutar olarak gösterilmez.

## Ekran görüntüleri

Görüntülerdeki kişi ve kurum adları örnektir.

| Genel bakış | Geçici görev yolluğu |
|---|---|
| ![Genel bakış](docs/images/genel-bakis.png) | ![Geçici görev yolluğu](docs/images/gecici-gorev.png) |
| **Sevk gideri dökümü** | **Mevzuat ve tarifeler** |
| ![Sevk gideri dökümü](docs/images/sevk-gideri.png) | ![Mevzuat ve tarifeler](docs/images/mevzuat-tarifeler.png) |

## Başlangıç

Windows x64 ve [.NET SDK 10.0.404](https://dotnet.microsoft.com/download/dotnet/10.0) veya aynı ana sürümün daha yenisi gerekir.

```powershell
git clone https://github.com/atillamrcmk/Yoltah.git
cd Yoltah
dotnet run --project src/Yoltah.Desktop
```

Bu komut geliştirme kipini açar: veriler `%LOCALAPPDATA%\YOLTAH-Gelistirme` klasöründe tutulur ve giriş ekranında **Geliştirici girişi** butonu görünür. Buton Release derlemesine girmez.

Asıl veri klasörüyle çalıştırmak için:

```powershell
dotnet run --project src/Yoltah.Desktop --launch-profile "Asil veri"
```

İlk açılışta yönetici hesabı oluşturulur, varsayılan parola yoktur. Parola en az 10 karakter olmalı, harf ve rakam içermelidir.

## Testler

```powershell
dotnet test tests/Yoltah.RuleEngineTests
dotnet test tests/Yoltah.UnitTests
dotnet test tests/Yoltah.IntegrationTests
```

## Kurulum paketi

```powershell
dotnet publish src/Yoltah.Desktop/Yoltah.Desktop.csproj -c Release -r win-x64 --self-contained true -p:PublishReadyToRun=false -o artifacts/publish/win-x64
```

Çıkan klasör, .NET veya Office kurulu olmayan ve ağa bağlı olmayan bilgisayarda da çalışır. Veri tabanı `%LOCALAPPDATA%\YOLTAH\yoltah.db` dosyasındadır. Taşınabilir kullanım için `Yoltah.exe` yanına boş bir `portable.flag` dosyası koyun. Ayrıntılar: [çevrimdışı kurulum](docs/deployment/OFFLINE_DEPLOYMENT_TR.md).

## Proje yapısı

| Klasör | Görev |
|---|---|
| `src/Yoltah.Domain` | Para, tarife, görev girdisi ve hesap sonucu modelleri |
| `src/Yoltah.RuleEngine` | Arayüz ve veri tabanından bağımsız hesap kuralları |
| `src/Yoltah.Application` | Servis sözleşmeleri |
| `src/Yoltah.Infrastructure` | SQLite, yetki, işlem kaydı, Excel ve yedek |
| `src/Yoltah.Reporting` | PDF dökümleri |
| `src/Yoltah.Desktop` | WPF arayüzü |
| `tests` | Kural, birim, entegrasyon, performans ve arayüz denemeleri |

## Bilinen sınırlar

- Hesaplar kurumların gerçek tahakkuklarıyla karşılaştırılmadı. Yeni sevk gideri ve toplu bildirim hesapları yalnız taslak üretir.
- 4/B geçici görev, sözleşme hükmü doğrulanmadan kesin tutar üretmez. Uzman erbaş dışındaki jandarma personeli için tutar hesaplanmaz.
- Yakıt ve personel giderinin devlet sevki ile özel sevk arasında paylaşımının hukuki dayanağı doğrulanmadı.
- Resmî Örnek 27, 28 ve 29 formları üretilmez.
- Mesafe elle girilir.

## Belgeler

- [Kullanım kılavuzu](docs/user-guide/USER_GUIDE_TR.md)
- [Mimari](docs/architecture/ARCHITECTURE_TR.md)
- [Kural kataloğu](docs/legal/RULE_CATALOG.md) ve [doğrulanmamış kurallar](docs/legal/UNVERIFIED_RULES.md)
- [V1.5 değişiklikleri](docs/review/V1_5_CHANGE_REPORT.md) ve [yayın hazırlığı](docs/review/RELEASE_READINESS.md)
- [Üçüncü taraf bildirimleri](THIRD_PARTY_NOTICES.md)
