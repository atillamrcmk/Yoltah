using Yoltah.Domain;
using Yoltah.RuleEngine;

namespace Yoltah.RuleEngineTests;

public class CollectiveTravelTests
{
    private static readonly DateTime Start = new(2026, 6, 1, 12, 0, 0);
    private static readonly DateTime End = new(2026, 6, 1, 21, 30, 0);

    [Fact]
    public void Same_day_window_is_two_thirds_under_article_39()
    {
        var slice = Assert.Single(Article39.Slice(Start, End));
        Assert.Equal(Ratio.TwoThirds, slice.Fraction);
    }

    [Fact]
    public void Specialist_sergeants_follow_the_2026_schedule_not_a_shared_jandarma_rate()
    {
        var result = CollectiveTravelCalculator.Calculate(Trip(Driver(verified: false)));
        var b = result.Lines.Single(line => line.Id == "B");
        var c = result.Lines.Single(line => line.Id == "C");
        var d = result.Lines.Single(line => line.Id == "D");
        Assert.Equal(870m, b.FullDaily);
        Assert.Equal(580.00m, b.LineRoundedDaily);
        Assert.Equal(850m, c.FullDaily);
        Assert.Equal(566.67m, c.LineRoundedDaily);
        Assert.Equal(566.67m, d.LineRoundedDaily);
        Assert.Equal(1713.34m, b.LineRoundedDaily + c.LineRoundedDaily + d.LineRoundedDaily);
        Assert.Null(result.LineRoundedGrand);
        Assert.Null(result.TotalRoundedGrand);
        Assert.Equal(1713.34m, result.CompletedLineSubtotal);
        Assert.False(result.CanFinalize);
        Assert.False(result.OfficialRoundingChosen);
    }

    [Fact]
    public void Missing_contract_does_not_invent_a_driver_daily()
    {
        var driver = CollectiveTravelCalculator.Calculate(Trip(Driver(verified: false))).Lines.Single(line => line.Id == "A");
        Assert.False(driver.Complete);
        Assert.Null(driver.FullDaily);
        Assert.Null(driver.LineTotal);
        Assert.Contains("doğrulanmadı", driver.Note);
    }

    [Fact]
    public void Verified_contract_exposes_both_rounding_totals()
    {
        var result = CollectiveTravelCalculator.Calculate(Trip(Driver(verified: true)));
        Assert.Equal(566.67m, result.Lines.Single(line => line.Id == "A").LineRoundedDaily);
        Assert.Equal(2280.01m, result.LineRoundedGrand);
        Assert.Equal(2280.00m, result.TotalRoundedGrand);
        Assert.NotEqual(result.LineRoundedGrand, result.TotalRoundedGrand);
        Assert.Null(result.CompletedLineSubtotal);
        Assert.False(result.OfficialRoundingChosen);
        Assert.False(result.CanFinalize);
    }

    [Fact]
    public void Jandarma_without_the_specialist_statute_is_not_calculated()
    {
        var person = new CollectivePerson("J", "Personel J", "Jandarma", EmploymentStatute.HariciKurum, true, 8, 2, 1400, null, false, 0, 0, 0);
        var line = CollectiveTravelCalculator.Calculate(new CollectiveTrip(Start, End, true, [person])).Lines.Single();
        Assert.False(line.Complete);
        Assert.Null(line.LineRoundedDaily);
        Assert.Contains("uzman erbaş", line.Note);
    }

    [Fact]
    public void Uzman_erbas_temporary_duty_uses_the_schedule_and_can_close_when_the_rest_is_verified()
    {
        var outcome = TemporaryDutyCalculator.Calculate(new TemporaryDutyInput
        {
            Statute = EmploymentStatute.UzmanErbas,
            KadroDerecesi = 1,
            AylikDerecesi = 1,
            EkGosterge = 3600,
            InsideMemuriyetMahalli = false,
            MemuriyetMahalliVerified = true,
            Departure = Start,
            Return = End,
            PriorDaysConfirmed = true,
            Tariffs = [VerifiedTariffs.Year2026()]
        });
        Assert.Equal(580_00, outcome.DailyKurus);
        Assert.True(outcome.CanFinalize);
        Assert.DoesNotContain(outcome.Findings, finding => finding.Message.Contains("4/B"));
    }

    [Fact]
    public void Missing_indicator_does_not_finalize_the_specialist()
    {
        var outcome = TemporaryDutyCalculator.Calculate(new TemporaryDutyInput
        {
            Statute = EmploymentStatute.UzmanErbas,
            KadroDerecesi = 0,
            AylikDerecesi = 0,
            EkGosterge = 3000,
            InsideMemuriyetMahalli = false,
            MemuriyetMahalliVerified = true,
            Departure = Start,
            Return = End,
            PriorDaysConfirmed = true,
            Tariffs = [VerifiedTariffs.Year2026()]
        });
        Assert.False(outcome.CanFinalize);
        Assert.Null(outcome.TotalKurus);
    }

    private static CollectiveTrip Trip(params CollectivePerson[] extra) =>
        new(Start, End, true, [Sergeant("B", 1, 3600), Sergeant("C", 8, 1400), Sergeant("D", 8, 1400), .. extra]);

    private static CollectivePerson Sergeant(string id, int degree, int ek) =>
        new(id, "Personel " + id, "Jandarma uzman çavuş", EmploymentStatute.UzmanErbas, true, degree, degree == 1 ? 2 : 2, ek, null, false, 0, 0, 0);

    private static CollectivePerson Driver(bool verified) =>
        new("A", "Personel A", "4/B sözleşmeli şoför", EmploymentStatute.Sozlesmeli4B, false, 12, 2, null, verified ? 850m : null, verified, 0, 0, 0);
}
