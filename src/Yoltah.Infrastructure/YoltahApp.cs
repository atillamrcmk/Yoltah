using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Yoltah.Application;
using Yoltah.Domain;
using Data = Yoltah.Infrastructure.Data;
using Yoltah.RuleEngine;

namespace Yoltah.Infrastructure;

public sealed partial class YoltahApp : IYoltahApp
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private readonly string _connection;
    private readonly object _gate = new();
    private List<TariffSchedule>? _tariffs;

    public string DatabasePath { get; }
    public string DataDirectory { get; }
    public AuthSession? Session { get; private set; }
    public string Version => typeof(YoltahApp).Assembly.GetName().Version?.ToString(3) ?? "1.2.0";

    public void NoteFault(string code) => FileLog.Write(DataDirectory, code);

    public YoltahApp(string dataDirectory)
    {
        DataDirectory = dataDirectory;
        Directory.CreateDirectory(dataDirectory);
        Directory.CreateDirectory(Path.Combine(dataDirectory, "yedek"));
        Directory.CreateDirectory(Path.Combine(dataDirectory, "belgeler"));
        Directory.CreateDirectory(Path.Combine(dataDirectory, "log"));
        DatabasePath = Path.Combine(dataDirectory, "yoltah.db");
        _connection = $"Data Source={DatabasePath};Cache=Shared;Foreign Keys=True";
    }

    public static YoltahApp CreateDefault()
    {
        var flag = Path.Combine(AppContext.BaseDirectory, "portable.flag");
        if (File.Exists(flag))
        {
            var dir = Path.Combine(AppContext.BaseDirectory, "data");
            try
            {
                Directory.CreateDirectory(dir);
                var probe = Path.Combine(dir, ".yazma");
                File.WriteAllText(probe, "ok");
                File.Delete(probe);
                return new YoltahApp(dir);
            }
            catch
            {
                FileLog.Write(dir, "YLT-IO-002");
            }
        }
        return new YoltahApp(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YOLTAH"));
    }

    private Data.AppDbContext Create()
    {
        var options = new DbContextOptionsBuilder<Data.AppDbContext>().UseSqlite(_connection).AddInterceptors(new Data.SqlitePragmas()).Options;
        return new Data.AppDbContext(options);
    }

    private void RequireRead()
    {
        if (Session is null)
            throw new YoltahException("YLT-AUTH-001", "Oturum açılmamış.");
    }

    private void Require(Func<AppRole, bool> rule)
    {
        RequireRead();
        if (!rule(Session!.Role))
            throw new YoltahException("YLT-AUTH-002", "Bu işlem için yetkiniz yok.");
    }

    private async Task Audit(Data.AppDbContext db, string action, string entity, string id, string? detail, string? tariff, string? calculation, CancellationToken ct)
    {
        db.Audits.Add(new Data.AuditRow
        {
            UserId = Session?.UserId,
            Username = Session?.Username ?? "kurulum",
            At = DateTime.Now,
            Action = action,
            EntityName = entity,
            EntityId = id,
            Detail = detail,
            TariffVersion = tariff,
            CalculationVersion = calculation
        });
        await Task.CompletedTask;
    }

    private static string WorkKey(string province, string district, string reason) =>
        string.Join("|", province.Trim(), district.Trim(), reason.Trim()).ToUpper(MoneyPolicy.Tr);

    private static PersonnelSnapshot Snap(Data.PersonnelRow person) => new(
        person.Id, person.FirstName, person.LastName, person.RegistryNumber, person.Title, person.Statute,
        person.IsExternalSecurity, person.KadroDerecesi, person.AylikDerecesi, person.Kademe, person.EkGosterge,
        person.GorevYeri, person.MemuriyetMahalli, person.IsSample);

    private async Task<List<TariffSchedule>> Tariffs(Data.AppDbContext db, CancellationToken ct)
    {
        if (_tariffs is not null)
            return _tariffs;
        var rows = await db.TariffVersions.AsNoTracking().Include(x => x.Bands).ToListAsync(ct);
        _tariffs = rows.Select(row => new TariffSchedule
        {
            Year = row.Year,
            Version = row.Version,
            ValidFrom = row.ValidFrom,
            ValidTo = row.ValidTo,
            Verification = row.Verification,
            Source = row.Source,
            Bands = row.Bands.Select(b => new TariffBand
            {
                Code = b.Code,
                Name = b.Name,
                MinEkInclusive = b.MinEkInclusive,
                MaxEkExclusive = b.MaxEkExclusive,
                MinDerece = b.MinDerece,
                MaxDerece = b.MaxDerece,
                DailyKurus = b.DailyKurus,
                Priority = b.Priority,
                IsInspectorBase = b.IsInspectorBase
            }).ToList()
        }).ToList();
        return _tariffs;
    }

    private async Task<TemporaryDutyInput> BuildTemporary(Data.AppDbContext db, Data.PersonnelRow person, TemporarySave request, CancellationToken ct, bool unverifiedSplit = false, IReadOnlyList<string>? blocks = null) => new()
    {
        Statute = person.Statute,
        IsExternalSecurity = person.IsExternalSecurity,
        Inspection = request.Inspection,
        KadroDerecesi = person.KadroDerecesi,
        AylikDerecesi = person.AylikDerecesi,
        EkGosterge = person.EkGosterge,
        InsideMemuriyetMahalli = request.InsideMahalli,
        MemuriyetMahalliVerified = request.MahalliVerified,
        Departure = request.Departure,
        Return = request.Return,
        PriorCalendarDays = request.PriorDays,
        PriorDaysConfirmed = request.PriorConfirmed,
        OfficialVehicle = request.OfficialVehicle,
        Tariffs = await Tariffs(db, ct),
        Accommodations = request.Stays,
        TransportExpenses = request.Transport,
        OtherExpenses = request.Other,
        AdvanceKurus = request.AdvanceKurus,
        UnverifiedSharedSplit = unverifiedSplit,
        ExtraBlocks = blocks ?? []
    };

    private static void Reject(CalculationOutcome outcome)
    {
        var blocking = outcome.Findings.Where(f => f.Level == FindingLevel.Engel).Select(f => f.Message).ToList();
        if (!outcome.CanFinalize)
            throw new YoltahException("YLT-KONTROL-001", blocking.Count == 0
                ? "Hesap kesinleştirilemedi. Doğrulama durumu mali onay için yeterli değil."
                : string.Join(" ", blocking));
    }

    private async Task EnsureNoOverlap(Data.AppDbContext db, long personnelId, DateTime start, DateTime end, long? exceptDutyId, CancellationToken ct)
    {
        var hit = await db.Participants.AsNoTracking()
            .Where(p => p.PersonnelId == personnelId && p.DutyId != exceptDutyId && p.Duty!.State != CalculationState.Iptal)
            .Where(p => p.Duty!.Departure < end && p.Duty.ReturnAt > start)
            .Select(p => p.Duty!.Number)
            .FirstOrDefaultAsync(ct);
        if (hit is not null)
            throw new YoltahException("YLT-MUKERRER", "Aynı personelin tarihleri çakışan görevlendirmesi var: " + hit);
    }

    private static void ReplaceChildren(Data.AppDbContext db, Data.ParticipantRow participant, TemporarySave request, CalculationOutcome outcome)
    {
        db.Stays.RemoveRange(participant.Stays);
        db.Spends.RemoveRange(participant.Spends);
        participant.Stays.Clear();
        participant.Spends.Clear();
        foreach (var stay in outcome.Stays)
        {
            participant.Stays.Add(new Data.StayRow
            {
                Date = stay.Date,
                InvoiceKurus = stay.InvoiceKurus,
                InvoiceNumber = stay.InvoiceNumber,
                FreeOrInstitutionPaid = stay.FreeOrInstitutionPaid,
                CapKurus = stay.CapKurus,
                PayableKurus = stay.PayableKurus
            });
        }
        foreach (var expense in request.Transport)
            participant.Spends.Add(new Data.SpendRow { IsTransport = true, Description = expense.Description, AmountKurus = expense.AmountKurus, Kind = expense.Kind, PersonalVehicle = expense.PersonalVehicle, Explanation = expense.Explanation });
        foreach (var expense in request.Other)
            participant.Spends.Add(new Data.SpendRow { IsTransport = false, Description = expense.Description, AmountKurus = expense.AmountKurus, Kind = expense.Kind, Explanation = expense.Explanation });
        participant.AdvanceKurus = request.AdvanceKurus;
    }

    private Data.CalculationRow NewCalculation(CalculationOutcome outcome, CalculationState state, long? supersedes)
    {
        return new Data.CalculationRow
        {
            SupersedesId = supersedes,
            Version = 1,
            CalculatedAt = DateTime.Now,
            TariffVersion = outcome.TariffVersion,
            RuleSetVersion = outcome.RuleSetVersion,
            Verification = outcome.Verification,
            IsDefinitive = outcome.IsDefinitive,
            State = state,
            TotalKurus = outcome.TotalKurus,
            AdvanceKurus = outcome.AdvanceKurus,
            PayableKurus = outcome.PayableKurus,
            RefundKurus = outcome.RefundKurus,
            ResultJson = JsonSerializer.Serialize(outcome, Json)
        };
    }
}
