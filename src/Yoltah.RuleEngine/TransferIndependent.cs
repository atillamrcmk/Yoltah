using Yoltah.Domain;

namespace Yoltah.RuleEngine;

public sealed record TariffBandImport(int? MinEk, int? MaxEkExclusive, decimal Daily);

public sealed record TariffImport(int Year, string Title, IReadOnlyList<TariffBandImport> Bands);

public sealed record TariffImportFinding(bool Accepted, string Code, string Message);

public static class TariffYearGuard
{
    private static readonly decimal[] Year2026Dailies = [850m, 860m, 870m, 880m, 890m];

    public static IReadOnlyList<TariffImportFinding> Inspect(TariffImport import)
    {
        var findings = new List<TariffImportFinding>();
        var oldEdge = import.Bands.Any(band => band.MinEk is 3000 or 5800 || band.MaxEkExclusive is 3000 or 5800);
        if (import.Year >= 2026 && oldEdge)
            findings.Add(new TariffImportFinding(false, "TARIFE-ESKI-ARALIK", "3000 ve 5800 sınırları 2022 cetveline aittir. 2026 tarifesine yazılmadı."));
        if (import.Year == 2022 && import.Bands.Any(band => Year2026Dailies.Contains(band.Daily)))
            findings.Add(new TariffImportFinding(false, "TARIFE-YIL", "2022 başlığı altında 2026 gündelik tutarı var. Tarife uygulanmadı."));
        if (findings.Count == 0)
            findings.Add(new TariffImportFinding(true, "TARIFE-OK", "Bu içe aktarmada yıl ve bant çelişkisi görülmedi."));
        return findings;
    }
}

public sealed record DailyDecision(decimal? Daily, FinancialReconciliationStatus Status, string Note);

public static class DailyResolver
{
    public static DailyDecision Resolve(bool statuteKnown, int? degree, int? ek)
    {
        if (!statuteKnown || degree is null)
            return new DailyDecision(null, FinancialReconciliationStatus.PendingReview, "Statü veya derece eksik. Yalnız ek göstergeden gündelik atanmadı.");
        if (degree is < 1 or > 15)
            return new DailyDecision(null, FinancialReconciliationStatus.PendingReview, "Derece geçersiz. Gündelik atanmadı.");
        var match = TariffSelector.Select(VerifiedTariffs.Year2026(), degree.Value, degree.Value, ek ?? 0, InspectionScope.Yok);
        if (match is null)
            return new DailyDecision(null, FinancialReconciliationStatus.PendingReview, "2026 cetvelinde uyan dilim yok.");
        return new DailyDecision(match.DailyKurus / 100m, FinancialReconciliationStatus.Passed, match.Band.Name + ". Kesin tahakkuk değildir.");
    }
}

public static class LodgingCeiling
{
    public static decimal FirstTenDays(decimal daily) => daily * 1.60m;

    public static (decimal Cap, decimal Payable, string Note) Assess(decimal daily, decimal? invoiceNightly, int nights, bool entitlementConfirmed)
    {
        var cap = FirstTenDays(daily);
        if (invoiceNightly is null || !entitlementConfirmed || nights < 0 || invoiceNightly < 0)
            return (cap, 0m, "Fatura veya hak sahipliği yok. Konaklama ödemesi oluşturulmadı.");
        var nightly = invoiceNightly.Value > cap ? cap : invoiceNightly.Value;
        return (cap, nightly * nights, "Belge, ilk 10 gün tavanı ile sınırlandı. Kesin tahakkuk değildir.");
    }
}

public sealed record PersonnelGroupInput(
    string GroupId,
    int Count,
    decimal Daily,
    int Days,
    decimal? DocumentedNightly,
    int Nights,
    bool EntitlementConfirmed);

public sealed record PersonnelRollup(
    decimal DailyTotal,
    decimal DocumentedLodging,
    decimal GrossFromInputs,
    decimal LegalLodging,
    bool Accepted,
    string Note);

public static class PersonnelRollupCalculator
{
    public static PersonnelRollup Roll(IReadOnlyList<PersonnelGroupInput> groups)
    {
        if (groups.Count == 0)
            return new PersonnelRollup(0, 0, 0, 0, false, "Personel grubu yok.");
        if (groups.Any(group => group.Count < 0 || group.Daily < 0 || group.Days < 0 || group.Nights < 0))
            return new PersonnelRollup(0, 0, 0, 0, false, "Negatif gider.");
        var seen = new HashSet<string>();
        foreach (var group in groups)
        {
            if (string.IsNullOrWhiteSpace(group.GroupId) || !seen.Add(group.GroupId))
                return new PersonnelRollup(0, 0, 0, 0, false, "Aynı personel grubu ikinci kez yazılamaz.");
        }
        decimal daily = 0, documented = 0, legal = 0;
        foreach (var group in groups)
        {
            daily += group.Daily * group.Days * group.Count;
            if (group.DocumentedNightly is decimal night)
                documented += night * group.Nights * group.Count;
            legal += LodgingCeiling.Assess(group.Daily, group.DocumentedNightly, group.Nights, group.EntitlementConfirmed).Payable * group.Count;
        }
        return new PersonnelRollup(daily, documented, daily + documented, legal, true, "Gündelik ve belgelenmiş konaklama girdisi ayrı. Yasal ödeme ancak fatura ve hak ile açılır.");
    }
}

public sealed record FuelStage(
    string StageId,
    decimal OutboundKilometers,
    decimal? ReturnKilometers,
    decimal? AmountPerKilometer,
    decimal? LitersPer100Km,
    decimal? PricePerLiter,
    decimal? ActualInvoice,
    FuelValuation Method);

public sealed record FuelRollup(decimal Estimate, decimal Actual, decimal IncludedInGrand, bool Accepted, string Note);

public static class FuelRollupCalculator
{
    public static FuelRollup Roll(IReadOnlyList<FuelStage> stages)
    {
        if (stages.Any(stage => stage.OutboundKilometers < 0 || stage.ReturnKilometers < 0 || stage.AmountPerKilometer < 0 || stage.ActualInvoice < 0))
            return new FuelRollup(0, 0, 0, false, "Negatif gider.");
        decimal estimate = 0, actual = 0;
        var estimateUsed = false;
        var actualUsed = false;
        var seen = new HashSet<string>();
        foreach (var stage in stages)
        {
            if (string.IsNullOrWhiteSpace(stage.StageId) || !seen.Add(stage.StageId))
                return new FuelRollup(0, 0, 0, false, "Aynı yakıt etabı ikinci kez yazılamaz.");
        }
        foreach (var stage in stages)
        {
            var distance = stage.OutboundKilometers + (stage.ReturnKilometers ?? 0m);
            if (stage.Method == FuelValuation.DocumentedActual)
            {
                if (stage.ActualInvoice is not decimal invoice)
                    return new FuelRollup(0, 0, 0, false, "Belgelenmiş yakıt tutarı yok.");
                actual += invoice;
                actualUsed = true;
            }
            else if (stage.Method == FuelValuation.PerKilometerAmount)
            {
                if (stage.AmountPerKilometer is not decimal rate)
                    return new FuelRollup(0, 0, 0, false, "Kilometre tutarı yok.");
                estimate += distance * rate;
                estimateUsed = true;
            }
            else
            {
                if (stage.LitersPer100Km is not decimal consumption || stage.PricePerLiter is not decimal price)
                    return new FuelRollup(0, 0, 0, false, "Tüketim veya litre fiyatı yok.");
                estimate += distance * (consumption / 100m) * price;
                estimateUsed = true;
            }
        }
        if (actualUsed && estimateUsed)
            return new FuelRollup(estimate, actual, actual, true, "Fatura genel toplamdadır. Tahmin ayrıca durur, toplama eklenmedi.");
        if (actualUsed)
            return new FuelRollup(0, actual, actual, true, "Belgelenmiş yakıt.");
        return new FuelRollup(estimate, 0, estimate, true, "Tahmini yakıt. Gerçekleşen fatura değildir.");
    }
}

public sealed record CategoryParticipation(
    string GroupId,
    string Category,
    ParticipationChoice Choice,
    string Reason,
    string SourceDocument,
    TransferVerification Verification);

public static class ParticipationRule
{
    public static bool CreatesPaymentObligation(CategoryParticipation participation) => false;
}

public sealed record AllocationPolicy(string Version, string Name, bool LegalBasisVerified, bool SimulationOnly);

public static class AllocationPolicies
{
    public static AllocationPolicy ExcelObserved { get; } = new("POL-EXCEL-GOZLEM", "Kurum Excel'inde görülen paylaşım", false, true);
    public static AllocationPolicy ExplicitArithmetic { get; } = new("POL-ACIK-PAY-1", "Açık payların aritmetiği", false, true);

    public static IReadOnlyList<AllocationPolicy> Shipped { get; } = [ExcelObserved, ExplicitArithmetic];
}

public sealed record BucketDraft(decimal Public, decimal Special, decimal Exception, decimal Unallocated, bool CanFinalize, string Note);

public static class VerifiedShareCalculator
{
    public static BucketDraft Place(decimal amount, TransferClass kind, AllocationPolicy policy)
    {
        if (amount < 0)
            return new BucketDraft(0, 0, 0, 0, false, "Negatif gider.");
        if (!policy.LegalBasisVerified || policy.SimulationOnly)
            return new BucketDraft(0, 0, 0, amount, false, "Politika simülasyondadır. Tutar dağıtılmadan durur.");
        return kind switch
        {
            TransferClass.State => new BucketDraft(amount, 0, 0, 0, false, "Devlet kovası. Katalogda doğrulanmış politika yoktur."),
            TransferClass.Special => new BucketDraft(0, amount, 0, 0, false, "Özel sevk kovası. Katalogda doğrulanmış politika yoktur."),
            TransferClass.StatutoryException => new BucketDraft(0, 0, amount, 0, false, "İstisna kovası ödeme şartını değiştirmez."),
            _ => new BucketDraft(0, 0, 0, amount, false, "Karma veya belirsiz kayıt dağıtılmadı.")
        };
    }
}

public sealed record DistributionResult(bool Accepted, decimal Assigned, decimal Remainder, FinancialReconciliationStatus Status, string Note);

public static class KurusDistribution
{
    public static DistributionResult Distribute(decimal pool, int parts, bool policyVerified)
    {
        if (parts <= 0)
            return new DistributionResult(false, 0, pool < 0 ? 0 : pool, FinancialReconciliationStatus.Failed, "Sıfır payda. Bölme yapılmadı.");
        if (pool < 0)
            return new DistributionResult(false, 0, 0, FinancialReconciliationStatus.Failed, "Negatif gider.");
        if (!policyVerified)
            return new DistributionResult(false, 0, pool, FinancialReconciliationStatus.PendingReview, "Doğrulanmış kuruş politikası yok. Fark bir kişiye eklenmedi.");
        var kurus = (long)decimal.Round(pool * 100m, 0, MidpointRounding.AwayFromZero);
        var each = kurus / parts;
        var remainder = (int)(kurus % parts);
        decimal assigned = 0;
        for (var i = 0; i < parts; i++)
            assigned += (each + (i < remainder ? 1 : 0)) / 100m;
        return new DistributionResult(true, assigned, pool - assigned, FinancialReconciliationStatus.Passed, "Doğrulanmış politikada paylar kuruş toplamına eşittir.");
    }
}

public sealed record CashMovements(decimal Advance, decimal Collected, decimal Refund, decimal Settlement);

public static class CashMovementRule
{
    public static decimal GrandUnchanged(decimal grand, CashMovements movements) => grand;
}

public sealed record IndependentCaseInput(
    IReadOnlyList<PersonnelGroupInput> Groups,
    IReadOnlyList<FuelStage> Stages,
    decimal? ReportedFuel,
    decimal? ReportedGrand,
    decimal? Distributed,
    bool StampShownInSource);

public sealed record IndependentCaseResult(
    decimal DailyTotal,
    decimal DocumentedLodging,
    decimal GrossFromInputs,
    decimal LegalLodging,
    decimal? Net,
    bool NetValidated,
    decimal EstimatedFuel,
    decimal ActualFuel,
    decimal FuelInGrand,
    decimal ArithmeticGrand,
    decimal? UnexplainedDifference,
    decimal? FuelGap,
    decimal? DistributionGap,
    FinancialReconciliationStatus Status,
    bool CanFinalize,
    CalculationLevel Level,
    string Note);

public static class IndependentTransferCalculator
{
    public static IndependentCaseResult Calculate(IndependentCaseInput input)
    {
        var people = PersonnelRollupCalculator.Roll(input.Groups);
        var fuel = FuelRollupCalculator.Roll(input.Stages);
        if (!people.Accepted || !fuel.Accepted)
        {
            return new IndependentCaseResult(0, 0, 0, 0, null, false, fuel.Estimate, fuel.Actual, 0, 0, null, null, null,
                FinancialReconciliationStatus.Failed, false, CalculationLevel.IndependentArithmetic, people.Accepted ? fuel.Note : people.Note);
        }
        var grand = people.GrossFromInputs + fuel.IncludedInGrand;
        decimal? documentGap = input.Distributed is decimal distributed && input.ReportedGrand is decimal reported && distributed != reported
            ? distributed - reported : null;
        decimal? fuelGap = input.ReportedFuel is decimal reportedFuel && reportedFuel != fuel.IncludedInGrand
            ? fuel.IncludedInGrand - reportedFuel : null;
        decimal? distributionGap = input.Distributed is decimal distributedAmount && distributedAmount != grand
            ? distributedAmount - grand : null;
        var status = documentGap is null && fuelGap is null && distributionGap is null
            ? FinancialReconciliationStatus.Passed
            : FinancialReconciliationStatus.Failed;
        var note = status == FinancialReconciliationStatus.Passed
            ? "Ham girdilerden üretildi. Kesin tahakkuk değildir."
            : "Belge toplamı, dağıtılan tutar ve bağımsız aritmetik ayrı ayrı duruyor. Fark yuvarlama kabul edilmedi ve bir kişiye yazılmadı.";
        return new IndependentCaseResult(
            people.DailyTotal,
            people.DocumentedLodging,
            people.GrossFromInputs,
            people.LegalLodging,
            null,
            false,
            fuel.Estimate,
            fuel.Actual,
            fuel.IncludedInGrand,
            grand,
            documentGap,
            fuelGap,
            distributionGap,
            status,
            false,
            CalculationLevel.IndependentArithmetic,
            note + (input.StampShownInSource
                ? " Kaynakta damga satırı var; net tutar bu hesapta doğrulanmadı."
                : " Kaynakta damga satırı yok. Net ödeme doğrulanmış sayılmaz."));
    }
}

public sealed record MaliStage(string Id, decimal Cost, int PublicGroups, int SpecialGroups);

public static class StageShareCalculator
{
    public static (decimal Public, decimal Special, bool Accepted, string Note) Split(IReadOnlyList<MaliStage> stages)
    {
        if (stages.Any(stage => stage.Cost < 0 || stage.PublicGroups < 0 || stage.SpecialGroups < 0))
            return (0, 0, false, "Negatif gider.");
        if (stages.Any(stage => stage.Cost > 0 && stage.PublicGroups + stage.SpecialGroups == 0))
            return (0, 0, false, "Sıfır payda. Bölme yapılmadı.");
        decimal publicSum = 0, specialSum = 0;
        foreach (var stage in stages)
        {
            var parts = stage.PublicGroups + stage.SpecialGroups;
            if (parts == 0)
                continue;
            var share = stage.Cost / parts;
            publicSum += share * stage.PublicGroups;
            specialSum += share * stage.SpecialGroups;
        }
        return (publicSum, specialSum, true, "Etap tutarı katılımcı sayısına bölündü. Bu, kurum belgesinin gözlenen yakıt payı değildir ve kesin tahakkuk değildir.");
    }
}

public static class DailyComparison
{
    public static string? Mismatch(decimal? excelDaily, decimal? tariffDaily)
    {
        if (excelDaily is null || tariffDaily is null || excelDaily == tariffDaily)
            return null;
        return "Excel yevmiyesi tarife tutarından farklı. Excel tutarı tarife yerine kullanılmadı.";
    }
}

public static class TransferCaseCatalog
{
    public static CalculationLevel Allocation001Level => CalculationLevel.DocumentReproduction;
}
