using Yoltah.Domain;
using Yoltah.RuleEngine;

namespace Yoltah.RuleEngineTests;

public class TransferFinanceTests
{
    private static readonly StampTariff Tariff = StampTariffCatalog.ReferenceDocumentAugust2026;

    [Fact]
    public void Personnel_001_matches_the_reference_arithmetic()
    {
        var result = PersonnelAllowanceCalculator.Calculate(new PersonnelAllowanceInput("PERSONNEL-001", 850m, 3, 1360m, 2, LodgingFunding.PaidToPersonnel, 0m), Tariff);
        Assert.Equal(2550m, result.DailyTotal);
        Assert.Equal(2720m, result.LodgingPaid);
        Assert.Equal(5270m, result.Gross);
        Assert.Equal(40.00m, result.Stamp);
        Assert.Equal(5230.00m, result.NetPayableNow);
        Assert.False(result.CanFinalize);
    }

    [Fact]
    public void Personnel_002_institution_lodging_is_not_paid_again()
    {
        var result = PersonnelAllowanceCalculator.Calculate(new PersonnelAllowanceInput("PERSONNEL-002", 850m, 3, 1360m, 2, LodgingFunding.ProvidedByInstitution, 0m), Tariff);
        Assert.Equal(0m, result.LodgingPaid);
        Assert.Equal(2550m, result.Gross);
        Assert.Equal(19.35m, result.Stamp);
        Assert.Equal(2530.65m, result.NetPayableNow);
    }

    [Fact]
    public void Personnel_003_group_totals_match_without_assuming_a_rank()
    {
        var drivers = Enumerable.Range(1, 2).Select(i => Line("SURUCU-" + i, LodgingFunding.PaidToPersonnel)).ToList();
        var escort = Enumerable.Range(1, 6).Select(i => Line("REFAKAT-" + i, LodgingFunding.PaidToPersonnel)).ToList();
        escort.Add(Line("REFAKAT-7", LodgingFunding.ProvidedByInstitution));
        Assert.Equal(10540m, drivers.Sum(x => x.Gross));
        Assert.Equal(80.00m, drivers.Sum(x => x.Stamp));
        Assert.Equal(10460.00m, drivers.Sum(x => x.NetPayableNow));
        Assert.Equal(34170m, escort.Sum(x => x.Gross));
        Assert.Equal(259.35m, escort.Sum(x => x.Stamp));
        Assert.Equal(33910.65m, escort.Sum(x => x.NetPayableNow));
        var all = drivers.Concat(escort).ToList();
        Assert.Equal(44710m, all.Sum(x => x.Gross));
        Assert.Equal(339.35m, all.Sum(x => x.Stamp));
        Assert.Equal(44370.65m, all.Sum(x => x.NetPayableNow));
        Assert.DoesNotContain(all, x => x.CanFinalize);
    }

    [Fact]
    public void Different_dailies_are_not_forced_to_850()
    {
        var low = PersonnelAllowanceCalculator.Calculate(new PersonnelAllowanceInput("A", 850m, 1, 0, 0, LodgingFunding.None, 0), Tariff);
        var high = PersonnelAllowanceCalculator.Calculate(new PersonnelAllowanceInput("B", 890m, 1, 0, 0, LodgingFunding.None, 0), Tariff);
        Assert.Equal(850m, low.Gross);
        Assert.Equal(890m, high.Gross);
        Assert.NotEqual(low.Stamp, high.Stamp);
    }

    [Fact]
    public void Missing_lodging_status_does_not_invent_a_payment()
    {
        var result = PersonnelAllowanceCalculator.Calculate(new PersonnelAllowanceInput("BOS", 850m, 3, 1360m, 2, LodgingFunding.Unspecified, 0), Tariff);
        Assert.Equal(0m, result.Gross);
        Assert.Contains("tahmin", result.Note);
    }

    [Fact]
    public void Stamp_on_settlement_does_not_tax_the_advance_again()
    {
        var full = StampDutyCalculator.Withhold(5270m, Tariff.Rate);
        var advance = StampDutyCalculator.Withhold(2550m, Tariff.Rate);
        var result = PersonnelAllowanceCalculator.Calculate(new PersonnelAllowanceInput("MAHSUP", 850m, 3, 1360m, 2, LodgingFunding.PaidToPersonnel, 2550m), Tariff);
        Assert.Equal(40.00m, full);
        Assert.Equal(19.35m, advance);
        Assert.Equal(20.64m, result.Stamp);
        Assert.NotEqual(full, advance + result.Stamp);
        Assert.False(result.CanFinalize);
    }

    [Fact]
    public void Allocation_001_observed_shares_reconcile_and_stay_closed()
    {
        const decimal fuel = 36154.75m;
        const decimal specialFuel = 31415.14m;
        const decimal stateFuel = 4739.61m;
        const decimal personnel = 44710m;
        var used = new HashSet<string>();
        var fuelSplit = ExpenseAllocationService.Explicit("YAKIT-REF", fuel, [new ShareInput("ozel", specialFuel), new ShareInput("devlet", stateFuel)], used);
        used.Add("YAKIT-REF");
        var again = ExpenseAllocationService.Explicit("YAKIT-REF", fuel, [new ShareInput("ozel", specialFuel), new ShareInput("devlet", stateFuel)], used);
        var personnelSplit = ExpenseAllocationService.EqualDraft("PERSONEL-REF", personnel, 5, used);
        Assert.True(fuelSplit.Accepted);
        Assert.False(again.Accepted);
        Assert.Equal(8942m, personnelSplit.Assigned / 5m);
        var check = TransferReconciliationService.Check(new ReconciliationInput(
            fuel, 0m, personnel, 0m, true, specialFuel, stateFuel, personnel, 0m, 0m, 0m));
        Assert.True(check.Consistent);
        Assert.False(check.CanFinalize);
        Assert.Equal(76125.14m, check.SpecialTotal);
        Assert.Equal(4739.61m, check.StateTotal);
        Assert.Equal(80864.75m, check.Grand);
    }

    [Fact]
    public void Only_state_and_only_special_pools_balance()
    {
        var stateOnly = TransferReconciliationService.Check(new ReconciliationInput(100m, 0, 0, 0, true, 0, 100m, 0, 0, 0, 0));
        var specialOnly = TransferReconciliationService.Check(new ReconciliationInput(100m, 0, 50m, 0, true, 100m, 0, 50m, 0, 0, 0));
        Assert.True(stateOnly.Consistent);
        Assert.Equal(0m, stateOnly.SpecialTotal);
        Assert.True(specialOnly.Consistent);
        Assert.Equal(0m, specialOnly.StateTotal);
    }

    [Fact]
    public void Zero_parts_does_not_divide()
    {
        var result = ExpenseAllocationService.EqualDraft("BOS", 100m, 0, new HashSet<string>());
        Assert.False(result.Accepted);
        Assert.Contains("Sıfır payda", result.Note);
    }

    [Fact]
    public void Shares_cannot_exceed_the_pool_or_go_negative()
    {
        var over = ExpenseAllocationService.Explicit("F-1", 10m, [new ShareInput("a", 11m)], new HashSet<string>());
        var negative = ExpenseAllocationService.Explicit("F-2", -1m, [new ShareInput("a", 0m)], new HashSet<string>());
        Assert.False(over.Accepted);
        Assert.False(negative.Accepted);
    }

    [Fact]
    public void Lodging_inside_allowance_cannot_be_added_again()
    {
        var result = TransferReconciliationService.Check(new ReconciliationInput(0, 0, 5270m, 2720m, true, 0, 0, 5270m, 0, 0, 0));
        Assert.False(result.Consistent);
    }

    [Fact]
    public void Stamp_is_not_added_on_top_of_the_grand_total()
    {
        var check = TransferReconciliationService.Check(new ReconciliationInput(36154.75m, 0, 44710m, 0, true, 31415.14m, 4739.61m, 44710m, 0, 0, 0));
        Assert.Equal(80864.75m, check.Grand);
        Assert.NotEqual(80864.75m + 339.35m, check.Grand);
    }

    [Fact]
    public void Twenty_five_liters_per_hundred_equals_a_quarter_liter_per_km()
    {
        Assert.Equal(0.25m, FuelExpenseCalculator.LitersPerKm(25m, FuelRateUnit.LitersPer100Km));
        Assert.Equal(0.25m, FuelExpenseCalculator.LitersPerKm(0.25m, FuelRateUnit.LitersPerKm));
    }

    [Fact]
    public void Round_trip_is_applied_only_when_requested()
    {
        var oneWay = FuelExpenseCalculator.Estimate(100m, 25m, FuelRateUnit.LitersPer100Km, 40m, false);
        var both = FuelExpenseCalculator.Estimate(100m, 25m, FuelRateUnit.LitersPer100Km, 40m, true);
        Assert.Equal(1000m, oneWay);
        Assert.Equal(2000m, both);
    }

    [Fact]
    public void Correction_draft_does_not_change_the_original_gross()
    {
        var original = new AllowanceSnapshot("K-1", 5270m, null);
        var draft = TransferCorrection.Draft(original, 2550m);
        Assert.Equal(5270m, original.Gross);
        Assert.Equal("K-1", draft.SupersedesId);
        Assert.Equal(2550m, draft.Gross);
    }

    [Fact]
    public void Reference_status_is_not_a_legal_approval()
    {
        var status = FinancialValidationService.Mark(observed: true, arithmetic: true, legal: false);
        Assert.True(status.HasFlag(TransferVerification.ObservedInDocument));
        Assert.True(status.HasFlag(TransferVerification.ArithmeticVerified));
        Assert.False(status.HasFlag(TransferVerification.LegalBasisVerified));
        Assert.True(status.HasFlag(TransferVerification.ClosedToFinalization));
        Assert.Contains("borç", FinancialValidationService.Describe(TransferClass.Special));
    }

    private static PersonnelAllowanceResult Line(string id, LodgingFunding lodging) =>
        PersonnelAllowanceCalculator.Calculate(new PersonnelAllowanceInput(id, 850m, 3, 1360m, 2, lodging, 0m), Tariff);
}
