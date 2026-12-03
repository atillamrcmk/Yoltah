# Performans

Ölçüm: 3 Aralık 2026. Araç: `Stopwatch`, ısınma sonrası. BenchmarkDotNet paketi projede durur; bu tablodaki sayılar onun koşusundan değildir.

## Donanım

Bu makine referans kurum bilgisayarı değildir.

- İşlemci: 11. nesil Intel Core i7-11800H, 8 çekirdek, 16 mantıksal işlemci, 2,30 GHz
- Bellek: 16 GB (süreç 16125 MB gördü)
- Disk: ölçüm geçici klasörde
- Sistem: Windows 11 Pro 10.0.26300, 64 bit
- Çalışma: Release, self-contained değil

4 GB RAM, dört mantıksal işlemci ve 1366×768 ekran bu turda yoktur. Aşağıdaki süreler o profile taşınamaz.

## Sonuç

| İşlem | Ölçüm | Hedef | Durum |
|---|---:|---:|---|
| Tek personel hesap motoru, 200 örnek | ortalama 0,011 ms, p95 0,024 ms | 10 ms altı | Bu makinede geçti |
| 1.000 hesap motoru | 9,8 ms | 1 saniye altı | Bu makinede geçti |
| 1.000 personel kayıt (uygulama hizmeti, tek tek) | 1.537,6 ms | Excel aktarımı için 5 saniye civarı | Excel değil; kayıt yolu bu makinede hızlı |
| 1.000 personel içinde sicil araması, 20 örnek | ortalama 1,2 ms, p95 1,5 ms | 10.000 kayıtta 300 ms | 10.000 kayıt yüklenmedi |
| Süreç çalışma kümesi, kayıt ve bir sayfa sorgudan sonra | 99 MB | Boşta 150 MB, kullanımda 250 MB | Konsol süreci. WPF boşta bellek ölçülmedi |
| Soğuk WPF açılışı | Ölçülmedi | 3 saniye civarı | Ölçülmedi |
| Modül geçişi | Ölçülmedi | 200 ms | Ölçülmedi |
| 1.000 satır Excel | Ölçülmedi | 5 saniye | Ölçülmedi |
| Tek sayfa PDF | Ölçülmedi | 2 saniye | Ölçülmedi |
| 10.000 personel, 50.000 görev, 100.000 hesap | Yüklenmedi | — | Bu turda yok |

Hesap örneği 2026 tarifesinde 8. derece, 1 Haziran 2026, 08.00–21.00, doğrulanmış mahalli dışı. Sonuç 566,67 TL. Motor bu tutarı vermezse ölçüm durur.
