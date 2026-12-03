# Kullanım

1. İlk ekranda yönetici adını, görünen adı ve parolayı yazın. Kurum adı isteğe bağlıdır ve sonra Ayarlar’dan değişir.
2. Personel ekranında sicil, derece ve ek gösterge girin. T.C. kimlik numarası istenmez. Örnek yükle düğmesi kurmaca kişileri ekler; soyadında “Örnek” yazar.
3. Excel şablonundaki sütun adlarını eşleyip önizleyin. Hatalı satır kayda girmez. Aynı sicil ikinci kez yazılmaz.
4. Geçici görevde personel, il, ilçe, hareket ve dönüş saatini girin. Mahalli doğrulanmadıysa sonuç önizlemedir. Hesapla düğmesi ve alan değişince kısa bir gecikmeyle döküm yenilenir.
5. Konaklama satırında fatura tutarı ile tavan ayrıdır. Fatura numarası yoksa veya konaklama ücretsizse ödenecek tutar sıfırlanır.
6. İşlemi tamamla, kontrol engeli yoksa kaydı kesinleştirir. Bu düğme harcama yetkilisi imzası değildir.
7. Sürekli görevde kilometreyi cetvelden bulun veya elle yazın. Cetvel boşsa tahmin konmaz. Aynı yere atanan memur eş bu hesapta 10 kat olarak yazılmaz; mesafe yarımı eşin kendi kaydında işaretlenir. Güzergâh belirsizse kesin tutar çıkmaz.
8. Sevk ekranında birden fazla personel seçilir. Ortak faturada kişi payını yazın. Paylar fatura toplamına eşit olmalıdır. Eşit bölüşüm taslak kalır. Hükümlü kimliği sorulmaz.
9. Avans mahsup, bağlı kesin hesabın tutarına göre ödeme veya iade yazar. Vadesi geçen satır uyarıdır; hak silinmez.
10. PDF ve Excel, geçmiş ekranından alınır. Belgede taslak olduğu ve Örnek 27/28/29 olmadığı yazar.
11. Yedek almadan tarife JSON’u içe aktarılmaz. Yeni tarife doğrulanana kadar kesin hesaba girmez.

Dar pencerede geçici görev sayfası yatay kayar. 1024 piksel genişlikte menü ve form birlikte sığmazsa kaydırma çubuğu kullanılır.

Dağıtım klasörünün tamamı birlikte taşınır. `Yoltah.exe` tek başına yeterli değildir. Yanındaki çalışma zamanı ve bağımlılık dosyaları da aynı klasörde kalmalıdır. Office veya ayrı bir .NET kurulumu gerekmez. İki pencere aynı veri tabanını açmaz. Uygulama e-Yolluk, HYS, BKMYS veya UYAP yerine geçmez ve bu sistemlere bağlanmaz.
