using System.Security.Cryptography;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Yoltah.Domain;
using Yoltah.RuleEngine;

namespace Yoltah.Infrastructure.Data;

public sealed class InstitutionRow
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string UnitName { get; set; } = "";
    public string Province { get; set; } = "";
    public string District { get; set; } = "";
}

public sealed class PersonnelRow
{
    public long Id { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string RegistryNumber { get; set; } = "";
    public string Title { get; set; } = "";
    public EmploymentStatute Statute { get; set; }
    public bool IsExternalSecurity { get; set; }
    public string DepartmentName { get; set; } = "";
    public int KadroDerecesi { get; set; }
    public int AylikDerecesi { get; set; }
    public int Kademe { get; set; }
    public int EkGosterge { get; set; }
    public string GorevYeri { get; set; } = "";
    public string MemuriyetMahalli { get; set; } = "";
    public DateOnly? StartDate { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsSample { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<PersonnelChangeRow> Changes { get; set; } = [];
}

public sealed class PersonnelChangeRow
{
    public long Id { get; set; }
    public long PersonnelId { get; set; }
    public DateTime At { get; set; }
    public string Field { get; set; } = "";
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public PersonnelRow? Personnel { get; set; }
}

public sealed class UserRow
{
    public long Id { get; set; }
    public string Username { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string PasswordSalt { get; set; } = "";
    public int Iterations { get; set; }
    public AppRole Role { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class DutyRow
{
    public long Id { get; set; }
    public string Number { get; set; } = "";
    public DutyModule Module { get; set; }
    public TemporaryMissionKind Kind { get; set; }
    public DateOnly AssignmentDate { get; set; }
    public string Reason { get; set; } = "";
    public string Origin { get; set; } = "";
    public string Province { get; set; } = "";
    public string District { get; set; } = "";
    public string Place { get; set; } = "";
    public bool? InsideMahalli { get; set; }
    public bool MahalliVerified { get; set; }
    public DateTime Departure { get; set; }
    public DateTime ReturnAt { get; set; }
    public bool OfficialVehicle { get; set; }
    public int PriorDays { get; set; }
    public bool PriorConfirmed { get; set; }
    public string WorkKey { get; set; } = "";
    public string? Notes { get; set; }
    public InspectionScope Inspection { get; set; }
    public CalculationState State { get; set; }
    public long CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<ParticipantRow> Participants { get; set; } = [];
}

public sealed class ParticipantRow
{
    public long Id { get; set; }
    public long DutyId { get; set; }
    public long PersonnelId { get; set; }
    public string SnapshotJson { get; set; } = "";
    public long AdvanceKurus { get; set; }
    public DutyRow? Duty { get; set; }
    public PersonnelRow? Personnel { get; set; }
    public List<StayRow> Stays { get; set; } = [];
    public List<SpendRow> Spends { get; set; } = [];
    public List<CalculationRow> Calculations { get; set; } = [];
}

public sealed class StayRow
{
    public long Id { get; set; }
    public long ParticipantId { get; set; }
    public DateOnly Date { get; set; }
    public long InvoiceKurus { get; set; }
    public string? InvoiceNumber { get; set; }
    public bool FreeOrInstitutionPaid { get; set; }
    public long CapKurus { get; set; }
    public long PayableKurus { get; set; }
    public ParticipantRow? Participant { get; set; }
}

public sealed class SpendRow
{
    public long Id { get; set; }
    public long ParticipantId { get; set; }
    public bool IsTransport { get; set; }
    public string Description { get; set; } = "";
    public long AmountKurus { get; set; }
    public TransportKind Kind { get; set; }
    public bool PersonalVehicle { get; set; }
    public string? Explanation { get; set; }
    public ParticipantRow? Participant { get; set; }
}

public sealed class PermanentRow
{
    public long Id { get; set; }
    public long PersonnelId { get; set; }
    public string SnapshotJson { get; set; } = "";
    public string OldPlace { get; set; } = "";
    public string NewPlace { get; set; } = "";
    public DateOnly AssignmentDate { get; set; }
    public string Approval { get; set; } = "";
    public string OldMahalli { get; set; } = "";
    public string NewMahalli { get; set; } = "";
    public DateTime TravelStart { get; set; }
    public DateTime TravelEnd { get; set; }
    public decimal DistanceKilometers { get; set; }
    public string? DistanceSource { get; set; }
    public long TransportKurus { get; set; }
    public long AdvanceKurus { get; set; }
    public string FamilyJson { get; set; } = "[]";
    public string LinkedSpouseRegistry { get; set; } = "";
    public CalculationState State { get; set; }
    public long CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public PersonnelRow? Personnel { get; set; }
    public List<CalculationRow> Calculations { get; set; } = [];
}

public sealed class CalculationRow
{
    public long Id { get; set; }
    public long? ParticipantId { get; set; }
    public long? PermanentId { get; set; }
    public long? SupersedesId { get; set; }
    public int Version { get; set; } = 1;
    public DateTime CalculatedAt { get; set; }
    public string TariffVersion { get; set; } = "";
    public string RuleSetVersion { get; set; } = "";
    public VerificationStatus Verification { get; set; }
    public bool IsDefinitive { get; set; }
    public CalculationState State { get; set; }
    public long? TotalKurus { get; set; }
    public long AdvanceKurus { get; set; }
    public long? PayableKurus { get; set; }
    public long? RefundKurus { get; set; }
    public string ResultJson { get; set; } = "";
    public ParticipantRow? Participant { get; set; }
    public PermanentRow? Permanent { get; set; }
}

public sealed class AdvanceRow
{
    public long Id { get; set; }
    public string Number { get; set; } = "";
    public long PersonnelId { get; set; }
    public long? CalculationId { get; set; }
    public DateOnly AdvanceDate { get; set; }
    public long AmountKurus { get; set; }
    public long? CalculationKurus { get; set; }
    public DateOnly? SettlementDate { get; set; }
    public long? PayableKurus { get; set; }
    public long? RefundKurus { get; set; }
    public string? Notes { get; set; }
    public AdvanceState State { get; set; }
    public DateOnly? DueDate { get; set; }
    public PersonnelRow? Personnel { get; set; }
}

public sealed class TariffVersionRow
{
    public long Id { get; set; }
    public int Year { get; set; }
    public string Version { get; set; } = "";
    public DateOnly ValidFrom { get; set; }
    public DateOnly? ValidTo { get; set; }
    public VerificationStatus Verification { get; set; }
    public string Source { get; set; } = "";
    public List<TariffBandRow> Bands { get; set; } = [];
}

public sealed class TariffBandRow
{
    public long Id { get; set; }
    public long TariffVersionId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public int? MinEkInclusive { get; set; }
    public int? MaxEkExclusive { get; set; }
    public int? MinDerece { get; set; }
    public int? MaxDerece { get; set; }
    public long DailyKurus { get; set; }
    public int Priority { get; set; }
    public bool IsInspectorBase { get; set; }
    public TariffVersionRow? Tariff { get; set; }
}

public sealed class LegalRuleRow
{
    public long Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Article { get; set; } = "";
    public string Formula { get; set; } = "";
    public string Scope { get; set; } = "";
    public VerificationStatus Status { get; set; }
}

public sealed class LocationRow
{
    public long Id { get; set; }
    public string Province { get; set; } = "";
    public string District { get; set; } = "";
    public string Settlement { get; set; } = "";
    public string Classification { get; set; } = "";
    public DateOnly? VerifiedOn { get; set; }
    public string? Notes { get; set; }
    public string? SourceDocument { get; set; }
    public DateOnly? ValidFrom { get; set; }
    public DateOnly? ValidTo { get; set; }
}

public sealed class DistanceRow
{
    public long Id { get; set; }
    public string FromProvince { get; set; } = "";
    public string FromDistrict { get; set; } = "";
    public string ToProvince { get; set; } = "";
    public string ToDistrict { get; set; } = "";
    public decimal Kilometers { get; set; }
    public string Source { get; set; } = "";
    public DateOnly UpdatedOn { get; set; }
}

public sealed class ProvinceRow
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public sealed class AuditRow
{
    public long Id { get; set; }
    public long? UserId { get; set; }
    public string Username { get; set; } = "";
    public DateTime At { get; set; }
    public string Action { get; set; } = "";
    public string EntityName { get; set; } = "";
    public string EntityId { get; set; } = "";
    public string? Detail { get; set; }
    public string? TariffVersion { get; set; }
    public string? CalculationVersion { get; set; }
}

public sealed class BackupRow
{
    public long Id { get; set; }
    public DateTime At { get; set; }
    public string Path { get; set; } = "";
    public string Kind { get; set; } = "";
    public long SizeBytes { get; set; }
    public string Sha256 { get; set; } = "";
    public bool Succeeded { get; set; }
    public string? Message { get; set; }
}

public sealed class SettingRow
{
    public string Key { get; set; } = "";
    public string Value { get; set; } = "";
}

public sealed class DocumentRow
{
    public long Id { get; set; }
    public long? CalculationId { get; set; }
    public string Kind { get; set; } = "";
    public string Path { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public bool IsDraft { get; set; } = true;
}

public sealed class SqlitePragmas : DbConnectionInterceptor
{
    public override void ConnectionOpened(System.Data.Common.DbConnection connection, ConnectionEndEventData eventData)
    {
        using var cmd = connection.CreateCommand();
        cmd.CommandText = "PRAGMA foreign_keys=ON; PRAGMA busy_timeout=5000; PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL;";
        cmd.ExecuteNonQuery();
    }
}

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<InstitutionRow> Institutions => Set<InstitutionRow>();
    public DbSet<PersonnelRow> Personnel => Set<PersonnelRow>();
    public DbSet<PersonnelChangeRow> PersonnelChanges => Set<PersonnelChangeRow>();
    public DbSet<UserRow> Users => Set<UserRow>();
    public DbSet<DutyRow> Duties => Set<DutyRow>();
    public DbSet<ParticipantRow> Participants => Set<ParticipantRow>();
    public DbSet<StayRow> Stays => Set<StayRow>();
    public DbSet<SpendRow> Spends => Set<SpendRow>();
    public DbSet<PermanentRow> Permanents => Set<PermanentRow>();
    public DbSet<CalculationRow> Calculations => Set<CalculationRow>();
    public DbSet<AdvanceRow> Advances => Set<AdvanceRow>();
    public DbSet<TariffVersionRow> TariffVersions => Set<TariffVersionRow>();
    public DbSet<TariffBandRow> TariffBands => Set<TariffBandRow>();
    public DbSet<LegalRuleRow> LegalRules => Set<LegalRuleRow>();
    public DbSet<LocationRow> Locations => Set<LocationRow>();
    public DbSet<DistanceRow> Distances => Set<DistanceRow>();
    public DbSet<ProvinceRow> Provinces => Set<ProvinceRow>();
    public DbSet<AuditRow> Audits => Set<AuditRow>();
    public DbSet<BackupRow> Backups => Set<BackupRow>();
    public DbSet<SettingRow> Settings => Set<SettingRow>();
    public DbSet<DocumentRow> Documents => Set<DocumentRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InstitutionRow>().ToTable("Institutions");
        modelBuilder.Entity<PersonnelRow>().ToTable("Personnel").HasIndex(x => x.RegistryNumber).IsUnique();
        modelBuilder.Entity<PersonnelRow>().HasIndex(x => x.LastName);
        modelBuilder.Entity<PersonnelChangeRow>().ToTable("PersonnelChanges").HasIndex(x => x.PersonnelId);
        modelBuilder.Entity<PersonnelChangeRow>().HasOne(x => x.Personnel).WithMany(x => x.Changes).HasForeignKey(x => x.PersonnelId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<UserRow>().ToTable("Users").HasIndex(x => x.Username).IsUnique();
        modelBuilder.Entity<DutyRow>().ToTable("DutyAssignments").HasIndex(x => x.Departure);
        modelBuilder.Entity<DutyRow>().HasIndex(x => x.WorkKey);
        modelBuilder.Entity<ParticipantRow>().ToTable("DutyParticipants").HasIndex(x => new { x.DutyId, x.PersonnelId }).IsUnique();
        modelBuilder.Entity<ParticipantRow>().HasOne(x => x.Duty).WithMany(x => x.Participants).HasForeignKey(x => x.DutyId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ParticipantRow>().HasOne(x => x.Personnel).WithMany().HasForeignKey(x => x.PersonnelId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<StayRow>().ToTable("AccommodationExpenses").HasOne(x => x.Participant).WithMany(x => x.Stays).HasForeignKey(x => x.ParticipantId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<SpendRow>().ToTable("ExpenseLines").HasOne(x => x.Participant).WithMany(x => x.Spends).HasForeignKey(x => x.ParticipantId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<PermanentRow>().ToTable("PermanentAssignments").HasOne(x => x.Personnel).WithMany().HasForeignKey(x => x.PersonnelId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CalculationRow>().ToTable("AllowanceCalculations").HasIndex(x => x.CalculatedAt);
        modelBuilder.Entity<CalculationRow>().HasOne(x => x.Participant).WithMany(x => x.Calculations).HasForeignKey(x => x.ParticipantId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CalculationRow>().HasOne(x => x.Permanent).WithMany(x => x.Calculations).HasForeignKey(x => x.PermanentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<AdvanceRow>().ToTable("AdvancePayments").HasIndex(x => x.State);
        modelBuilder.Entity<AdvanceRow>().HasOne(x => x.Personnel).WithMany().HasForeignKey(x => x.PersonnelId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<TariffVersionRow>().ToTable("TariffVersions").HasIndex(x => new { x.Year, x.Version }).IsUnique();
        modelBuilder.Entity<TariffBandRow>().ToTable("AllowanceTariffs").HasOne(x => x.Tariff).WithMany(x => x.Bands).HasForeignKey(x => x.TariffVersionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<LegalRuleRow>().ToTable("LegalRules").HasIndex(x => x.Code).IsUnique();
        modelBuilder.Entity<LocationRow>().ToTable("DutyLocationDefinitions");
        modelBuilder.Entity<DistanceRow>().ToTable("DistanceRecords").HasIndex(x => new { x.FromProvince, x.FromDistrict, x.ToProvince, x.ToDistrict });
        modelBuilder.Entity<ProvinceRow>().ToTable("Provinces").HasIndex(x => x.Name).IsUnique();
        modelBuilder.Entity<AuditRow>().ToTable("AuditLogs").HasIndex(x => x.At);
        modelBuilder.Entity<BackupRow>().ToTable("BackupHistory");
        modelBuilder.Entity<SettingRow>().ToTable("ApplicationSettings").HasKey(x => x.Key);
        modelBuilder.Entity<DocumentRow>().ToTable("Documents");
        modelBuilder.Entity<DistanceRow>().Property(x => x.Kilometers).HasConversion<string>();
    }

    public override int SaveChanges()
    {
        GuardFinalized();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        GuardFinalized();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void GuardFinalized()
    {
        foreach (var entry in ChangeTracker.Entries<CalculationRow>().Where(e => e.State == EntityState.Modified))
        {
            var original = (CalculationState)entry.OriginalValues[nameof(CalculationRow.State)]!;
            if (original != CalculationState.Kesinlesti)
                continue;
            var onlyCancel = entry.Properties.All(p => !p.IsModified || p.Metadata.Name == nameof(CalculationRow.State))
                && (CalculationState)entry.CurrentValues[nameof(CalculationRow.State)]! == CalculationState.Iptal;
            if (!onlyCancel)
                throw new YoltahException("YLT-KAYIT-001", "Kesinleşmiş hesap sessizce değiştirilemez. Düzeltme yeni kayıtla yapılır.");
        }
    }
}

public static class CatalogSeed
{
    public static readonly string[] Provinces =
    [
        "Adana","Adıyaman","Afyonkarahisar","Ağrı","Aksaray","Amasya","Ankara","Antalya","Ardahan","Artvin",
        "Aydın","Balıkesir","Bartın","Batman","Bayburt","Bilecik","Bingöl","Bitlis","Bolu","Burdur",
        "Bursa","Çanakkale","Çankırı","Çorum","Denizli","Diyarbakır","Düzce","Edirne","Elazığ","Erzincan",
        "Erzurum","Eskişehir","Gaziantep","Giresun","Gümüşhane","Hakkari","Hatay","Iğdır","Isparta","İstanbul",
        "İzmir","Kahramanmaraş","Karabük","Karaman","Kars","Kastamonu","Kayseri","Kırıkkale","Kırklareli","Kırşehir",
        "Kilis","Kocaeli","Konya","Kütahya","Malatya","Manisa","Mardin","Mersin","Muğla","Muş",
        "Nevşehir","Niğde","Ordu","Osmaniye","Rize","Sakarya","Samsun","Siirt","Sinop","Sivas",
        "Şanlıurfa","Şırnak","Tekirdağ","Tokat","Trabzon","Tunceli","Uşak","Van","Yalova","Yozgat","Zonguldak"
    ];

    public static void Apply(AppDbContext db)
    {
        if (!db.Provinces.Any())
        {
            var id = 1;
            db.Provinces.AddRange(Provinces.Select(name => new ProvinceRow { Id = id++, Name = name }));
        }
        if (!db.TariffVersions.Any())
        {
            var schedule = VerifiedTariffs.Year2026();
            db.TariffVersions.Add(new TariffVersionRow
            {
                Year = schedule.Year,
                Version = schedule.Version,
                ValidFrom = schedule.ValidFrom,
                ValidTo = schedule.ValidTo,
                Verification = schedule.Verification,
                Source = schedule.Source,
                Bands = schedule.Bands.Select(b => new TariffBandRow
                {
                    Code = b.Code,
                    Name = b.Name,
                    MinEkInclusive = b.MinEkInclusive,
                    MaxEkExclusive = b.MaxEkExclusive,
                    MinDerece = b.MinDerece,
                    MaxDerece = b.MaxDerece,
                    DailyKurus = b.DailyKurus,
                    Priority = b.Priority,
                    IsInspectorBase = b.IsInspectorBase
                }).ToList()
            });
        }
        if (!db.LegalRules.Any())
            db.LegalRules.AddRange(Rules());
        if (!db.Institutions.Any())
            db.Institutions.Add(new InstitutionRow { Name = "", UnitName = "", Province = "", District = "" });
        db.SaveChanges();
    }

    private static IEnumerable<LegalRuleRow> Rules() =>
    [
        R("HK-03", "Memuriyet mahalli", "6245 m. 3/g; Tebliğ Seri No: 41", "İl veya ilçe sınırı tek başına yetmez. Yerel doğrulama gerekir.", "Bütün personel", VerificationStatus.Verified),
        R("HK-07", "Esas derece", "6245 m. 7", "1-4 kadroda kazanılmış hak daha düşükse kadro derecesi; aksi halde aylık derece.", "Memur", VerificationStatus.Verified),
        R("HK-10", "Sürekli görev unsurları", "6245 m. 10", "Yol, yevmiye, aile ve yer değiştirme ayrı kalemlerdir.", "Memur ve hizmetli", VerificationStatus.Verified),
        R("HK-14", "Geçici görev yol ve yevmiye", "6245 m. 14", "Taşıt tutarı beyan edilir; kilometre uydurulmaz.", "Memur ve hizmetli", VerificationStatus.Verified),
        R("HK-33-A", "Yıllık gündelik", "6245 m. 33/a; 7567 H Cetveli", "Gündelik, görevin her gününde yürürlükteki tarife diliminden alınır.", "Memur ve hizmetli", VerificationStatus.Verified),
        R("HK-33-B", "Teftiş gündeliği", "6245 m. 33/b; H Cetveli dipnot 2", "Taban 8.000 ek gösterge tutarıdır. Türkiye 1,3; bölge 1,1; il 0,9. Unvandan türetilmez.", "33/b listesi, kullanıcı beyanı", VerificationStatus.Verified),
        R("HK-33-D", "Konaklama tavanı", "6245 m. 33/d; H Cetveli dipnot 1; AYM 2015/108", "İlk 10 gün %60 artırımlı, sonraki 80 gün %50, müteakip 90 gün müstahak gündeliğin %40’ı. Belge zorunlu.", "33/b dışı gündelik alanlar", VerificationStatus.Verified),
        R("HK-36", "Sevk erbaş ve eri", "6245 m. 36", "Erbaş ve er gündeliği üç bakanlıkça birlikte tespit olunur. Otomatik tutar yok.", "Erbaş ve er", VerificationStatus.PendingReview),
        R("HK-37", "Kurs", "6245 m. 37", "Memuriyet mahalli dışındaki kursa geçici görev gündeliği verilir. Tür tek başına hak doğurmaz.", "Memur ve hizmetli", VerificationStatus.Verified),
        R("HK-39", "Kısmi gündelik", "6245 m. 39", "13.00 ve 19.00 dâhil geçirilirse 1/3 veya 2/3; gece geçirilirse tam. Mahalli içinde gündelik yok.", "Memur ve hizmetli", VerificationStatus.Verified),
        R("HK-42", "Azami süre", "6245 m. 42", "Aynı yer, aynı iş, aynı kişi: ilk 90 tam, sonraki 90 gün 2/3, 180’den sonra yok. Ara verme süreyi sıfırlamaz. 33/b hariç.", "Geçici görev", VerificationStatus.Verified),
        R("HK-43", "Seyahat günü", "6245 m. 43", "Sürekli görev yolculuğunda her 24 saat ve aşan kesir tam gündür. Geçici görevde 39. madde uygulanır.", "Sürekli görev yolculuğu", VerificationStatus.Verified),
        R("HK-44", "Aile masrafı", "6245 m. 44", "Hak sahibi fert için taşıt ve yolculuk gündeliği. Yer değiştirme kalemiyle karıştırılmaz.", "Hak sahibi aile", VerificationStatus.Verified),
        R("HK-45", "Yer değiştirme", "6245 m. 45", "Personel 20 kat, her fert 10 kat, aile kalemi en çok 40 kat, km başına gündeliğin %5’i.", "Memur ve hizmetli", VerificationStatus.Verified),
        R("HK-45-ES", "Memur eş", "6245 m. 45 son fıkra", "(c) bendi yarımdır. 10 kat ile çakışma kesin formüle bağlanmadı.", "Memur eş", VerificationStatus.PendingReview),
        R("HK-47", "Mesafe", "6245 m. 47", "Mutat en kısa yol. Kayıt yoksa tahmin üretilmez.", "Sürekli görev", VerificationStatus.Verified),
        R("HK-59", "Avans mahsubu", "6245 m. 59", "Dönüşten veya varıştan itibaren bir ay. Süre aşımı hakkı kendiliğinden düşürmez.", "Avans alanlar", VerificationStatus.Verified),
        R("HK-08", "4/B ve sözleşme", "6245 m. 8", "Sözleşmede harcırah yazılıysa m. 8 uygulanmaz. 4/B için otomatik tutar yok.", "4/B ve diğer", VerificationStatus.PendingReview),
        R("HK-PROTOKOL", "Sevk ödeme sorumluluğu", "26.01.2017 protokol m. 21-22", "Jandarma harcırahı ve hükümlü yol giderinin sorumluluğu Adalet Bakanlığıdır. Tutar formülü yoktur.", "Jandarma ve sevk", VerificationStatus.PendingReview),
        R("APP-ROUND-KURUS", "Kuruş yuvarlaması", "Kanunda hüküm yok", "Aynı dilimdeki kesirler toplanır, yarım kuruş sıfırdan uzağa bir kez yuvarlanır.", "Teknik politika", VerificationStatus.PendingReview)
    ];

    private static LegalRuleRow R(string code, string name, string article, string formula, string scope, VerificationStatus status) =>
        new() { Code = code, Name = name, Article = article, Formula = formula, Scope = scope, Status = status };
}

public static class Secret
{
    public const int Iterations = 210_000;

    public static (string Hash, string Salt) Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return (Convert.ToBase64String(hash), Convert.ToBase64String(salt));
    }

    public static bool Verify(string password, string hash, string salt, int iterations)
    {
        var computed = Rfc2898DeriveBytes.Pbkdf2(password, Convert.FromBase64String(salt), iterations, HashAlgorithmName.SHA256, 32);
        return CryptographicOperations.FixedTimeEquals(computed, Convert.FromBase64String(hash));
    }

    public static void ValidatePassword(string password, string username)
    {
        if (password.Length < 10 || !password.Any(char.IsLetter) || !password.Any(char.IsDigit))
            throw new YoltahException("YLT-AUTH-003", "Parola en az 10 karakter olmalı ve harf ile rakam içermelidir.");
        if (password.Equals(username, StringComparison.OrdinalIgnoreCase))
            throw new YoltahException("YLT-AUTH-003", "Parola kullanıcı adıyla aynı olamaz.");
    }
}
