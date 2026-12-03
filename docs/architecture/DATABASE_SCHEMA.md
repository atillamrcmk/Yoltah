# Veri şeması

SQLite dosyası `yoltah.db`. WAL açık, yabancı anahtar açık, meşgul bekleme 5 saniyedir. Para alanları kuruş `INTEGER` tutulur. Kilometre metin dönüşümüyle saklanır.

| Tablo | İş |
|---|---|
| Institutions | Kurum adı |
| Personnel, PersonnelChanges | Personel ve alan geçmişi. Sicil tekil |
| Users | PBKDF2-SHA256 parola |
| DutyAssignments, DutyParticipants | Görev ve personel anlık görüntüsü |
| AccommodationExpenses, ExpenseLines | Konaklama ve gider |
| PermanentAssignments | Sürekli görev |
| AllowanceCalculations | Sonuç JSON ve kuruş toplamı |
| AdvancePayments | Avans ve mahsup |
| TariffVersions, AllowanceTariffs | Tarife sürümü ve dilim |
| LegalRules | Kural kataloğu |
| DutyLocationDefinitions | Mahalli kaydı |
| DistanceRecords | Elle veya Excel mesafe |
| Provinces | 81 il adı |
| AuditLogs | Kim, ne zaman, hangi kayıt |
| BackupHistory | Yedek yolu ve SHA-256 |
| Documents | Üretilen dosya yolu |
| ApplicationSettings | Anahtar değer |

Silme kısıtlıdır. Kesin hesap yeni sürüm, iptal veya düzeltme taslağı ile değişir. Veri tabanı ağ klasöründe paylaşılmaz.
