using Yoltah.Application;
using Yoltah.Domain;
using Yoltah.Infrastructure;

namespace Yoltah.IntegrationTests;

public sealed class FlowTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "yoltah-test-" + Guid.NewGuid().ToString("N"));
    private readonly YoltahApp _app;

    public FlowTests()
    {
        _app = new YoltahApp(_dir);
    }

    [Fact]
    public async Task Kurulum_hesap_belge_yedek_ve_degismezlik()
    {
        var boot = await _app.InitializeAsync(CancellationToken.None);
        Assert.True(boot.Ok);
        Assert.True(boot.NeedsSetup);
        await Assert.ThrowsAsync<YoltahException>(() => _app.SetupAdminAsync(new SetupRequest("admin", "Yönetici", "admin", "Kurum"), CancellationToken.None));
        await _app.SetupAdminAsync(new SetupRequest("mutemet", "Ayşe Yönetici", "Sifre12345", "Örnek Kurum"), CancellationToken.None);

        var other = new YoltahApp(_dir);
        await other.InitializeAsync(CancellationToken.None);
        await Assert.ThrowsAsync<YoltahException>(() => other.LoginAsync("mutemet", "yanlis1234", CancellationToken.None));
        await other.LoginAsync("mutemet", "Sifre12345", CancellationToken.None);
        await other.SaveUserAsync(new UserEdit(null, "okur", "Denetçi", AppRole.Denetci, "Denetci123", true), CancellationToken.None);

        var reader = new YoltahApp(_dir);
        await reader.InitializeAsync(CancellationToken.None);
        await reader.LoginAsync("okur", "Denetci123", CancellationToken.None);
        await Assert.ThrowsAsync<YoltahException>(() => reader.SavePersonnelAsync(Person("X", "Y", "SIC-0", EmploymentStatute.Memur4A, 8, 0), CancellationToken.None));

        var id = await _app.SavePersonnelAsync(Person("Kemal", "Öztürk", "SIC-1", EmploymentStatute.Memur4A, 8, 0), CancellationToken.None);
        var day = new DateTime(2026, 3, 2, 8, 0, 0);
        var request = Trip(id, day, day.Date.AddHours(21), false);
        var preview = await _app.PreviewTemporaryAsync(request, CancellationToken.None);
        Assert.Equal(566_67, preview.DailyKurus);
        Assert.True(preview.CanFinalize);
        Assert.Contains(preview.Citations, x => x.RuleCode == "HK-39");

        var calcId = await _app.SaveTemporaryAsync(request with { Finalize = true }, CancellationToken.None);
        var stored = await _app.GetCalculationAsync(calcId, CancellationToken.None);
        Assert.Equal(566_67, stored!.Outcome.DailyKurus);
        Assert.Equal(CalculationState.Kesinlesti, stored.State);

        await _app.SavePersonnelAsync(Person("Kemal", "Öztürk", "SIC-1", EmploymentStatute.Memur4A, 1, 8000) with { Id = id }, CancellationToken.None);
        var again = await _app.GetCalculationAsync(calcId, CancellationToken.None);
        Assert.Equal(566_67, again!.Outcome.DailyKurus);

        await Assert.ThrowsAsync<YoltahException>(() => _app.SaveTemporaryAsync(request with { DutyId = stored.OwnerId, Finalize = true }, CancellationToken.None));

        var contract = await _app.SavePersonnelAsync(Person("Lale", "Ak", "SIC-2", EmploymentStatute.Sozlesmeli4B, 8, 0), CancellationToken.None);
        var blocked = await _app.PreviewTemporaryAsync(Trip(contract, day, day.Date.AddHours(21), false), CancellationToken.None);
        Assert.False(blocked.CanFinalize);
        Assert.Null(blocked.TotalKurus);

        var template = Path.Combine(_dir, "sablon.xlsx");
        await _app.WritePersonnelTemplateAsync(template, CancellationToken.None);
        var imported = await _app.ImportPersonnelAsync(template, new Dictionary<string, string>(), CancellationToken.None);
        Assert.Equal(1, imported.Saved);
        var againImport = await _app.ImportPersonnelAsync(template, new Dictionary<string, string>(), CancellationToken.None);
        Assert.Equal(0, againImport.Saved);
        Assert.NotEmpty(againImport.Errors);

        var pdf = Path.Combine(_dir, "hesap.pdf");
        await _app.ExportPdfAsync(calcId, pdf, CancellationToken.None);
        var head = await File.ReadAllBytesAsync(pdf);
        Assert.Equal((byte)'%', head[0]);
        var xlsx = Path.Combine(_dir, "hesap.xlsx");
        await _app.ExportExcelAsync(calcId, xlsx, CancellationToken.None);
        Assert.True(new FileInfo(xlsx).Length > 100);

        var backup = await _app.BackupAsync("Yedek12345", CancellationToken.None);
        Assert.True(File.Exists(backup.Path));
        await _app.SavePersonnelAsync(Person("Silinecek", "Kişi", "SIC-3", EmploymentStatute.Memur4A, 9, 0), CancellationToken.None);
        await _app.RestoreAsync(backup.Path, "Yedek12345", CancellationToken.None);
        var after = new YoltahApp(_dir);
        await after.InitializeAsync(CancellationToken.None);
        await after.LoginAsync("mutemet", "Sifre12345", CancellationToken.None);
        var people = await after.SearchPersonnelAsync("SIC-3", true, 1, 20, CancellationToken.None);
        Assert.Empty(people.Items);
        var kept = await after.GetCalculationAsync(calcId, CancellationToken.None);
        Assert.Equal(566_67, kept!.Outcome.DailyKurus);
    }

    [Fact]
    public async Task Bozuk_dosya_silinmez()
    {
        Directory.CreateDirectory(_dir);
        var path = Path.Combine(_dir, "yoltah.db");
        await File.WriteAllTextAsync(path, "bozuk");
        var boot = await _app.InitializeAsync(CancellationToken.None);
        Assert.False(boot.Ok);
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        Assert.Equal("bozuk", await File.ReadAllTextAsync(path));
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        try { Directory.Delete(_dir, true); } catch { }
    }

    private static PersonnelEdit Person(string first, string last, string registry, EmploymentStatute statute, int degree, int ek) =>
        new(null, first, last, registry, "Memur", statute, false, "Birim", degree, degree, 1, ek, "Örnek kurum", "Örnek ilçe", new DateOnly(2020, 1, 1), true, false);

    private static TemporarySave Trip(long personId, DateTime start, DateTime end, bool finalize) => new(
        null, personId, "G-1", DateOnly.FromDateTime(start), TemporaryMissionKind.GenelGecici, "Eğitim", "Merkez", "Ankara", "Çankaya", "Salon",
        false, true, start, end, true, 0, true, 0, null, InspectionScope.Yok, [], [], [], finalize);
}
