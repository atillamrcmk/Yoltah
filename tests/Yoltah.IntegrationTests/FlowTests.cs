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

    [Fact]
    public async Task Duzeltme_taslagi_konaklama_ve_yol_giderini_tasir()
    {
        await _app.InitializeAsync(CancellationToken.None);
        await _app.SetupAdminAsync(new SetupRequest("mutemet", "Ayşe Yönetici", "Sifre12345", "Örnek Kurum"), CancellationToken.None);
        var id = await _app.SavePersonnelAsync(Person("Kemal", "Öztürk", "SIC-1", EmploymentStatute.Memur4A, 8, 0), CancellationToken.None);
        var day = new DateTime(2026, 3, 2, 8, 0, 0);
        var stays = new List<AccommodationInput> { new() { Date = DateOnly.FromDateTime(day), InvoiceKurus = 10_000, InvoiceNumber = "F-1" } };
        var transport = new List<ExpenseInput> { new() { Description = "Otobüs", AmountKurus = 2_500, Kind = TransportKind.Otobus } };
        var request = Trip(id, day, day.Date.AddHours(21), true) with { AdvanceKurus = 5_000, Stays = stays, Transport = transport, OfficialVehicle = false };
        var expected = 56_667 + 10_000 + 2_500;
        var preview = await _app.PreviewTemporaryAsync(request, CancellationToken.None);
        Assert.Equal(expected, preview.TotalKurus);
        var calcId = await _app.SaveTemporaryAsync(request, CancellationToken.None);
        var draftId = await _app.CorrectAsync(calcId, CancellationToken.None);
        var original = await _app.GetCalculationAsync(calcId, CancellationToken.None);
        Assert.Equal(CalculationState.Kesinlesti, original!.State);
        Assert.Equal(expected, original.Outcome.TotalKurus);
        await using var connection = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=" + _app.DatabasePath);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT
              (SELECT COUNT(*) FROM AccommodationExpenses s JOIN DutyParticipants p ON p.Id = s.ParticipantId JOIN AllowanceCalculations c ON c.ParticipantId = p.Id WHERE c.Id = $draft),
              (SELECT COUNT(*) FROM ExpenseLines s JOIN DutyParticipants p ON p.Id = s.ParticipantId JOIN AllowanceCalculations c ON c.ParticipantId = p.Id WHERE c.Id = $draft),
              (SELECT COUNT(*) FROM AdvancePayments),
              (SELECT SupersedesId FROM AllowanceCalculations WHERE Id = $draft),
              (SELECT State FROM AllowanceCalculations WHERE Id = $calc);
            """;
        command.Parameters.AddWithValue("$draft", draftId);
        command.Parameters.AddWithValue("$calc", calcId);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        Assert.Equal(1, reader.GetInt32(0));
        Assert.Equal(1, reader.GetInt32(1));
        Assert.Equal(1, reader.GetInt32(2));
        Assert.Equal(calcId, reader.GetInt64(3));
        Assert.Equal(3, reader.GetInt32(4));
        var again = await _app.RecalculateDraftAsync(draftId, CancellationToken.None);
        Assert.Equal(expected, again.TotalKurus);
    }

    [Fact]
    public void Karsilastirma_sablonu_sentetik_satir_tasir()
    {
        var path = Path.Combine(_dir, "karsilastirma.xlsx");
        ComparisonTemplate.Write(path);
        Assert.True(new FileInfo(path).Length > 100);
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "YOLTAH.slnx")))
            root = root.Parent;
        if (root is not null)
            ComparisonTemplate.Write(Path.Combine(root.FullName, "samples", "Mutemetlik_Karsilastirma_Sablonu.xlsx"));
    }

    [Fact]
    public async Task Ortak_fatura_limiti_asar_ve_ikinci_kayitta_engellenir()
    {
        await _app.InitializeAsync(CancellationToken.None);
        await _app.SetupAdminAsync(new SetupRequest("mutemet", "Ayşe Yönetici", "Sifre12345", "Örnek Kurum"), CancellationToken.None);
        var first = await _app.SavePersonnelAsync(Person("Ada", "Yılmaz", "SIC-A", EmploymentStatute.Memur4A, 8, 0), CancellationToken.None);
        var second = await _app.SavePersonnelAsync(Person("Berk", "Yılmaz", "SIC-B", EmploymentStatute.Memur4A, 8, 0), CancellationToken.None);
        var day = new DateTime(2026, 3, 2, 8, 0, 0);
        const long tariff = 850_00;
        var cap = tariff * 8 / 5;
        var request = Escort(day, first, second);
        var preview = await _app.PreviewEscortAsync(request, null, CancellationToken.None);
        Assert.Equal(2, preview.Count);
        Assert.All(preview, view => Assert.Equal(cap, view.Outcome.Stays.Single().CapKurus));
        Assert.All(preview, view => Assert.Equal(cap, view.Outcome.Stays.Single().PayableKurus));
        Assert.Equal(cap * 2, preview.Sum(x => x.Outcome.Stays.Single().PayableKurus));
        Assert.True(preview.Sum(x => x.Outcome.Stays.Single().PayableKurus) < 3_000_00);
        await _app.SaveEscortAsync(request with { Finalize = true }, null, CancellationToken.None);
        var again = await _app.PreviewEscortAsync(request, null, CancellationToken.None);
        Assert.All(again, view => Assert.False(view.Outcome.CanFinalize));

        var broken = Path.Combine(_dir, "bozuk.xlsx");
        await File.WriteAllTextAsync(broken, "bu excel değil");
        var before = await _app.SearchPersonnelAsync("SIC-A", false, 1, 20, CancellationToken.None);
        await Assert.ThrowsAsync<YoltahException>(() => _app.ImportPersonnelAsync(broken, new Dictionary<string, string>(), CancellationToken.None));
        var after = await _app.SearchPersonnelAsync("SIC-A", false, 1, 20, CancellationToken.None);
        Assert.Equal(before.Items.Count, after.Items.Count);
    }

    private static EscortSave Escort(DateTime day, long first, long second)
    {
        var shared = new SharedExpenseInput
        {
            InvoiceNumber = "F-ORTAK",
            TotalKurus = 3_000_00,
            Date = DateOnly.FromDateTime(day),
            People =
            [
                new SharedPersonAmount { PersonnelId = first, AmountKurus = 1_500_00 },
                new SharedPersonAmount { PersonnelId = second, AmountKurus = 1_500_00 }
            ]
        };
        return new EscortSave("SVK-1", DateOnly.FromDateTime(day), TemporaryMissionKind.HukumluTutukluSevki, "Sevk", "Merkez", "Ankara", "Çankaya",
            day, day.Date.AddHours(21), true, false, true, 0, true,
            [
                new EscortPersonSave(first, 0, [], [], []),
                new EscortPersonSave(second, 0, [], [], [])
            ], false, [shared]);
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
