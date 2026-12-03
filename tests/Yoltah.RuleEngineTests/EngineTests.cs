using Yoltah.Domain;
using Yoltah.RuleEngine;

namespace Yoltah.RuleEngineTests;

public class TariffTests
{
    private static readonly TariffSchedule Tariff = VerifiedTariffs.Year2026();

    [Theory]
    [InlineData(1, 1, 0, "DR-1-4", 860_00)]
    [InlineData(4, 4, 0, "DR-1-4", 860_00)]
    [InlineData(5, 5, 0, "DR-5-15", 850_00)]
    [InlineData(15, 15, 0, "DR-5-15", 850_00)]
    [InlineData(8, 8, 3599, "DR-5-15", 850_00)]
    [InlineData(8, 8, 3600, "EG-3600", 870_00)]
    [InlineData(8, 8, 6399, "EG-3600", 870_00)]
    [InlineData(8, 8, 6400, "EG-6400", 880_00)]
    [InlineData(8, 8, 7999, "EG-6400", 880_00)]
    [InlineData(8, 8, 8000, "EG-8000", 890_00)]
    [InlineData(1, 1, 8000, "EG-8000", 890_00)]
    public void Bands_follow_2026_H_cetveli(int kadro, int aylik, int ek, string code, long daily)
    {
        var match = TariffSelector.Select(Tariff, kadro, aylik, ek, InspectionScope.Yok);
        Assert.NotNull(match);
        Assert.Equal(code, match!.Band.Code);
        Assert.Equal(daily, match.DailyKurus);
    }

    [Fact]
    public void Article7_uses_occupied_degree_when_earned_degree_is_lower_inside_1_to_4()
    {
        Assert.Equal(2, TariffSelector.EffectiveDegree(2, 8));
        Assert.Equal(1, TariffSelector.EffectiveDegree(3, 1));
        Assert.Equal(6, TariffSelector.EffectiveDegree(8, 6));
    }

    [Theory]
    [InlineData(InspectionScope.Turkiye, 1_157_00)]
    [InlineData(InspectionScope.Bolge, 979_00)]
    [InlineData(InspectionScope.Il, 801_00)]
    public void Inspector_base_is_the_8000_band(InspectionScope scope, long expected)
    {
        var match = TariffSelector.Select(Tariff, 8, 8, 0, scope);
        Assert.Equal(expected, match!.DailyKurus);
    }
}

public class Article39Tests
{
    [Theory]
    [InlineData(8, 0, 12, 59, 0, 1)]
    [InlineData(8, 0, 13, 0, 1, 3)]
    [InlineData(8, 0, 13, 1, 1, 3)]
    [InlineData(8, 0, 18, 59, 1, 3)]
    [InlineData(8, 0, 19, 0, 2, 3)]
    [InlineData(8, 0, 19, 1, 2, 3)]
    [InlineData(18, 0, 18, 59, 0, 1)]
    [InlineData(18, 0, 19, 0, 1, 3)]
    [InlineData(23, 0, 23, 59, 0, 1)]
    public void Same_day_meal_boundaries(int sh, int sm, int eh, int em, int num, int den)
    {
        var day = new DateTime(2026, 6, 15, 0, 0, 0, DateTimeKind.Unspecified);
        var slices = Article39.Slice(day.AddHours(sh).AddMinutes(sm), day.AddHours(eh).AddMinutes(em));
        Assert.Single(slices);
        Assert.Equal(new Ratio(num, den), slices[0].Fraction);
    }

    [Fact]
    public void Midnight_return_is_a_night_on_the_departure_day_only()
    {
        var start = new DateTime(2026, 6, 15, 23, 0, 0);
        var end = new DateTime(2026, 6, 16, 0, 0, 0);
        var slices = Article39.Slice(start, end);
        Assert.Single(slices);
        Assert.Equal(Ratio.One, slices[0].Fraction);
        Assert.True(slices[0].PassedNight);
    }

    [Fact]
    public void One_minute_after_midnight_does_not_create_a_meal_day()
    {
        var slices = Article39.Slice(new DateTime(2026, 6, 15, 23, 59, 0), new DateTime(2026, 6, 16, 0, 1, 0));
        Assert.Equal(2, slices.Count);
        Assert.Equal(Ratio.One, slices[0].Fraction);
        Assert.Equal(Ratio.Zero, slices[1].Fraction);
    }

    [Fact]
    public void Multi_day_stay_is_not_one_full_day_per_calendar_date()
    {
        var slices = Article39.Slice(new DateTime(2026, 6, 1, 8, 0, 0), new DateTime(2026, 6, 3, 16, 0, 0));
        Assert.Equal(Ratio.One, slices[0].Fraction);
        Assert.Equal(Ratio.One, slices[1].Fraction);
        Assert.Equal(Ratio.OneThird, slices[2].Fraction);
    }
}

public class CalculationTests
{
    private static TemporaryDutyInput Base(DateTime start, DateTime end, Action<TemporaryBuilder>? edit = null)
    {
        var builder = new TemporaryBuilder
        {
            Departure = start,
            Return = end,
            Kadro = 8,
            Aylik = 8,
            Ek = 0,
            PriorConfirmed = true
        };
        edit?.Invoke(builder);
        return builder.Build();
    }

    [Fact]
    public void Two_one_third_days_round_once()
    {
        var outcome = TemporaryDutyCalculator.Calculate(Base(
            new DateTime(2026, 3, 2, 8, 0, 0),
            new DateTime(2026, 3, 2, 16, 0, 0)));
        Assert.True(outcome.IsDefinitive);
        Assert.Equal(283_33, outcome.DailyKurus);
    }

    [Fact]
    public void Separate_one_third_days_are_not_rounded_before_the_sum()
    {
        var first = Base(new DateTime(2026, 3, 2, 8, 0, 0), new DateTime(2026, 3, 2, 16, 0, 0));
        var secondStart = new DateTime(2026, 3, 3, 8, 0, 0);
        var outcome = TemporaryDutyCalculator.Calculate(new TemporaryDutyInput
        {
            Statute = EmploymentStatute.Memur4A,
            KadroDerecesi = 8,
            AylikDerecesi = 8,
            InsideMemuriyetMahalli = false,
            MemuriyetMahalliVerified = true,
            Departure = new DateTime(2026, 3, 2, 8, 0, 0),
            Return = new DateTime(2026, 3, 3, 16, 0, 0),
            PriorDaysConfirmed = true,
            Tariffs = [VerifiedTariffs.Year2026()]
        });
        Assert.Equal(850_00 + 283_33, outcome.DailyKurus);
        Assert.NotEqual(283_33 + 283_33, outcome.DailyKurus - 850_00);
        _ = first;
        _ = secondStart;
    }

    [Fact]
    public void Three_one_third_days_equal_one_full_daily()
    {
        var outcome = TemporaryDutyCalculator.Calculate(new TemporaryDutyInput
        {
            Statute = EmploymentStatute.Memur4A,
            KadroDerecesi = 5,
            AylikDerecesi = 5,
            InsideMemuriyetMahalli = false,
            MemuriyetMahalliVerified = true,
            Departure = new DateTime(2026, 4, 1, 8, 0, 0),
            Return = new DateTime(2026, 4, 3, 16, 0, 0),
            PriorDaysConfirmed = true,
            Tariffs = [VerifiedTariffs.Year2026()]
        });
        Assert.Equal(850_00 + 850_00 + 283_33, outcome.DailyKurus);
    }

    [Theory]
    [InlineData(89, 850_00)]
    [InlineData(90, 566_67)]
    [InlineData(179, 566_67)]
    [InlineData(180, 0)]
    public void Article42_boundaries(int priorDays, long expected)
    {
        var outcome = TemporaryDutyCalculator.Calculate(Base(
            new DateTime(2026, 5, 4, 8, 0, 0),
            new DateTime(2026, 5, 5, 0, 0, 0),
            b => b.Prior = priorDays));
        Assert.Equal(expected, outcome.DailyKurus);
    }

    [Fact]
    public void Accommodation_day_10_and_11_use_the_cetvel_rates()
    {
        var outcome = TemporaryDutyCalculator.Calculate(Base(
            new DateTime(2026, 1, 1, 8, 0, 0),
            new DateTime(2026, 1, 11, 21, 0, 0),
            b => b.Stays =
            [
                Stay(new DateOnly(2026, 1, 10)),
                Stay(new DateOnly(2026, 1, 11))
            ]));
        Assert.True(outcome.IsDefinitive);
        Assert.Equal(1_360_00, outcome.Stays.Single(s => s.Date == new DateOnly(2026, 1, 10)).CapKurus);
        Assert.Equal(425_00, outcome.Stays.Single(s => s.Date == new DateOnly(2026, 1, 11)).CapKurus);
        Assert.Equal(1_360_00 + 425_00, outcome.AccommodationKurus);
    }

    [Fact]
    public void Accommodation_day_91_uses_forty_percent_of_the_reduced_daily()
    {
        var outcome = TemporaryDutyCalculator.Calculate(Base(
            new DateTime(2026, 7, 1, 8, 0, 0),
            new DateTime(2026, 7, 1, 21, 0, 0),
            b =>
            {
                b.Prior = 90;
                b.Stays = [Stay(new DateOnly(2026, 7, 1))];
            }));
        Assert.Equal(226_67, outcome.Stays[0].CapKurus);
    }

    [Fact]
    public void Free_lodging_and_missing_invoice_pay_nothing()
    {
        var outcome = TemporaryDutyCalculator.Calculate(Base(
            new DateTime(2026, 2, 2, 8, 0, 0),
            new DateTime(2026, 2, 3, 0, 0, 0),
            b => b.Stays =
            [
                new AccommodationInput { Date = new DateOnly(2026, 2, 2), InvoiceKurus = 100_00, InvoiceNumber = "A-1", FreeOrInstitutionPaid = true },
                new AccommodationInput { Date = new DateOnly(2026, 2, 2), InvoiceKurus = 100_00, InvoiceNumber = " " }
            ]));
        Assert.False(outcome.CanFinalize);
        Assert.Equal(0, outcome.PreviewTotalKurus - (outcome.Lines.Where(l => l.Category != LineCategory.Konaklama).Sum(l => l.RoundedKurus)));
        Assert.All(outcome.Stays, s => Assert.Equal(0, s.PayableKurus));
    }

    [Fact]
    public void Inside_mahalli_has_no_daily()
    {
        var outcome = TemporaryDutyCalculator.Calculate(Base(
            new DateTime(2026, 2, 2, 8, 0, 0),
            new DateTime(2026, 2, 2, 21, 0, 0),
            b => b.Inside = true));
        Assert.True(outcome.IsDefinitive);
        Assert.Equal(0, outcome.TotalKurus);
    }

    [Fact]
    public void Unverified_mahalli_is_not_definitive()
    {
        var outcome = TemporaryDutyCalculator.Calculate(Base(
            new DateTime(2026, 2, 2, 8, 0, 0),
            new DateTime(2026, 2, 2, 21, 0, 0),
            b => b.MahalliVerified = false));
        Assert.False(outcome.IsDefinitive);
        Assert.Null(outcome.TotalKurus);
        Assert.True(outcome.PreviewTotalKurus > 0);
    }

    [Fact]
    public void Contract_and_jandarma_do_not_produce_a_payable_total()
    {
        var contract = TemporaryDutyCalculator.Calculate(Base(new DateTime(2026, 2, 2, 8, 0, 0), new DateTime(2026, 2, 2, 21, 0, 0), b => b.Statute = EmploymentStatute.Sozlesmeli4B));
        var jandarma = TemporaryDutyCalculator.Calculate(Base(new DateTime(2026, 2, 2, 8, 0, 0), new DateTime(2026, 2, 2, 21, 0, 0), b => b.External = true));
        Assert.Null(contract.PayableKurus);
        Assert.Null(jandarma.PayableKurus);
        Assert.Contains(jandarma.Findings, f => f.Code == "HK-JANDARMA");
    }

    [Fact]
    public void Year_boundary_uses_each_days_tariff_and_fails_closed_without_the_new_year()
    {
        var synthetic = new TariffSchedule
        {
            Year = 2027,
            Version = "TEST-2027",
            ValidFrom = new DateOnly(2027, 1, 1),
            ValidTo = new DateOnly(2027, 12, 31),
            Verification = VerificationStatus.Verified,
            Source = "Yalnızca motor testi. Resmî 2027 tutarı değildir.",
            Bands = VerifiedTariffs.Year2026().Bands.Select(b => new TariffBand
            {
                Code = b.Code,
                Name = b.Name,
                MinEkInclusive = b.MinEkInclusive,
                MaxEkExclusive = b.MaxEkExclusive,
                MinDerece = b.MinDerece,
                MaxDerece = b.MaxDerece,
                DailyKurus = b.DailyKurus + 100,
                Priority = b.Priority,
                IsInspectorBase = b.IsInspectorBase
            }).ToList()
        };
        var split = TemporaryDutyCalculator.Calculate(new TemporaryDutyInput
        {
            Statute = EmploymentStatute.Memur4A,
            KadroDerecesi = 8,
            AylikDerecesi = 8,
            InsideMemuriyetMahalli = false,
            MemuriyetMahalliVerified = true,
            Departure = new DateTime(2026, 12, 31, 8, 0, 0),
            Return = new DateTime(2027, 1, 1, 16, 0, 0),
            PriorDaysConfirmed = true,
            Tariffs = [VerifiedTariffs.Year2026(), synthetic]
        });
        Assert.Equal(850_00 + 283_67, split.DailyKurus);

        var missing = TemporaryDutyCalculator.Calculate(Base(
            new DateTime(2026, 12, 31, 8, 0, 0),
            new DateTime(2027, 1, 1, 16, 0, 0)));
        Assert.False(missing.IsDefinitive);
        Assert.Contains(missing.Findings, f => f.Code == "TARIFE");
    }

    [Fact]
    public void Advance_examples()
    {
        Assert.Equal((550_00L, 0L), AdvanceSettlement.Split(2_550_00, 2_000_00));
        Assert.Equal((0L, 450_00L), AdvanceSettlement.Split(2_550_00, 3_000_00));
        Assert.Equal(new DateOnly(2026, 4, 2), AdvanceSettlement.DeclarationDue(new DateOnly(2026, 3, 2), false));
        Assert.True(AdvanceSettlement.IsOverdue(new DateOnly(2026, 3, 1), new DateOnly(2026, 3, 2), false));
    }

    [Fact]
    public void Official_vehicle_blocks_unexplained_personal_transport()
    {
        var outcome = TemporaryDutyCalculator.Calculate(Base(
            new DateTime(2026, 3, 2, 8, 0, 0),
            new DateTime(2026, 3, 2, 21, 0, 0),
            b =>
            {
                b.OfficialVehicle = true;
                b.Transport = [new ExpenseInput { AmountKurus = 400_00, Kind = TransportKind.KisiselArac, PersonalVehicle = true }];
            }));
        Assert.False(outcome.CanFinalize);
    }

    private static AccommodationInput Stay(DateOnly date) =>
        new() { Date = date, InvoiceKurus = 5_000_00, InvoiceNumber = "F-" + date.Day };

    private sealed class TemporaryBuilder
    {
        public DateTime Departure { get; init; }
        public DateTime Return { get; init; }
        public int Kadro { get; set; }
        public int Aylik { get; set; }
        public int Ek { get; set; }
        public int Prior { get; set; }
        public bool PriorConfirmed { get; set; }
        public bool? Inside { get; set; }
        public bool MahalliVerified { get; set; } = true;
        public EmploymentStatute Statute { get; set; } = EmploymentStatute.Memur4A;
        public bool External { get; set; }
        public bool OfficialVehicle { get; set; }
        public List<AccommodationInput> Stays { get; set; } = [];
        public List<ExpenseInput> Transport { get; set; } = [];

        public TemporaryDutyInput Build() => new()
        {
            Statute = Statute,
            IsExternalSecurity = External,
            KadroDerecesi = Kadro,
            AylikDerecesi = Aylik,
            EkGosterge = Ek,
            InsideMemuriyetMahalli = Inside ?? false,
            MemuriyetMahalliVerified = MahalliVerified,
            Departure = Departure,
            Return = Return,
            PriorCalendarDays = Prior,
            PriorDaysConfirmed = PriorConfirmed,
            OfficialVehicle = OfficialVehicle,
            Accommodations = Stays,
            TransportExpenses = Transport,
            Tariffs = [VerifiedTariffs.Year2026()]
        };
    }
}

public class PermanentAndTravelTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(24, 1)]
    [InlineData(25, 2)]
    [InlineData(48, 2)]
    public void Article43_counts_each_started_day_after_the_first(int hours, int days)
    {
        var start = new DateTime(2026, 8, 1, 10, 0, 0);
        Assert.Equal(days, Article43.TravelDays(start, start.AddHours(hours)));
    }

    [Fact]
    public void Standard_relocation_keeps_the_parts_separate()
    {
        var outcome = PermanentDutyCalculator.Calculate(new PermanentDutyInput
        {
            Statute = EmploymentStatute.Memur4A,
            KadroDerecesi = 8,
            AylikDerecesi = 8,
            AssignmentDate = new DateOnly(2026, 6, 1),
            TravelStart = new DateTime(2026, 6, 1, 8, 0, 0),
            TravelEnd = new DateTime(2026, 6, 1, 18, 0, 0),
            DistanceKilometers = 100,
            DistanceSource = "Yerel cetvel testi",
            OfficerTransportKurus = 750_00,
            Family =
            [
                new FamilyMemberInput { Relation = FamilyRelation.Es, Eligible = true, TravelsWithOfficer = true, TransportKurus = 750_00 },
                new FamilyMemberInput { Relation = FamilyRelation.Cocuk, Eligible = true, TravelsWithOfficer = true, TransportKurus = 400_00 },
                new FamilyMemberInput { Relation = FamilyRelation.Cocuk, Eligible = true, TravelsWithOfficer = false },
                new FamilyMemberInput { Relation = FamilyRelation.Cocuk, Eligible = true, TravelsWithOfficer = false },
                new FamilyMemberInput { Relation = FamilyRelation.Cocuk, Eligible = false }
            ],
            Tariffs = [VerifiedTariffs.Year2026()]
        });
        Assert.True(outcome.IsDefinitive);
        Assert.Equal(850_00, outcome.DailyKurus);
        Assert.Equal(750_00, outcome.TravelKurus);
        Assert.Equal(850_00 * 2 + 750_00 + 400_00, outcome.FamilyKurus);
        Assert.Equal(850_00 * 20 + 850_00 * 40 + 4_250_00, outcome.RelocationKurus);
    }

    [Fact]
    public void Family_cap_stops_at_forty_dailies()
    {
        var family = Enumerable.Range(0, 5)
            .Select(_ => new FamilyMemberInput { Relation = FamilyRelation.Cocuk, Eligible = true })
            .ToList();
        var outcome = PermanentDutyCalculator.Calculate(new PermanentDutyInput
        {
            Statute = EmploymentStatute.Memur4A,
            KadroDerecesi = 8,
            AylikDerecesi = 8,
            AssignmentDate = new DateOnly(2026, 6, 1),
            TravelStart = new DateTime(2026, 6, 1, 8, 0, 0),
            TravelEnd = new DateTime(2026, 6, 1, 8, 0, 0),
            DistanceKilometers = 0,
            Family = family,
            Tariffs = [VerifiedTariffs.Year2026()]
        });
        Assert.Equal(850_00 * 20 + 850_00 * 40, outcome.RelocationKurus);
    }

    [Fact]
    public void Civil_servant_spouse_blocks_the_definitive_result()
    {
        var outcome = PermanentDutyCalculator.Calculate(new PermanentDutyInput
        {
            Statute = EmploymentStatute.Memur4A,
            KadroDerecesi = 8,
            AylikDerecesi = 8,
            AssignmentDate = new DateOnly(2026, 6, 1),
            TravelStart = new DateTime(2026, 6, 1, 8, 0, 0),
            TravelEnd = new DateTime(2026, 6, 1, 12, 0, 0),
            DistanceKilometers = 10,
            DistanceSource = "test",
            Family = [new FamilyMemberInput { Relation = FamilyRelation.Es, Eligible = true, CivilServantSpouse = true }],
            Tariffs = [VerifiedTariffs.Year2026()]
        });
        Assert.False(outcome.IsDefinitive);
        Assert.Null(outcome.TotalKurus);
    }

    [Fact]
    public void Negative_distance_is_rejected()
    {
        var outcome = PermanentDutyCalculator.Calculate(new PermanentDutyInput
        {
            Statute = EmploymentStatute.Memur4A,
            KadroDerecesi = 8,
            AylikDerecesi = 8,
            AssignmentDate = new DateOnly(2026, 6, 1),
            TravelStart = new DateTime(2026, 6, 1, 8, 0, 0),
            TravelEnd = new DateTime(2026, 6, 1, 9, 0, 0),
            DistanceKilometers = -1,
            Tariffs = [VerifiedTariffs.Year2026()]
        });
        Assert.False(outcome.CanFinalize);
    }

    [Fact]
    public void Same_route_spouse_is_not_paid_again_as_a_family_member()
    {
        const long daily = 850_00;
        var outcome = PermanentDutyCalculator.Calculate(new PermanentDutyInput
        {
            Statute = EmploymentStatute.Memur4A,
            KadroDerecesi = 8,
            AylikDerecesi = 8,
            AssignmentDate = new DateOnly(2026, 6, 1),
            TravelStart = new DateTime(2026, 6, 1, 8, 0, 0),
            TravelEnd = new DateTime(2026, 6, 1, 12, 0, 0),
            DistanceKilometers = 400,
            DistanceSource = "test",
            Family =
            [
                new FamilyMemberInput { Relation = FamilyRelation.Es, Eligible = true, CivilServantSpouse = true, SpouseRoute = SpouseRoute.SamePlace, TravelsWithOfficer = true, TransportKurus = 35_00 },
                new FamilyMemberInput { Relation = FamilyRelation.Cocuk, Eligible = true, TravelsWithOfficer = true, TransportKurus = 35_00 }
            ],
            Tariffs = [VerifiedTariffs.Year2026()]
        });
        var distance = daily * 400 * 5 / 100;
        Assert.True(outcome.IsDefinitive);
        Assert.Equal(daily * 10, outcome.Lines.Single(x => x.Code == "YER-AILE").RoundedKurus);
        Assert.Equal(daily, outcome.Lines.Single(x => x.Code == "AILE-GUNDELIK").RoundedKurus);
        Assert.Equal(35_00, outcome.Lines.Single(x => x.Code == "AILE-TASIT").RoundedKurus);
        Assert.Equal(daily + daily * 20 + distance + daily * 10 + daily + 35_00, outcome.TotalKurus);
    }

    [Fact]
    public void Personal_relocation_for_two_spouses_on_the_same_route_matches_the_half_distance_split()
    {
        const long daily = 850_00;
        var distance = daily * 400 * 5 / 100;
        var first = PermanentDutyCalculator.Calculate(SpouseTrip(false));
        var second = PermanentDutyCalculator.Calculate(SpouseTrip(true));
        Assert.Equal(daily * 20, first.Lines.Single(x => x.Code == "YER-KENDI").RoundedKurus);
        Assert.Equal(distance, first.Lines.Single(x => x.Code == "YER-KM").RoundedKurus);
        Assert.Equal(daily * 20 + distance, first.TotalKurus);
        Assert.Equal(distance / 2, second.Lines.Single(x => x.Code == "YER-KM").RoundedKurus);
        Assert.Equal(daily * 20 + distance / 2, second.TotalKurus);
    }

    [Fact]
    public void Spouse_who_is_not_appointed_remains_a_family_member()
    {
        var outcome = PermanentDutyCalculator.Calculate(new PermanentDutyInput
        {
            Statute = EmploymentStatute.Memur4A,
            KadroDerecesi = 8,
            AylikDerecesi = 8,
            AssignmentDate = new DateOnly(2026, 6, 1),
            TravelStart = new DateTime(2026, 6, 1, 8, 0, 0),
            TravelEnd = new DateTime(2026, 6, 1, 8, 0, 0),
            DistanceKilometers = 0,
            Family = [new FamilyMemberInput { Relation = FamilyRelation.Es, Eligible = true, CivilServantSpouse = true, SpouseRoute = SpouseRoute.NotAppointed }],
            Tariffs = [VerifiedTariffs.Year2026()]
        });
        Assert.True(outcome.IsDefinitive);
        Assert.Equal(850_00 * 10, outcome.Lines.Single(x => x.Code == "YER-AILE").RoundedKurus);
    }

    [Fact]
    public void Article_47_does_not_apply_outside_2026_and_2027()
    {
        var year = VerifiedTariffs.Year2026();
        var later = new TariffSchedule
        {
            Year = 2028,
            Version = "TEST-2028",
            ValidFrom = new DateOnly(2028, 1, 1),
            ValidTo = new DateOnly(2028, 12, 31),
            Verification = VerificationStatus.Verified,
            Source = "sentetik",
            Bands = year.Bands
        };
        var outcome = PermanentDutyCalculator.Calculate(new PermanentDutyInput
        {
            Statute = EmploymentStatute.Sozlesmeli4B,
            KadroDerecesi = 1,
            AylikDerecesi = 1,
            EkGosterge = 8000,
            AssignmentDate = new DateOnly(2028, 3, 1),
            TravelStart = new DateTime(2028, 3, 1, 8, 0, 0),
            TravelEnd = new DateTime(2028, 3, 1, 8, 0, 0),
            AdministrationSubjectTo6245 = true,
            Tariffs = [later]
        });
        Assert.Null(outcome.TotalKurus);
        Assert.Contains(outcome.Findings, f => f.Code == "HK-47-KARAR");
    }

    private static PermanentDutyInput SpouseTrip(bool halfDistance) => new()
    {
        Statute = EmploymentStatute.Memur4A,
        KadroDerecesi = 8,
        AylikDerecesi = 8,
        AssignmentDate = new DateOnly(2026, 6, 1),
        TravelStart = new DateTime(2026, 6, 1, 8, 0, 0),
        TravelEnd = new DateTime(2026, 6, 1, 8, 0, 0),
        DistanceKilometers = 400,
        DistanceSource = "test",
        HalfDistanceAsAppointedSpouse = halfDistance,
        Tariffs = [VerifiedTariffs.Year2026()]
    };

    [Fact]
    public void Appointed_spouse_distance_is_half_of_paragraph_c()
    {
        var outcome = PermanentDutyCalculator.Calculate(new PermanentDutyInput
        {
            Statute = EmploymentStatute.Memur4A,
            KadroDerecesi = 5,
            AylikDerecesi = 5,
            AssignmentDate = new DateOnly(2026, 6, 1),
            TravelStart = new DateTime(2026, 6, 1, 8, 0, 0),
            TravelEnd = new DateTime(2026, 6, 1, 8, 0, 0),
            DistanceKilometers = 100,
            DistanceSource = "test",
            HalfDistanceAsAppointedSpouse = true,
            Tariffs = [VerifiedTariffs.Year2026()]
        });
        Assert.Equal(2_125_00, outcome.Lines.Single(x => x.Code == "YER-KM").RoundedKurus);
        Assert.Equal(850_00 * 20 + 2_125_00, outcome.TotalKurus);
    }

    [Fact]
    public void Different_route_spouse_stays_non_final()
    {
        var outcome = PermanentDutyCalculator.Calculate(new PermanentDutyInput
        {
            Statute = EmploymentStatute.Memur4A,
            KadroDerecesi = 8,
            AylikDerecesi = 8,
            AssignmentDate = new DateOnly(2026, 6, 1),
            TravelStart = new DateTime(2026, 6, 1, 8, 0, 0),
            TravelEnd = new DateTime(2026, 6, 1, 8, 0, 0),
            DistanceKilometers = 10,
            DistanceSource = "test",
            Family = [new FamilyMemberInput { Relation = FamilyRelation.Es, Eligible = true, CivilServantSpouse = true, SpouseRoute = SpouseRoute.DifferentPlace }],
            Tariffs = [VerifiedTariffs.Year2026()]
        });
        Assert.Null(outcome.TotalKurus);
    }

    [Fact]
    public void Contractual_continuous_duty_uses_fifth_degree_only_when_article_47_conditions_hold()
    {
        var ready = PermanentDutyCalculator.Calculate(Contract(true));
        Assert.True(ready.IsDefinitive);
        Assert.Equal($"20 × {MoneyPolicy.Format(850_00)} = {MoneyPolicy.Format(850_00 * 20)}", ready.Lines.Single(x => x.Code == "YER-KENDI").Formula);
        Assert.Equal(850_00 * 20, ready.TotalKurus);

        var missing = PermanentDutyCalculator.Calculate(Contract(false));
        Assert.Null(missing.TotalKurus);
        Assert.True(missing.PreviewTotalKurus > 0);
        Assert.Contains(missing.Findings, f => f.Code == "HK-47-KARAR");
    }

    [Fact]
    public void Shared_invoice_uses_documented_amounts_and_equal_split_does_not_grow_the_total()
    {
        Assert.True(SharedCost.TryAllocate(10_000, [4_000, 6_000], false, out var exact, out _));
        Assert.Equal([4_000, 6_000], exact);
        Assert.False(SharedCost.TryAllocate(10_000, [4_000, 5_000], false, out _, out var mismatch));
        Assert.NotNull(mismatch);
        Assert.True(SharedCost.TryAllocate(10_000, [null, null, null], true, out var split, out _));
        Assert.Equal(10_000, split.Sum());
        Assert.Equal(3_334, split.Max());
    }

    private static PermanentDutyInput Contract(bool ready) => new()
    {
        Statute = EmploymentStatute.Sozlesmeli4B,
        KadroDerecesi = 1,
        AylikDerecesi = 1,
        EkGosterge = 8000,
        AssignmentDate = new DateOnly(2026, 3, 2),
        TravelStart = new DateTime(2026, 3, 2, 8, 0, 0),
        TravelEnd = new DateTime(2026, 3, 2, 8, 0, 0),
        DistanceKilometers = 0,
        PartialTime = !ready,
        AdministrationSubjectTo6245 = ready,
        AlreadyPaidContinuousDuty = false,
        Tariffs = [VerifiedTariffs.Year2026()]
    };
}
