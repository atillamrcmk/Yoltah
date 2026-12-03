# V1.2 arayüz denetimi

Kaynak: `docs/testing/screenshots/v1.2/` ve `src/Yoltah.Desktop` XAML dosyaları. Pencere 1280×720.

| Ekran | Sorun |
|---|---|
| Sol menü | 220 piksel alanda etiketler kesiliyor. Seçili sayfa belli değil. Grup yok. |
| Üst şerit | Sayfa adı yok. Kurum, kullanıcı ve tarife aynı satırda sıkışıyor. |
| Genel bakış | Beş kutu ve seyrek liste. Boş alanda sahte grafik yok; yerleşim dağınık. |
| Geçici görev | Üç sabit kolon. Gün ve kalem tabloları kısa. Sonuç paneli forma yapışıyor. Butonlar alta sabit, dar pencerede taşabilir. |
| Sürekli görev | Aile satırında silme yok. Alanlar tek sütunda uzun. Kesin olmayan tutar 0,00 TL görünebiliyor. |
| Sevk | Sol form ve üç tablo aynı anda. Ortak gider alanları etiketsiz. Kaydırma ile butonlar sıkışıyor. |
| Personel | Sağ form kayıyor. Etiketler var. Tablo başlığı soluk. |
| Geçmiş | Alt butonlar yatay dizili. İptal gerekçesinin etiketi yok. |
| Avans | Kutuların yalnız ipucu metni var. |
| Ayarlar | Kurum, kullanıcı ve parola alanları etiketsiz. |
| Tablolar | Seçili satır sistem rengiyle koyulaşıyor. Ortak hücre stili yok. |
| Girişler | Yükseklik 30 DIP. Odak çerçevesi zayıf. Açılır liste seçimi tema rengine bağlı. |
| Renk | Palet kuruma yakın ama kaynaklar sayfa sayfa tekrarlanmıyor; yine de hover ve seçim durumları eksik. |

Sabit `Height` kullanılan yerler: geçici görev tabloları 160 ve 180, sevk personel tablosu 140. Dış `ScrollViewer` içindeki tablolar sanallaştırmayı sınırlıyor. Negatif margin yok. `MinWidth` 960, geçici görev ızgarası 980 olduğu için yatay kaydırma çıkıyor.
