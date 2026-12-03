# WPF performans

Makine: Windows NT 10.0.26300, 16 mantıksal işlemci, görünen bellek 16.125 MB. 4 GB kurum bilgisayarı değildir.

| Ölçüm | Değer | Hedef | Sonuç |
|---|---:|---:|---|
| İlk yayın sonrası ilk pencere | 18.201 ms | yaklaşık 3 sn | FAIL |
| Ardışık açılış, 100.000 hesaplı dosya | 1.685 ms ve 1.768 ms | yaklaşık 3 sn | PASS |
| Giriş penceresi çalışma kümesi | 172 MB | tercihen 150 MB altı | FAIL |
| Ekran dolaşması sonrası küme | 235 MB | tercihen 250 MB altı | PASS |
| 10.000 personelde sicil araması p95 | 4,2 ms | 300 ms altı | PASS, servis katmanı |
| 100.000 hesap ekleme | 1,2 sn | — | Sentetik SQL. `artifacts/perf-v12` |

Arama `YoltahApp.SearchPersonnelAsync` ile 30 tekrar. WPF ızgarasının kendi süresi değildir.

Modül geçişine 700 ms bekletme konduğu için o günlükteki 700 ms civarı süreler geçiş gecikmesi sayılmadı. Dispatcher gecikmesi, 30 dakika ve 100 aç-kapa ölçülmedi.

Konsol hesap motorunun eski mikrosaniye süreleri bu tabloya konmadı.
