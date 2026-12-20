# V1.5 değişiklik notu

V1.4 paketi yerinde duruyor. V1.5, mevcut katmanların üzerine sevk gideri ve toplu yolluk hesabını ekler.

Yeni veya genişleyen hesaplar:

- Ham kilometre ve gündelikten REF-TRANSFER-002. Belge toplamı girdi değildir.
- Belge farkı, yakıt farkı ve dağıtım farkı ayrı alanlardır. 7,23 TL yuvarlama diye kapatılmaz.
- Etap tutarı katılımcı sayısına bölünür. Bu bölme, belgedeki 31.415,14 TL yakıt payını formül diye üretmez.
- Excel yevmiyesi tarifeden farklıysa tarife yerine geçmez.
- Sıfır HGS tutarı bölme hatası açmaz.
- Uzman erbaş, derece ve ek göstergeyle H Cetvelinden seçilir. Jandarma unvanı tek başına yetmez.
- 4/B geçici görev, sözleşme doğrulanmadan kesin tutar üretmez.
- Toplu bildirim taslağı PDF ve Excel yazar. Hatalı Excel hücresi sıfır olmaz.

Kesin tahakkuk bu kurallarda kapalıdır. Kurumun gerçek hesaplarıyla karşılaştırma yapılmadı.

Otomatik test, performans dışı: kural motoru 101, birim 1, entegrasyon 8. V1.4’teki 82 test bu kümenin içindedir.

Güvenlik açığı taramasında bildirilen paket yok.

Yayın: `artifacts/publish/v1.5/win-x64/Yoltah.exe`. Dosya sürümü 1.5.0.0. Bilgi sürümü `1.5.0+70f3d3794598356ee5a7a4435635a36112d7bef5`. Bu kimlik son kayıttır. V1.5 kaynak değişiklikleri henüz kayda geçmediği için bilgi sürümü çalışma kopyasını adlandırmaz. Kayıt istenmediği için oluşturulmadı.

ZIP: `artifacts/publish/v1.5/YOLTAH-v1.5-win-x64.zip`.
