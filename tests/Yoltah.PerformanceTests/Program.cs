using System.Diagnostics;
using Yoltah.Domain;
using Yoltah.Infrastructure;
using Yoltah.RuleEngine;

var hardware = $"{Environment.OSVersion}; işlemci sayısı {Environment.ProcessorCount}; bellek {GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / (1024 * 1024)} MB görünen";
Console.WriteLine(hardware);
if (args.Contains("--hacim"))
{
    var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "artifacts", "perf-v12"));
    if (args.Length > 1)
        root = args[1];
    Directory.CreateDirectory(root);
    var volume = new YoltahApp(root);
    var boot = Stopwatch.StartNew();
    await volume.InitializeAsync(CancellationToken.None);
    boot.Stop();
    Console.WriteLine($"şema {boot.Elapsed.TotalMilliseconds:0} ms");
    await volume.SetupAdminAsync(new Yoltah.Application.SetupRequest("perf", "Ölçüm", "Olcum12345", "Ölçüm"), CancellationToken.None);
    var seed = Stopwatch.StartNew();
    await volume.SeedSyntheticVolumeAsync(10_000, 50_000, 100_000, CancellationToken.None);
    seed.Stop();
    Console.WriteLine($"10000 personel, 50000 görev, 100000 hesap {seed.Elapsed.TotalSeconds:0.0} sn");
    var lookup = MeasureAsync(async () => await volume.SearchPersonnelAsync("HACIM-005000", false, 1, 20, CancellationToken.None), 30);
    Console.WriteLine($"10000 içinde arama ortalama {lookup.Avg:0.0} ms p95 {lookup.P95:0.0} ms");
    var broad = MeasureAsync(async () => await volume.SearchPersonnelAsync("Hacim", false, 1, 50, CancellationToken.None), 20);
    Console.WriteLine($"geniş arama ortalama {broad.Avg:0.0} ms p95 {broad.P95:0.0} ms");
    return;
}

var tariffs = new List<TariffSchedule> { VerifiedTariffs.Year2026() };
var single = Sample(0);
var warm = TemporaryDutyCalculator.Calculate(single);
if (warm.DailyKurus != 566_67)
    throw new InvalidOperationException("Isınma hesabı beklenen tutarı vermedi.");

var one = Measure(() => TemporaryDutyCalculator.Calculate(single), 200);
Console.WriteLine($"tek hesap ortalama {one.Avg:0.000} ms p95 {one.P95:0.000} ms");

var batchWatch = Stopwatch.StartNew();
for (var i = 0; i < 1000; i++)
    TemporaryDutyCalculator.Calculate(Sample(i));
batchWatch.Stop();
Console.WriteLine($"1000 hesap {batchWatch.Elapsed.TotalMilliseconds:0.0} ms");

var dir = Path.Combine(Path.GetTempPath(), "yoltah-perf-" + Guid.NewGuid().ToString("N"));
var app = new YoltahApp(dir);
await app.InitializeAsync(CancellationToken.None);
await app.SetupAdminAsync(new Yoltah.Application.SetupRequest("perf", "Ölçüm", "Olcum12345", "Ölçüm"), CancellationToken.None);
var people = new List<long>();
var insert = Stopwatch.StartNew();
for (var i = 0; i < 1000; i++)
    people.Add(await app.SavePersonnelAsync(new Yoltah.Application.PersonnelEdit(null, "Ad" + i, "Soyad", "P-" + i, "Memur", EmploymentStatute.Memur4A, false, "Birim", 8, 8, 1, 0, "Yer", "Mahal", new DateOnly(2020, 1, 1), true, true), CancellationToken.None));
insert.Stop();
Console.WriteLine($"1000 personel kayıt {insert.Elapsed.TotalMilliseconds:0.0} ms");

var search = MeasureAsync(async () => await app.SearchPersonnelAsync("P-500", false, 1, 20, CancellationToken.None), 20);
Console.WriteLine($"1000 içinde arama ortalama {search.Avg:0.0} ms p95 {search.P95:0.0} ms");

var before = GC.GetTotalMemory(true);
var page = await app.SearchPersonnelAsync(null, true, 1, 50, CancellationToken.None);
var after = GC.GetTotalMemory(false);
Console.WriteLine($"sayfa {page.Items.Count} bellek farkı {after - before} bayt; süreç {Process.GetCurrentProcess().WorkingSet64 / (1024 * 1024)} MB");
Console.WriteLine("Bitti " + dir);

static TemporaryDutyInput Sample(int index)
{
    var day = new DateTime(2026, 6, 1).AddDays(index % 20);
    return new TemporaryDutyInput
    {
        Statute = EmploymentStatute.Memur4A,
        KadroDerecesi = 8,
        AylikDerecesi = 8,
        Departure = day.AddHours(8),
        Return = day.AddHours(21),
        InsideMemuriyetMahalli = false,
        MemuriyetMahalliVerified = true,
        PriorDaysConfirmed = true,
        Tariffs = [VerifiedTariffs.Year2026()]
    };
}

static Stat Measure(Action work, int count)
{
    for (var i = 0; i < 10; i++) work();
    var samples = new double[count];
    for (var i = 0; i < count; i++)
    {
        var watch = Stopwatch.StartNew();
        work();
        watch.Stop();
        samples[i] = watch.Elapsed.TotalMilliseconds;
    }
    return Stat.From(samples);
}

static Stat MeasureAsync(Func<Task> work, int count)
{
    for (var i = 0; i < 3; i++) work().GetAwaiter().GetResult();
    var samples = new double[count];
    for (var i = 0; i < count; i++)
    {
        var watch = Stopwatch.StartNew();
        work().GetAwaiter().GetResult();
        watch.Stop();
        samples[i] = watch.Elapsed.TotalMilliseconds;
    }
    return Stat.From(samples);
}

readonly record struct Stat(double Avg, double P95)
{
    public static Stat From(double[] samples)
    {
        Array.Sort(samples);
        var p95 = samples[(int)Math.Ceiling(samples.Length * 0.95) - 1];
        return new Stat(samples.Average(), p95);
    }
}
