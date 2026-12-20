namespace Yoltah.Domain;

public enum VerificationStatus
{
    Verified = 0,
    PendingReview = 1,
    Conflicting = 2,
    Superseded = 3,
    Incomplete = 4
}

public enum EmploymentStatute
{
    Memur4A = 0,
    Sozlesmeli4B = 1,
    Diger = 2,
    HariciKurum = 3,
    UzmanErbas = 4
}

public enum DutyModule
{
    Temporary = 0,
    Permanent = 1,
    Escort = 2
}

public enum TemporaryMissionKind
{
    GenelGecici = 0,
    HukumluTutukluSevki = 1,
    KurumlarArasiNakil = 2,
    Hastane = 3,
    Mahkeme = 4,
    AdliTip = 5,
    HizmetIciEgitim = 6,
    KursSeminer = 7,
    Toplanti = 8,
    Idari = 9,
    Diger = 10
}

public enum TransportKind
{
    Otobus = 0,
    Tren = 1,
    Ucak = 2,
    ResmiArac = 3,
    KisiselArac = 4,
    Taksi = 5,
    Diger = 6
}

public enum FamilyRelation
{
    Es = 0,
    Cocuk = 1,
    Usul = 2,
    Kardes = 3,
    Diger = 4
}

public enum FindingLevel
{
    Bilgi = 0,
    Uyari = 1,
    Engel = 2
}

public enum CalculationState
{
    Taslak = 0,
    Hesaplandi = 1,
    KontrolEdildi = 2,
    Kesinlesti = 3,
    Iptal = 4
}

public enum AppRole
{
    SistemYoneticisi = 0,
    Mutemet = 1,
    HesaplamaYetkilisi = 2,
    KontrolYetkilisi = 3,
    Denetci = 4
}

public enum AdvanceState
{
    Acik = 0,
    MahsupEdildi = 1,
    Gecikti = 2
}

public enum InspectionScope
{
    Yok = 0,
    Turkiye = 1,
    Bolge = 2,
    Il = 3
}

public enum SpouseRoute
{
    NotApplicable = 0,
    NotAppointed = 1,
    SamePlace = 2,
    DifferentPlace = 3,
    Unspecified = 4
}

public enum LineCategory
{
    Gundelik = 0,
    Yol = 1,
    Konaklama = 2,
    Aile = 3,
    YerDegistirme = 4,
    Diger = 5
}

public static class TurkishLabels
{
    public static string Statute(EmploymentStatute value) => value switch
    {
        EmploymentStatute.Memur4A => "657 sayılı Kanun 4/A",
        EmploymentStatute.Sozlesmeli4B => "657 sayılı Kanun 4/B",
        EmploymentStatute.Diger => "Diğer statü",
        EmploymentStatute.HariciKurum => "Harici kurum personeli",
        EmploymentStatute.UzmanErbas => "Uzman erbaş",
        _ => value.ToString()
    };

    public static string Mission(TemporaryMissionKind value) => value switch
    {
        TemporaryMissionKind.GenelGecici => "Genel geçici görev",
        TemporaryMissionKind.HukumluTutukluSevki => "Hükümlü ve tutuklu sevki",
        TemporaryMissionKind.KurumlarArasiNakil => "Kurumlar arası nakil",
        TemporaryMissionKind.Hastane => "Hastane görevlendirmesi",
        TemporaryMissionKind.Mahkeme => "Mahkeme görevlendirmesi",
        TemporaryMissionKind.AdliTip => "Adli Tıp görevlendirmesi",
        TemporaryMissionKind.HizmetIciEgitim => "Hizmet içi eğitim",
        TemporaryMissionKind.KursSeminer => "Kurs ve seminer",
        TemporaryMissionKind.Toplanti => "Toplantı",
        TemporaryMissionKind.Idari => "İdari görevlendirme",
        _ => "Diğer"
    };

    public static string Module(DutyModule value) => value switch
    {
        DutyModule.Temporary => "Geçici görev",
        DutyModule.Permanent => "Sürekli görev",
        DutyModule.Escort => "Sevk görevlendirmesi",
        _ => value.ToString()
    };

    public static string Role(AppRole value) => value switch
    {
        AppRole.SistemYoneticisi => "Sistem yöneticisi",
        AppRole.Mutemet => "Mutemet",
        AppRole.HesaplamaYetkilisi => "Hesaplama yetkilisi",
        AppRole.KontrolYetkilisi => "Kontrol yetkilisi",
        AppRole.Denetci => "Salt okunur denetçi",
        _ => value.ToString()
    };

    public static string State(CalculationState value) => value switch
    {
        CalculationState.Taslak => "Taslak",
        CalculationState.Hesaplandi => "Hesaplandı",
        CalculationState.KontrolEdildi => "Kontrol edildi",
        CalculationState.Kesinlesti => "Kesinleşti",
        CalculationState.Iptal => "İptal",
        _ => value.ToString()
    };

    public static string Transport(TransportKind value) => value switch
    {
        TransportKind.Otobus => "Otobüs",
        TransportKind.Tren => "Tren",
        TransportKind.Ucak => "Uçak",
        TransportKind.ResmiArac => "Resmî araç",
        TransportKind.KisiselArac => "Kişisel araç",
        TransportKind.Taksi => "Taksi",
        _ => "Diğer"
    };

    public static string Relation(FamilyRelation value) => value switch
    {
        FamilyRelation.Es => "Eş",
        FamilyRelation.Cocuk => "Çocuk",
        FamilyRelation.Usul => "Üstsoy",
        FamilyRelation.Kardes => "Kardeş",
        _ => "Diğer"
    };

    public static string Verification(VerificationStatus value) => value switch
    {
        VerificationStatus.Verified => "Doğrulandı",
        VerificationStatus.PendingReview => "İnceleme bekliyor",
        VerificationStatus.Conflicting => "Çelişkili",
        VerificationStatus.Superseded => "Yerine yenisi geldi",
        VerificationStatus.Incomplete => "Eksik bilgi",
        _ => value.ToString()
    };
}

public static class Permissions
{
    public static bool CanCalculate(AppRole role) => role != AppRole.Denetci;
    public static bool CanEditPersonnel(AppRole role) => role is AppRole.SistemYoneticisi or AppRole.Mutemet or AppRole.HesaplamaYetkilisi;
    public static bool CanFinalize(AppRole role) => role is AppRole.SistemYoneticisi or AppRole.Mutemet or AppRole.KontrolYetkilisi;
    public static bool CanManageUsers(AppRole role) => role == AppRole.SistemYoneticisi;
    public static bool CanBackup(AppRole role) => role is AppRole.SistemYoneticisi or AppRole.Mutemet;
    public static bool CanVerifyTariff(AppRole role) => role is AppRole.SistemYoneticisi or AppRole.Mutemet;
    public static bool CanEditSettings(AppRole role) => role is AppRole.SistemYoneticisi or AppRole.Mutemet;
}

public readonly record struct Ratio(long Numerator, long Denominator)
{
    public static Ratio Zero => new(0, 1);
    public static Ratio One => new(1, 1);
    public static Ratio OneThird => new(1, 3);
    public static Ratio TwoThirds => new(2, 3);

    public Ratio Multiply(Ratio other)
    {
        var reduced = Reduce(Numerator * other.Numerator, Denominator * other.Denominator);
        return new Ratio(reduced.Numerator, reduced.Denominator);
    }

    public Ratio Add(Ratio other)
    {
        var leftDen = Denominator / Gcd(Denominator, other.Denominator);
        var den = leftDen * other.Denominator;
        var num = Numerator * (den / Denominator) + other.Numerator * (den / other.Denominator);
        var reduced = Reduce(num, den);
        return new Ratio(reduced.Numerator, reduced.Denominator);
    }

    public static Ratio Reduce(long numerator, long denominator)
    {
        if (denominator <= 0)
            throw new ArgumentOutOfRangeException(nameof(denominator));
        if (numerator == 0)
            return Zero;
        var gcd = Gcd(Math.Abs(numerator), denominator);
        return new Ratio(numerator / gcd, denominator / gcd);
    }

    public static long Gcd(long a, long b)
    {
        while (b != 0)
        {
            var t = a % b;
            a = b;
            b = t;
        }
        return Math.Abs(a);
    }
}

public sealed record PersonnelSnapshot(
    long PersonnelId,
    string FirstName,
    string LastName,
    string RegistryNumber,
    string Title,
    EmploymentStatute Statute,
    bool IsExternalSecurity,
    int KadroDerecesi,
    int AylikDerecesi,
    int Kademe,
    int EkGosterge,
    string GorevYeri,
    string MemuriyetMahalli,
    bool IsSample)
{
    public string FullName => $"{FirstName} {LastName}".Trim();
}

public sealed class TariffBand
{
    public required string Code { get; init; }
    public required string Name { get; init; }
    public int? MinEkInclusive { get; init; }
    public int? MaxEkExclusive { get; init; }
    public int? MinDerece { get; init; }
    public int? MaxDerece { get; init; }
    public long DailyKurus { get; init; }
    public int Priority { get; init; }
    public bool IsInspectorBase { get; init; }
}

public sealed class TariffSchedule
{
    public required int Year { get; init; }
    public required string Version { get; init; }
    public required DateOnly ValidFrom { get; init; }
    public DateOnly? ValidTo { get; init; }
    public required VerificationStatus Verification { get; init; }
    public required string Source { get; init; }
    public required IReadOnlyList<TariffBand> Bands { get; init; }

    public bool Covers(DateOnly day) => day >= ValidFrom && (ValidTo is null || day <= ValidTo);
}

public sealed class ExpenseInput
{
    public string Description { get; init; } = "";
    public long AmountKurus { get; init; }
    public TransportKind Kind { get; init; }
    public bool PersonalVehicle { get; init; }
    public string? Explanation { get; init; }
}

public sealed class AccommodationInput
{
    public DateOnly Date { get; init; }
    public long InvoiceKurus { get; init; }
    public string? InvoiceNumber { get; init; }
    public bool FreeOrInstitutionPaid { get; init; }
}

public sealed class TemporaryDutyInput
{
    public string RuleSetVersion { get; init; } = RuleSet.Current;
    public EmploymentStatute Statute { get; init; }
    public bool IsExternalSecurity { get; init; }
    public InspectionScope Inspection { get; init; }
    public int KadroDerecesi { get; init; }
    public int AylikDerecesi { get; init; }
    public int EkGosterge { get; init; }
    public bool? InsideMemuriyetMahalli { get; init; }
    public bool MemuriyetMahalliVerified { get; init; }
    public DateTime Departure { get; init; }
    public DateTime Return { get; init; }
    public int PriorCalendarDays { get; init; }
    public bool PriorDaysConfirmed { get; init; }
    public bool OfficialVehicle { get; init; }
    public IReadOnlyList<TariffSchedule> Tariffs { get; init; } = [];
    public IReadOnlyList<AccommodationInput> Accommodations { get; init; } = [];
    public IReadOnlyList<ExpenseInput> TransportExpenses { get; init; } = [];
    public IReadOnlyList<ExpenseInput> OtherExpenses { get; init; } = [];
    public long AdvanceKurus { get; init; }
    public bool UnverifiedSharedSplit { get; init; }
    public IReadOnlyList<string> ExtraBlocks { get; init; } = [];
}

public sealed class FamilyMemberInput
{
    public FamilyRelation Relation { get; init; }
    public bool Eligible { get; init; }
    public bool CivilServantSpouse { get; init; }
    public SpouseRoute SpouseRoute { get; init; }
    public bool TravelsWithOfficer { get; init; }
    public bool PaidOnLinkedRecord { get; init; }
    public long TransportKurus { get; init; }
    public string? DisplayName { get; init; }
}

public sealed class PermanentDutyInput
{
    public string RuleSetVersion { get; init; } = RuleSet.Current;
    public EmploymentStatute Statute { get; init; }
    public bool IsExternalSecurity { get; init; }
    public int KadroDerecesi { get; init; }
    public int AylikDerecesi { get; init; }
    public int EkGosterge { get; init; }
    public DateOnly AssignmentDate { get; init; }
    public DateTime TravelStart { get; init; }
    public DateTime TravelEnd { get; init; }
    public decimal DistanceKilometers { get; init; }
    public string? DistanceSource { get; init; }
    public long OfficerTransportKurus { get; init; }
    public bool PartialTime { get; init; }
    public bool AdministrationSubjectTo6245 { get; init; }
    public bool AlreadyPaidContinuousDuty { get; init; }
    public bool HalfDistanceAsAppointedSpouse { get; init; }
    public IReadOnlyList<FamilyMemberInput> Family { get; init; } = [];
    public IReadOnlyList<TariffSchedule> Tariffs { get; init; } = [];
    public long AdvanceKurus { get; init; }
}

public sealed class DayBreakdown
{
    public required DateOnly Date { get; init; }
    public required string TariffVersion { get; init; }
    public required long TariffDailyKurus { get; init; }
    public required Ratio MealFraction { get; init; }
    public required Ratio DurationFactor { get; init; }
    public required string Reason { get; init; }
    public required int AssignmentDayNumber { get; init; }
    public bool PassedLunch { get; init; }
    public bool PassedDinner { get; init; }
    public bool PassedNight { get; init; }
}

public sealed class StayBreakdown
{
    public required DateOnly Date { get; init; }
    public required int AssignmentDayNumber { get; init; }
    public required long InvoiceKurus { get; init; }
    public required long CapKurus { get; init; }
    public required long PayableKurus { get; init; }
    public required string InvoiceNumber { get; init; }
    public required string Reason { get; init; }
    public bool FreeOrInstitutionPaid { get; init; }
}

public sealed class LineItem
{
    public required string Code { get; init; }
    public required LineCategory Category { get; init; }
    public required string Title { get; init; }
    public required string Formula { get; init; }
    public required long RoundedKurus { get; init; }
    public required string Citation { get; init; }
    public required string RuleCode { get; init; }
    public required bool CountsTowardPayable { get; init; }
}

public sealed class Finding
{
    public required string Code { get; init; }
    public required FindingLevel Level { get; init; }
    public required string Message { get; init; }
    public string? RuleCode { get; init; }
}

public sealed class LegalCitation
{
    public required string RuleCode { get; init; }
    public required string Text { get; init; }
}

public sealed class CalculationOutcome
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public DateTimeOffset CalculatedAt { get; init; } = DateTimeOffset.Now;
    public required string MissionLabel { get; init; }
    public required string TariffVersion { get; init; }
    public required string RuleSetVersion { get; init; }
    public required VerificationStatus Verification { get; init; }
    public required bool IsDefinitive { get; init; }
    public required bool CanFinalize { get; init; }
    public IReadOnlyList<DayBreakdown> Days { get; init; } = [];
    public IReadOnlyList<StayBreakdown> Stays { get; init; } = [];
    public IReadOnlyList<LineItem> Lines { get; init; } = [];
    public IReadOnlyList<Finding> Findings { get; init; } = [];
    public IReadOnlyList<LegalCitation> Citations { get; init; } = [];
    public long? DailyKurus { get; init; }
    public long? TravelKurus { get; init; }
    public long? AccommodationKurus { get; init; }
    public long? FamilyKurus { get; init; }
    public long? RelocationKurus { get; init; }
    public long? OtherKurus { get; init; }
    public long? TotalKurus { get; init; }
    public long AdvanceKurus { get; init; }
    public long? PayableKurus { get; init; }
    public long? RefundKurus { get; init; }
    public long? PreviewTotalKurus { get; init; }
    public string InputSummary { get; init; } = "";
}

public static class RuleSet
{
    public const string Current = "6245-2026.1";
}

public static class MoneyPolicy
{
    public const string Code = "APP-ROUND-KURUS";

    public static decimal FromKurus(long kurus) => kurus / 100m;

    public static long ToKurus(decimal amount) =>
        (long)decimal.Round(amount * 100m, 0, MidpointRounding.AwayFromZero);

    public static string Format(long? kurus) =>
        kurus is null ? "—" : FromKurus(kurus.Value).ToString("N2", Tr) + " TL";

    public static string Format(long kurus) => Format((long?)kurus);

    public static readonly System.Globalization.CultureInfo Tr =
        System.Globalization.CultureInfo.GetCultureInfo("tr-TR");

    public static long MulDivRound(long kurus, long numerator, long denominator)
    {
        if (denominator <= 0)
            throw new ArgumentOutOfRangeException(nameof(denominator));
        if (kurus < 0 || numerator < 0)
            throw new ArgumentOutOfRangeException(nameof(kurus), "Negatif parasal çarpan kabul edilmez.");
        if (numerator == 0 || kurus == 0)
            return 0;

        var product = (ulong)kurus * (ulong)numerator;
        var den = (ulong)denominator;
        var quotient = product / den;
        var remainder = product % den;
        if (remainder * 2 >= den)
            quotient++;
        if (quotient > long.MaxValue)
            throw new OverflowException("Parasal sonuç long sınırını aştı.");
        return (long)quotient;
    }
}
