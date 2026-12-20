using Yoltah.Domain;
using Yoltah.RuleEngine;

namespace Yoltah.RuleEngineTests;

public class TransferIndependentTests
{
    [Fact]
    public void Allocation_001_stays_a_document_reproduction_case()
    {
        Assert.Equal(CalculationLevel.DocumentReproduction, TransferCaseCatalog.Allocation001Level);
    }

    [Fact]
    public void Reference_002_personnel_inputs_reproduce_the_sheet_arithmetic()
    {
        var roll = PersonnelRollupCalculator.Roll(ReferenceGroups());
        Assert.Equal(20460.00m, roll.DailyTotal);
        Assert.Equal(19920.00m, roll.DocumentedLodging);
        Assert.Equal(40380.00m, roll.GrossFromInputs);
        Assert.Equal(0m, roll.LegalLodging);
        Assert.True(roll.Accepted);
    }

    [Fact]
    public void Reference_002_fuel_is_kilometers_times_rate_not_the_printed_total()
    {
        var fuel = FuelRollupCalculator.Roll(ReferenceStages());
        Assert.Equal(20258.70m, fuel.Estimate);
        Assert.Equal(0m, fuel.Actual);
        Assert.Equal(20258.70m, fuel.IncludedInGrand);
        var changedReport = IndependentTransferCalculator.Calculate(ReferenceCase(reportedFuel: 1m));
        var hiddenReport = IndependentTransferCalculator.Calculate(ReferenceCase(reportedFuel: null));
        Assert.Equal(changedReport.EstimatedFuel, hiddenReport.EstimatedFuel);
    }

    [Fact]
    public void Reference_002_reconciliation_fails_and_is_not_called_rounding()
    {
        var result = IndependentTransferCalculator.Calculate(ReferenceCase(reportedFuel: 20251.60m));
        Assert.Equal(60638.70m, result.ArithmeticGrand);
        Assert.Equal(FinancialReconciliationStatus.Failed, result.Status);
        Assert.Equal(7.23m, result.UnexplainedDifference);
        Assert.Equal(7.10m, result.FuelGap);
        Assert.Equal(0.13m, result.DistributionGap);
        Assert.Equal(7.10m, result.EstimatedFuel - 20251.60m);
        Assert.False(result.CanFinalize);
        Assert.False(result.NetValidated);
        Assert.Null(result.Net);
        Assert.Equal(CalculationLevel.IndependentArithmetic, result.Level);
        Assert.Contains("kabul edilmedi", result.Note);
        Assert.Contains("bir kişiye yazılmadı", result.Note);
    }

    [Fact]
    public void Documented_1245_is_not_the_legal_lodging_cap()
    {
        Assert.Equal(1360m, LodgingCeiling.FirstTenDays(850m));
        Assert.Equal(1376m, LodgingCeiling.FirstTenDays(860m));
        Assert.Equal(1392m, LodgingCeiling.FirstTenDays(870m));
        Assert.Equal(1408m, LodgingCeiling.FirstTenDays(880m));
        Assert.Equal(1424m, LodgingCeiling.FirstTenDays(890m));
        var withoutRight = LodgingCeiling.Assess(850m, 1245m, 2, false);
        Assert.Equal(1360m, withoutRight.Cap);
        Assert.Equal(0m, withoutRight.Payable);
        var withRight = LodgingCeiling.Assess(850m, 1245m, 2, true);
        Assert.Equal(2490m, withRight.Payable);
        Assert.NotEqual(1245m, withoutRight.Cap);
    }

    [Fact]
    public void Indicator_3000_alone_does_not_assign_870()
    {
        var missing = DailyResolver.Resolve(false, null, 3000);
        Assert.Null(missing.Daily);
        Assert.Equal(FinancialReconciliationStatus.PendingReview, missing.Status);
        var degreeOnly = DailyResolver.Resolve(true, 8, 3000);
        Assert.Equal(850m, degreeOnly.Daily);
        Assert.NotEqual(870m, degreeOnly.Daily);
    }

    [Fact]
    public void Old_indicator_edges_are_rejected_on_a_2026_tariff()
    {
        var imported = TariffYearGuard.Inspect(new TariffImport(2026, "2026", [new TariffBandImport(3000, 5800, 870m)]));
        Assert.Contains(imported, item => item.Code == "TARIFE-ESKI-ARALIK" && !item.Accepted);
        var mixedYear = TariffYearGuard.Inspect(new TariffImport(2022, "2022 cetveli", [new TariffBandImport(null, null, 850m)]));
        Assert.Contains(mixedYear, item => item.Code == "TARIFE-YIL" && !item.Accepted);
        var oldSheet = TariffYearGuard.Inspect(new TariffImport(2022, "2022 cetveli", [new TariffBandImport(3000, 5800, 115m), new TariffBandImport(null, null, 100m)]));
        Assert.Contains(oldSheet, item => item.Accepted);
    }

    [Fact]
    public void State_only_special_only_and_mixed_do_not_finalize()
    {
        var policy = AllocationPolicies.ExcelObserved;
        var state = VerifiedShareCalculator.Place(100m, TransferClass.State, policy);
        var special = VerifiedShareCalculator.Place(100m, TransferClass.Special, policy);
        var mixed = VerifiedShareCalculator.Place(100m, TransferClass.Mixed, policy);
        Assert.Equal(100m, state.Unallocated);
        Assert.Equal(0m, state.Public);
        Assert.Equal(100m, special.Unallocated);
        Assert.Equal(100m, mixed.Unallocated);
        Assert.False(state.CanFinalize);
        Assert.False(special.CanFinalize);
        Assert.False(mixed.CanFinalize);
        Assert.DoesNotContain(AllocationPolicies.Shipped, item => item.LegalBasisVerified);
    }

    [Fact]
    public void Participation_choice_does_not_create_a_debt()
    {
        var choice = new CategoryParticipation("G-1", "Gündelik", ParticipationChoice.Included, "Etapa dahil", "REF-TRANSFER-002", TransferVerification.PendingInstitution);
        Assert.False(ParticipationRule.CreatesPaymentObligation(choice));
    }

    [Fact]
    public void Several_stages_keep_a_different_return_cost()
    {
        var fuel = FuelRollupCalculator.Roll(
        [
            new FuelStage("G", 100m, 40m, 11.55m, null, null, null, FuelValuation.PerKilometerAmount),
            new FuelStage("D", 10m, null, 11.55m, null, null, null, FuelValuation.PerKilometerAmount)
        ]);
        Assert.Equal(1732.50m, fuel.Estimate);
        Assert.NotEqual(200m * 11.55m, fuel.Estimate);
    }

    [Fact]
    public void Actual_fuel_and_estimate_are_not_added_together()
    {
        var fuel = FuelRollupCalculator.Roll(
        [
            new FuelStage("FATURA", 0m, null, null, null, null, 900m, FuelValuation.DocumentedActual),
            new FuelStage("TAHMIN", 100m, null, null, 25m, 40m, null, FuelValuation.ConsumptionAndPrice)
        ]);
        Assert.Equal(1000m, fuel.Estimate);
        Assert.Equal(900m, fuel.Actual);
        Assert.Equal(900m, fuel.IncludedInGrand);
        Assert.NotEqual(1900m, fuel.IncludedInGrand);
    }

    [Fact]
    public void Duplicate_personnel_group_is_rejected()
    {
        var groups = ReferenceGroups().ToList();
        groups.Add(groups[0]);
        var roll = PersonnelRollupCalculator.Roll(groups);
        Assert.False(roll.Accepted);
        Assert.Equal(0m, roll.GrossFromInputs);
    }

    [Fact]
    public void Zero_parts_and_unverified_rounding_leave_the_difference_visible()
    {
        var zero = KurusDistribution.Distribute(100m, 0, true);
        Assert.False(zero.Accepted);
        Assert.Equal(FinancialReconciliationStatus.Failed, zero.Status);
        var hidden = KurusDistribution.Distribute(10m, 3, false);
        Assert.Equal(0m, hidden.Assigned);
        Assert.Equal(10m, hidden.Remainder);
        Assert.Equal(FinancialReconciliationStatus.PendingReview, hidden.Status);
        var verified = KurusDistribution.Distribute(10m, 3, true);
        Assert.Equal(10.00m, verified.Assigned);
        Assert.Equal(0m, verified.Remainder);
    }

    [Fact]
    public void Refund_and_correction_do_not_rewrite_the_original_amount()
    {
        var grand = 60638.70m;
        var untouched = CashMovementRule.GrandUnchanged(grand, new CashMovements(100m, 80m, 15m, 20m));
        Assert.Equal(grand, untouched);
        var original = new AllowanceSnapshot("REF-002", 60631.60m, null);
        var draft = TransferCorrection.Draft(original, 60638.70m);
        Assert.Equal(60631.60m, original.Gross);
        Assert.Equal(60638.70m, draft.Gross);
        Assert.NotEqual(original.Gross, draft.Gross);
    }

    [Fact]
    public void Missing_degree_stays_pending()
    {
        var decision = DailyResolver.Resolve(true, null, 6400);
        Assert.Null(decision.Daily);
        Assert.Equal(FinancialReconciliationStatus.PendingReview, decision.Status);
    }

    [Fact]
    public void Stage_shares_come_from_participant_counts_not_from_the_printed_fuel_split()
    {
        var split = StageShareCalculator.Split(
        [
            new MaliStage("E1", 100m, 1, 1),
            new MaliStage("E2", 90m, 0, 3)
        ]);
        Assert.True(split.Accepted);
        Assert.Equal(50m, split.Public);
        Assert.Equal(140m, split.Special);
        Assert.NotEqual(31415.14m, split.Special);
        var blocked = StageShareCalculator.Split([new MaliStage("BOS", 10m, 0, 0)]);
        Assert.False(blocked.Accepted);
    }

    [Fact]
    public void Excel_daily_is_not_used_when_it_differs_from_the_tariff()
    {
        var driver = DailyResolver.Resolve(true, 4, null);
        var sergeant = DailyResolver.Resolve(true, 1, 3600);
        Assert.Equal(860m, driver.Daily);
        Assert.Equal(870m, sergeant.Daily);
        Assert.Null(DailyComparison.Mismatch(860m, driver.Daily));
        Assert.NotNull(DailyComparison.Mismatch(850m, driver.Daily));
    }

    [Fact]
    public void Zero_toll_does_not_divide()
    {
        var toll = ExpenseAllocationService.Explicit("HGS-0", 0m, [new ShareInput("kamu", 0m)], new HashSet<string>());
        Assert.True(toll.Accepted);
        Assert.Equal(0m, toll.Assigned);
        Assert.False(toll.CanFinalize);
    }

    private static List<PersonnelGroupInput> ReferenceGroups() =>
    [
        new("A", 2, 850m, 3, 1245m, 2, false),
        new("B", 1, 870m, 3, 1245m, 2, false),
        new("C", 5, 850m, 3, 1245m, 2, false)
    ];

    private static List<FuelStage> ReferenceStages() =>
    [
        new("S1", 800m, null, 11.55m, null, null, null, FuelValuation.PerKilometerAmount),
        new("S2", 600m, null, 11.55m, null, null, null, FuelValuation.PerKilometerAmount),
        new("S3", 300m, 54m, 11.55m, null, null, null, FuelValuation.PerKilometerAmount)
    ];

    private static IndependentCaseInput ReferenceCase(decimal? reportedFuel) => new(
        ReferenceGroups(),
        ReferenceStages(),
        reportedFuel,
        60631.60m,
        60638.83m,
        false);
}
