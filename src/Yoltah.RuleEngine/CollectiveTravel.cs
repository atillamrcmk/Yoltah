using Yoltah.Domain;

namespace Yoltah.RuleEngine;

public sealed record CollectivePerson(
    string Id,
    string Name,
    string Title,
    EmploymentStatute Statute,
    bool Jandarma,
    int? Degree,
    int? Step,
    int? Ek,
    decimal? ContractDaily,
    bool ContractDailyVerified,
    decimal Transport,
    decimal Lodging,
    decimal Other);

public sealed record CollectiveTrip(DateTime Departure, DateTime Return, bool OutsideLocality, IReadOnlyList<CollectivePerson> People);

public sealed record CollectiveLine(
    string Id,
    string Name,
    string Title,
    int? Degree,
    int? Step,
    int? Ek,
    string FractionText,
    decimal? FullDaily,
    decimal? UnroundedDaily,
    decimal? LineRoundedDaily,
    decimal Transport,
    decimal Lodging,
    decimal Other,
    decimal? LineTotal,
    bool Complete,
    string Note);

public sealed record CollectiveComputation(
    IReadOnlyList<CollectiveLine> Lines,
    decimal? LineRoundedGrand,
    decimal? TotalRoundedGrand,
    decimal? CompletedLineSubtotal,
    bool CanFinalize,
    bool OfficialRoundingChosen,
    string Note);

public static class CollectiveTravelCalculator
{
    public static CollectiveComputation Calculate(CollectiveTrip trip)
    {
        var slices = trip.Return < trip.Departure ? [] : Article39.Slice(trip.Departure, trip.Return);
        var fraction = trip.OutsideLocality && slices.Count == 1 ? slices[0].Fraction : Ratio.Zero;
        var fractionText = trip.OutsideLocality && slices.Count == 1 ? $"{fraction.Numerator}/{fraction.Denominator}" : "Kesir yok";
        var lines = trip.People.Select(person => Line(person, fraction, fractionText, trip.OutsideLocality, slices.Count)).ToList();
        var complete = lines.Where(line => line.Complete).ToList();
        var allComplete = lines.Count > 0 && complete.Count == lines.Count;
        decimal? lineGrand = allComplete ? complete.Sum(line => line.LineTotal ?? 0m) : null;
        decimal? totalGrand = null;
        if (allComplete)
        {
            var raw = complete.Sum(line => (line.UnroundedDaily ?? 0m) + line.Transport + line.Lodging + line.Other);
            totalGrand = decimal.Round(raw, 2, MidpointRounding.AwayFromZero);
        }
        var subtotal = complete.Count == 0 ? (decimal?)null : complete.Sum(line => line.LineTotal ?? 0m);
        var note = allComplete
            ? "İki yuvarlama da hesaplandı. Kurum uygulaması doğrulanmadan biri seçilmedi. Çıktı taslaktır."
            : "Eksik satır var. Ara toplam genel kesin toplam değildir.";
        return new CollectiveComputation(lines, lineGrand, totalGrand, allComplete ? null : subtotal, false, false, note);
    }

    private static CollectiveLine Line(CollectivePerson person, Ratio fraction, string fractionText, bool outside, int sliceCount)
    {
        if (person.Transport < 0 || person.Lodging < 0 || person.Other < 0)
            return Blank(person, fractionText, "Negatif gider.");
        if (!outside || sliceCount != 1)
            return Blank(person, fractionText, "Gündelik kesri bu aralıktan üretilemedi.");
        if (person.Jandarma && person.Statute != EmploymentStatute.UzmanErbas)
            return Blank(person, fractionText, "Jandarma personeli uzman erbaş statüsü olmadan hesaplanmadı.");
        decimal? full = person.Statute switch
        {
            EmploymentStatute.UzmanErbas => DailyResolver.Resolve(true, person.Degree, person.Ek).Daily,
            EmploymentStatute.Sozlesmeli4B when person.ContractDailyVerified && person.ContractDaily is > 0 => person.ContractDaily,
            EmploymentStatute.Memur4A => DailyResolver.Resolve(true, person.Degree, person.Ek).Daily,
            _ => null
        };
        if (person.Statute == EmploymentStatute.Sozlesmeli4B && !person.ContractDailyVerified)
            return Blank(person, fractionText, "Sözleşmede geçici görev gündeliği doğrulanmadı. Kesin harcırah yok.");
        if (full is null)
            return Blank(person, fractionText, "Derece, ek gösterge veya sözleşme gündeliği eksik. Tutar sıfırlanmadı.");
        var unrounded = full.Value * fraction.Numerator / fraction.Denominator;
        var lineDaily = MoneyPolicy.MulDivRound((long)(full.Value * 100m), fraction.Numerator, fraction.Denominator) / 100m;
        var total = lineDaily + person.Transport + person.Lodging + person.Other;
        return new CollectiveLine(person.Id, person.Name, person.Title, person.Degree, person.Step, person.Ek, fractionText, full, unrounded, lineDaily, person.Transport, person.Lodging, person.Other, total, true, "Satır yuvarlaması kuruşa göredir. Toplam yuvarlama ayrıca durur.");
    }

    private static CollectiveLine Blank(CollectivePerson person, string fractionText, string note) =>
        new(person.Id, person.Name, person.Title, person.Degree, person.Step, person.Ek, fractionText, null, null, null, person.Transport, person.Lodging, person.Other, null, false, note);
}
