using Yoltah.Domain;

namespace Yoltah.RuleEngine;

public sealed record PersonnelAllowanceInput(
    string GroupId,
    decimal Daily,
    int Days,
    decimal NightlyLodging,
    int Nights,
    LodgingFunding Lodging,
    decimal AlreadyStampedGross);

public sealed record PersonnelAllowanceResult(
    string GroupId,
    decimal DailyTotal,
    decimal LodgingPaid,
    decimal Gross,
    decimal Stamp,
    decimal NetPayableNow,
    bool CanFinalize,
    string Note,
    bool Computed);

public static class StampDutyCalculator
{
    public static decimal Withhold(decimal baseAmount, decimal rate)
    {
        if (baseAmount < 0 || rate < 0)
            throw new InvalidOperationException("Negatif matrah veya oran.");
        return decimal.Round(baseAmount * rate, 2, MidpointRounding.AwayFromZero);
    }
}

public static class PersonnelAllowanceCalculator
{
    public static PersonnelAllowanceResult Calculate(PersonnelAllowanceInput input, StampTariff tariff)
    {
        if (string.IsNullOrWhiteSpace(input.GroupId))
            return Blocked(input.GroupId, "Grup kimliği yok.");
        if (input.Daily < 0 || input.Days < 0 || input.NightlyLodging < 0 || input.Nights < 0 || input.AlreadyStampedGross < 0)
            return Blocked(input.GroupId, "Negatif gider.");
        if (tariff.Rate < 0)
            return Blocked(input.GroupId, "Vergi oranı negatif.");
        if (input.Lodging == LodgingFunding.Unspecified)
            return Blocked(input.GroupId, "Konaklamanın mali durumu seçilmedi. Metinden tahmin edilmez.");

        var dailyTotal = input.Daily * input.Days;
        var lodgingPaid = input.Lodging == LodgingFunding.PaidToPersonnel ? input.NightlyLodging * input.Nights : 0m;
        var gross = dailyTotal + lodgingPaid;
        if (input.AlreadyStampedGross > gross)
            return Blocked(input.GroupId, "Daha önce damgalanan tutar brüt harcırahtan büyük.");

        var stampBase = gross - input.AlreadyStampedGross;
        var stamp = StampDutyCalculator.Withhold(stampBase, tariff.Rate);
        var netNow = stampBase - stamp;
        return new PersonnelAllowanceResult(input.GroupId, dailyTotal, lodgingPaid, gross, stamp, netNow, false,
            "Aritmetik döküm. Kesin tahakkuk değildir. Damga, daha önce damgalanan matrahın dışında kalan kısma uygulanır.", true);
    }

    private static PersonnelAllowanceResult Blocked(string groupId, string note) =>
        new(groupId, 0, 0, 0, 0, 0, false, note, false);
}

public static class FuelExpenseCalculator
{
    public static decimal LitersPerKm(decimal rate, FuelRateUnit unit) => unit switch
    {
        FuelRateUnit.LitersPerKm => rate,
        FuelRateUnit.LitersPer100Km => rate / 100m,
        _ => throw new ArgumentOutOfRangeException(nameof(unit))
    };

    public static decimal? Estimate(decimal kilometers, decimal rate, FuelRateUnit unit, decimal pricePerLiter, bool roundTrip)
    {
        if (kilometers < 0 || rate < 0 || pricePerLiter < 0)
            return null;
        var distance = roundTrip ? kilometers * 2m : kilometers;
        return distance * LitersPerKm(rate, unit) * pricePerLiter;
    }
}

public sealed record ShareInput(string Bucket, decimal Amount);

public sealed record AllocationOutcome(bool Accepted, bool CanFinalize, decimal Assigned, decimal Unassigned, string Note);

public static class ExpenseAllocationService
{
    public static AllocationOutcome Explicit(string invoiceKey, decimal pool, IReadOnlyList<ShareInput> shares, IReadOnlySet<string> usedInvoices)
    {
        if (pool < 0 || shares.Any(x => x.Amount < 0))
            return Reject("Negatif gider.");
        if (string.IsNullOrWhiteSpace(invoiceKey))
            return Reject("Fatura kimliği yok.");
        if (usedInvoices.Contains(invoiceKey))
            return Reject("Aynı fatura ikinci kez dağıtılamaz.");
        if (shares.Count == 0)
            return Reject("Pay yok.");
        var sum = shares.Aggregate(0m, (total, share) => total + share.Amount);
        if (sum > pool)
            return Reject("Paylar gideri aşıyor.");
        return new AllocationOutcome(true, false, sum, pool - sum, "Açık paylar kaydedildi. Bu paylaşım kesin tahakkuk değildir.");
    }

    public static AllocationOutcome EqualDraft(string invoiceKey, decimal pool, int parts, IReadOnlySet<string> usedInvoices)
    {
        if (parts <= 0)
            return Reject("Sıfır payda. Bölme yapılmadı.");
        if (pool < 0)
            return Reject("Negatif gider.");
        if (string.IsNullOrWhiteSpace(invoiceKey))
            return Reject("Fatura kimliği yok.");
        if (usedInvoices.Contains(invoiceKey))
            return Reject("Aynı fatura ikinci kez dağıtılamaz.");
        var kurus = (long)decimal.Round(pool * 100m, 0, MidpointRounding.AwayFromZero);
        var each = kurus / parts;
        var remainder = (int)(kurus % parts);
        decimal assigned = 0;
        for (var i = 0; i < parts; i++)
            assigned += (each + (i < remainder ? 1 : 0)) / 100m;
        return new AllocationOutcome(true, false, assigned, pool - assigned, "Eşit bölüşüm taslaktır. Belgede gözlenen uygulama hukuki kural olarak açılmadı.");
    }

    private static AllocationOutcome Reject(string note) => new(false, false, 0, 0, note);
}

public sealed record ReconciliationInput(
    decimal Fuel,
    decimal Toll,
    decimal PersonnelGross,
    decimal SeparateLodging,
    bool LodgingAlreadyInsidePersonnel,
    decimal SpecialFuel,
    decimal StateFuel,
    decimal SpecialPersonnel,
    decimal StatePersonnel,
    decimal SpecialToll,
    decimal StateToll);

public sealed record ReconciliationOutcome(bool Consistent, bool CanFinalize, decimal SpecialTotal, decimal StateTotal, decimal Grand, string Note);

public static class TransferReconciliationService
{
    public static ReconciliationOutcome Check(ReconciliationInput input)
    {
        if (HasNegative(input))
            return Fail("Negatif gider.");
        if (input.LodgingAlreadyInsidePersonnel && input.SeparateLodging > 0)
            return Fail("Konaklama hem personel harcırahının içinde hem ayrı gider olarak yazılamaz.");
        if (input.SpecialFuel + input.StateFuel != input.Fuel)
            return Fail("Yakıt payları yakıt toplamına eşit değil.");
        if (input.SpecialPersonnel + input.StatePersonnel != input.PersonnelGross)
            return Fail("Personel payları brüt harcıraha eşit değil.");
        if (input.SpecialToll + input.StateToll != input.Toll)
            return Fail("HGS payları HGS toplamına eşit değil.");
        var special = input.SpecialFuel + input.SpecialPersonnel + input.SpecialToll;
        var state = input.StateFuel + input.StatePersonnel + input.StateToll;
        var grand = input.Fuel + input.Toll + input.PersonnelGross;
        if (special + state != grand)
            return Fail("Devlet ve özel payların toplamı genel toplama eşit değil.");
        return new ReconciliationOutcome(true, false, special, state, grand,
            "Toplamlar tutuyor. Damga vergisi brütün üstüne eklenmedi. Kesin tahakkuk ve kişisel borç üretilmedi.");
    }

    private static bool HasNegative(ReconciliationInput input) =>
        input.Fuel < 0 || input.Toll < 0 || input.PersonnelGross < 0 || input.SeparateLodging < 0
        || input.SpecialFuel < 0 || input.StateFuel < 0 || input.SpecialPersonnel < 0 || input.StatePersonnel < 0
        || input.SpecialToll < 0 || input.StateToll < 0;

    private static ReconciliationOutcome Fail(string note) => new(false, false, 0, 0, 0, note);
}

public static class FinancialValidationService
{
    public static TransferVerification Mark(bool observed, bool arithmetic, bool legal)
    {
        var status = TransferVerification.ClosedToFinalization | TransferVerification.PendingInstitution;
        if (observed)
            status |= TransferVerification.ObservedInDocument;
        if (arithmetic)
            status |= TransferVerification.ArithmeticVerified;
        if (legal)
            status |= TransferVerification.LegalBasisVerified;
        return status;
    }

    public static string Describe(TransferClass kind) => kind switch
    {
        TransferClass.State => "Devlet sevki. Kimin ödeyeceği bu kayıtta kanun hükmü olarak kapanmadı.",
        TransferClass.Special => "Özel sevk. Belgedeki paylaşım kişisel borç çıkarmaz.",
        TransferClass.Mixed => "Karma sevk. Devlet ve özel pay ayrı tutulur, kesinleştirilmez.",
        TransferClass.StatutoryException => "Kanuni istisna iddiası inceleme bekler. Ödeme şartı değiştirilmedi.",
        _ => "Mali durum inceleme bekliyor."
    };
}

public sealed record AllowanceSnapshot(string Id, decimal Gross, string? SupersedesId);

public static class TransferCorrection
{
    public static AllowanceSnapshot Draft(AllowanceSnapshot original, decimal newGross) =>
        new(original.Id + "-D", newGross, original.Id);
}
