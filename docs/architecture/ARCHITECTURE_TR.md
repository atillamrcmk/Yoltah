# Mimari

```mermaid
flowchart LR
    Desktop[Yoltah.Desktop WPF] --> App[Yoltah.Application]
    Desktop --> Infra[Yoltah.Infrastructure]
    Infra --> App
    Infra --> Motor[Yoltah.RuleEngine]
    Infra --> Rapor[Yoltah.Reporting]
    App --> Motor
    App --> Domain[Yoltah.Domain]
    Motor --> Domain
    Rapor --> Domain
    Infra --> Db[(SQLite)]
```

Domain para, tarife, görev girdisi ve hesap sonucunu tutar. RuleEngine aynı girdi ve aynı tarife ile aynı kuruşu üretir; arayüz ve veri tabanı tanımaz. Application sözleşme ve DTO katmanıdır. Infrastructure EF Core, yetki, denetim kaydı, Excel ve yedektir. Reporting PDFsharp ile A4 taslak döküm basar. Desktop MVVM ile bu hizmeti çağırır. Hesap formülü pencerede yoktur.

```mermaid
flowchart TD
    A[Görev ve personel anlık görüntüsü] --> B[Tarife günü]
    B --> C[Madde 39 dilimi]
    C --> D[Madde 42 katsayısı]
    D --> E[Konaklama tavanı]
    E --> F[Avans mahsubu]
    F --> G{Doğrulama}
    G -->|Verified ve engel yok| H[Kesinleşebilir]
    G -->|Diğer| I[Önizleme, toplam boş]
```

Kesinleşmiş hesap satırında durumdan iptale geçiş dışında alan değişmez. Personel pasif olunca eski hesap durur. Hesap, o andaki personel görüntüsünü JSON olarak saklar.
