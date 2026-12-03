using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Yoltah.Application;
using Yoltah.Domain;
using Yoltah.RuleEngine;
using Data = Yoltah.Infrastructure.Data;

namespace Yoltah.Infrastructure;

public sealed partial class YoltahApp
{
    public async Task<CalculationOutcome> PreviewTemporaryAsync(TemporarySave request, CancellationToken cancellationToken)
    {
        RequireRead();
        await using var db = Create();
        var person = await db.Personnel.AsNoTracking().FirstAsync(x => x.Id == request.PersonnelId, cancellationToken);
        return TemporaryDutyCalculator.Calculate(await BuildTemporary(db, person, request, cancellationToken));
    }

    public async Task<int> SuggestPriorDaysAsync(long personnelId, string province, string district, string reason, DateTime departure, CancellationToken cancellationToken)
    {
        RequireRead();
        await using var db = Create();
        var key = WorkKey(province, district, reason);
        var from = departure.AddYears(-1);
        var rows = await db.Participants.AsNoTracking()
            .Where(p => p.PersonnelId == personnelId && p.Duty!.WorkKey == key && p.Duty.State == CalculationState.Kesinlesti)
            .Where(p => p.Duty!.Departure >= from && p.Duty.Departure < departure)
            .Select(p => new { p.Duty!.Departure, p.Duty.ReturnAt })
            .ToListAsync(cancellationToken);
        return rows.Sum(x => (x.ReturnAt.Date - x.Departure.Date).Days + 1);
    }

    public async Task<long> SaveTemporaryAsync(TemporarySave request, CancellationToken cancellationToken)
    {
        Require(request.Finalize ? Permissions.CanFinalize : Permissions.CanCalculate);
        await using var db = Create();
        var person = await db.Personnel.FirstAsync(x => x.Id == request.PersonnelId, cancellationToken);
        var outcome = TemporaryDutyCalculator.Calculate(await BuildTemporary(db, person, request, cancellationToken));
        if (request.Finalize)
        {
            Reject(outcome);
            await EnsureNoOverlap(db, person.Id, request.Departure, request.Return, request.DutyId, cancellationToken);
        }
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        var duty = request.DutyId is null ? new Data.DutyRow { CreatedAt = DateTime.Now, CreatedBy = Session!.UserId } : await db.Duties.Include(x => x.Participants).ThenInclude(x => x.Stays).Include(x => x.Participants).ThenInclude(x => x.Spends).Include(x => x.Participants).ThenInclude(x => x.Calculations).FirstAsync(x => x.Id == request.DutyId, cancellationToken);
        if (duty.State == CalculationState.Kesinlesti)
            throw new YoltahException("YLT-KAYIT-001", "Kesinleşmiş görev düzenlenemez. Düzeltme kaydı açın.");
        FillDuty(duty, request, request.Finalize ? CalculationState.Kesinlesti : CalculationState.Taslak);
        if (request.DutyId is null)
            db.Duties.Add(duty);
        var participant = duty.Participants.FirstOrDefault(x => x.PersonnelId == person.Id) ?? new Data.ParticipantRow { PersonnelId = person.Id };
        if (participant.Id == 0)
            duty.Participants.Add(participant);
        participant.SnapshotJson = JsonSerializer.Serialize(Snap(person), Json);
        ReplaceChildren(db, participant, request, outcome);
        var previous = participant.Calculations.OrderByDescending(x => x.Id).FirstOrDefault();
        long? supersedes = previous?.State == CalculationState.Kesinlesti ? previous.Id : null;
        if (previous is not null && previous.State != CalculationState.Kesinlesti)
            db.Calculations.Remove(previous);
        var calculation = NewCalculation(outcome, duty.State, supersedes);
        participant.Calculations.Add(calculation);
        await db.SaveChangesAsync(cancellationToken);
        if (request.Finalize && calculation.SupersedesId is long oldId)
        {
            var old = await db.Calculations.FirstAsync(x => x.Id == oldId, cancellationToken);
            old.State = CalculationState.Iptal;
        }
        if (request.AdvanceKurus > 0)
            await UpsertAdvance(db, person.Id, calculation, request.Number, request.AdvanceKurus, request.Return, cancellationToken);
        await Audit(db, request.Finalize ? "KESIN" : "TASLAK", "Duty", duty.Id.ToString(), person.RegistryNumber, outcome.TariffVersion, outcome.RuleSetVersion, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return calculation.Id;
    }

    public async Task<CalculationOutcome> PreviewPermanentAsync(PermanentSave request, CancellationToken cancellationToken)
    {
        RequireRead();
        await using var db = Create();
        var person = await db.Personnel.AsNoTracking().FirstAsync(x => x.Id == request.PersonnelId, cancellationToken);
        return PermanentDutyCalculator.Calculate(await BuildPermanent(db, person, request, cancellationToken));
    }

    public async Task<long> SavePermanentAsync(PermanentSave request, CancellationToken cancellationToken)
    {
        Require(request.Finalize ? Permissions.CanFinalize : Permissions.CanCalculate);
        await using var db = Create();
        var person = await db.Personnel.FirstAsync(x => x.Id == request.PersonnelId, cancellationToken);
        var outcome = PermanentDutyCalculator.Calculate(await BuildPermanent(db, person, request, cancellationToken));
        if (request.Finalize)
            Reject(outcome);
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        var row = request.Id is null
            ? new Data.PermanentRow { CreatedAt = DateTime.Now, CreatedBy = Session!.UserId }
            : await db.Permanents.Include(x => x.Calculations).FirstAsync(x => x.Id == request.Id, cancellationToken);
        if (row.State == CalculationState.Kesinlesti)
            throw new YoltahException("YLT-KAYIT-001", "Kesinleşmiş sürekli görev düzenlenemez.");
        row.PersonnelId = person.Id;
        row.SnapshotJson = JsonSerializer.Serialize(Snap(person), Json);
        row.OldPlace = request.OldPlace.Trim();
        row.NewPlace = request.NewPlace.Trim();
        row.AssignmentDate = request.AssignmentDate;
        row.Approval = request.Approval.Trim();
        row.OldMahalli = request.OldMahalli.Trim();
        row.NewMahalli = request.NewMahalli.Trim();
        row.TravelStart = request.TravelStart;
        row.TravelEnd = request.TravelEnd;
        row.DistanceKilometers = request.DistanceKilometers;
        row.DistanceSource = request.DistanceSource;
        row.TransportKurus = request.TransportKurus;
        row.AdvanceKurus = request.AdvanceKurus;
        row.FamilyJson = JsonSerializer.Serialize(request.Family, Json);
        row.State = request.Finalize ? CalculationState.Kesinlesti : CalculationState.Taslak;
        if (request.Id is null)
            db.Permanents.Add(row);
        var previous = row.Calculations.OrderByDescending(x => x.Id).FirstOrDefault();
        if (previous is not null && previous.State != CalculationState.Kesinlesti)
            db.Calculations.Remove(previous);
        var calculation = NewCalculation(outcome, row.State, null);
        row.Calculations.Add(calculation);
        await db.SaveChangesAsync(cancellationToken);
        if (request.AdvanceKurus > 0)
            await UpsertAdvance(db, person.Id, calculation, "SG-" + row.Id, request.AdvanceKurus, request.TravelEnd, cancellationToken);
        await Audit(db, request.Finalize ? "KESIN" : "TASLAK", "Permanent", row.Id.ToString(), person.RegistryNumber, outcome.TariffVersion, outcome.RuleSetVersion, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return calculation.Id;
    }

    public async Task<IReadOnlyList<EscortPersonView>> PreviewEscortAsync(EscortSave request, IProgress<int>? progress, CancellationToken cancellationToken)
    {
        RequireRead();
        await using var db = Create();
        var people = await LoadEscortPeople(db, request, cancellationToken);
        var batch = people.Select(x => new EscortPersonRequest { PersonKey = x.Person.RegistryNumber, Input = x.Input }).ToList();
        var results = await Task.Run(() => EscortBatchCalculator.Calculate(batch, cancellationToken, progress), cancellationToken);
        return results.Select(x =>
        {
            var person = people.First(p => p.Person.RegistryNumber == x.PersonKey).Person;
            return new EscortPersonView((person.FirstName + " " + person.LastName).Trim(), person.RegistryNumber, x.Outcome, x.Error);
        }).ToList();
    }

    public async Task<int> SaveEscortAsync(EscortSave request, IProgress<int>? progress, CancellationToken cancellationToken)
    {
        Require(request.Finalize ? Permissions.CanFinalize : Permissions.CanCalculate);
        var views = await PreviewEscortAsync(request, progress, cancellationToken);
        await using var db = Create();
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        var duty = new Data.DutyRow { CreatedAt = DateTime.Now, CreatedBy = Session!.UserId };
        FillDuty(duty, new TemporarySave(null, 0, request.Number, request.AssignmentDate, request.Kind, request.Reason, request.Origin, request.Province, request.District, "", request.InsideMahalli, request.MahalliVerified, request.Departure, request.Return, request.OfficialVehicle, request.PriorDays, request.PriorConfirmed, 0, null, InspectionScope.Yok, [], [], [], false), request.Finalize ? CalculationState.Kesinlesti : CalculationState.Taslak);
        db.Duties.Add(duty);
        var saved = 0;
        foreach (var personSave in request.People)
        {
            var person = await db.Personnel.FirstAsync(x => x.Id == personSave.PersonnelId, cancellationToken);
            var view = views.First(v => v.Registry == person.RegistryNumber);
            if (request.Finalize && !view.Outcome.CanFinalize)
                continue;
            if (request.Finalize)
                await EnsureNoOverlap(db, person.Id, request.Departure, request.Return, null, cancellationToken);
            var single = new TemporarySave(null, person.Id, request.Number, request.AssignmentDate, request.Kind, request.Reason, request.Origin, request.Province, request.District, "", request.InsideMahalli, request.MahalliVerified, request.Departure, request.Return, request.OfficialVehicle, request.PriorDays, request.PriorConfirmed, personSave.AdvanceKurus, null, InspectionScope.Yok, personSave.Stays, personSave.Transport, personSave.Other, request.Finalize);
            var participant = new Data.ParticipantRow { PersonnelId = person.Id, SnapshotJson = JsonSerializer.Serialize(Snap(person), Json) };
            duty.Participants.Add(participant);
            ReplaceChildren(db, participant, single, view.Outcome);
            participant.Calculations.Add(NewCalculation(view.Outcome, duty.State, null));
            saved++;
        }
        if (saved == 0)
            throw new YoltahException("YLT-SEVK-001", "Kaydedilecek uygun personel kalmadı.");
        if (request.Finalize && saved != request.People.Count)
            duty.Notes = "Bazı personel kesinleşmediği için bu kayda alınmadı.";
        await Audit(db, "SEVK", "Duty", request.Number, saved + " personel", null, RuleSet.Current, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return saved;
    }

    public async Task<Paged<HistoryRow>> SearchHistoryAsync(string? term, int page, int pageSize, CancellationToken cancellationToken)
    {
        RequireRead();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 10, 100);
        await using var db = Create();
        var query = db.Calculations.AsNoTracking().Include(x => x.Participant)!.ThenInclude(x => x!.Duty).Include(x => x.Participant)!.ThenInclude(x => x!.Personnel).Include(x => x.Permanent)!.ThenInclude(x => x!.Personnel).AsQueryable();
        if (!string.IsNullOrWhiteSpace(term))
        {
            var t = term.Trim();
            query = query.Where(x =>
                (x.Participant != null && (x.Participant.Personnel!.RegistryNumber.Contains(t) || x.Participant.Personnel.LastName.Contains(t) || x.Participant.Duty!.Number.Contains(t)))
                || (x.Permanent != null && (x.Permanent.Personnel!.RegistryNumber.Contains(t) || x.Permanent.Personnel.LastName.Contains(t))));
        }
        var total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderByDescending(x => x.CalculatedAt).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = rows.Select(x =>
        {
            var person = x.Participant?.Personnel ?? x.Permanent?.Personnel;
            var sample = person?.IsSample == true;
            return new HistoryRow(
                x.Id,
                x.Participant?.Duty?.Number ?? ("SG-" + x.PermanentId),
                x.PermanentId is null ? TurkishLabels.Module(x.Participant?.Duty?.Module ?? DutyModule.Temporary) : "Sürekli görev",
                ((person?.FirstName ?? "") + " " + (person?.LastName ?? "")).Trim(),
                person?.RegistryNumber ?? "",
                x.Participant?.Duty?.Departure ?? x.Permanent?.TravelStart ?? x.CalculatedAt,
                TurkishLabels.State(x.State),
                TurkishLabels.Verification(x.Verification),
                MoneyPolicy.Format(x.TotalKurus),
                sample);
        }).ToList();
        return new Paged<HistoryRow>(items, total, page, pageSize);
    }

    public async Task<CalculationDetail?> GetCalculationAsync(long id, CancellationToken cancellationToken)
    {
        RequireRead();
        await using var db = Create();
        var row = await db.Calculations.AsNoTracking().Include(x => x.Participant).Include(x => x.Permanent).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (row is null)
            return null;
        var outcome = JsonSerializer.Deserialize<CalculationOutcome>(row.ResultJson, Json) ?? throw new YoltahException("YLT-KAYIT-002", "Hesap dökümü okunamadı.");
        var json = row.Participant?.SnapshotJson ?? row.Permanent?.SnapshotJson;
        var snap = string.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<PersonnelSnapshot>(json, Json);
        return new CalculationDetail(row.Id, row.State, snap?.FullName ?? "", outcome, row.Participant?.DutyId ?? row.PermanentId);
    }

    public async Task CancelAsync(long calculationId, string reason, CancellationToken cancellationToken)
    {
        Require(Permissions.CanFinalize);
        if (string.IsNullOrWhiteSpace(reason))
            throw new YoltahException("YLT-KAYIT-003", "İptal gerekçesi zorunludur.");
        await using var db = Create();
        var row = await db.Calculations.FirstAsync(x => x.Id == calculationId, cancellationToken);
        row.State = CalculationState.Iptal;
        if (row.ParticipantId is long pid)
        {
            var duty = await db.Participants.Where(x => x.Id == pid).Select(x => x.Duty!).FirstAsync(cancellationToken);
            duty.State = CalculationState.Iptal;
            duty.Notes = reason.Trim();
        }
        if (row.PermanentId is long permanentId)
        {
            var permanent = await db.Permanents.FirstAsync(x => x.Id == permanentId, cancellationToken);
            permanent.State = CalculationState.Iptal;
        }
        await Audit(db, "IPTAL", "Calculation", calculationId.ToString(), "Gerekçe kaydedildi.", row.TariffVersion, row.RuleSetVersion, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<long> CorrectAsync(long calculationId, CancellationToken cancellationToken)
    {
        Require(Permissions.CanCalculate);
        await using var db = Create();
        var row = await db.Calculations.AsNoTracking().Include(x => x.Participant)!.ThenInclude(x => x!.Duty).Include(x => x.Participant)!.ThenInclude(x => x!.Stays).Include(x => x.Participant)!.ThenInclude(x => x!.Spends).FirstAsync(x => x.Id == calculationId, cancellationToken);
        if (row.Participant?.Duty is null)
            throw new YoltahException("YLT-KAYIT-004", "Yalnızca geçici görev kaydından düzeltme açılabilir.");
        var duty = row.Participant.Duty;
        var copy = new Data.DutyRow
        {
            Number = duty.Number + "-D",
            Module = duty.Module,
            Kind = duty.Kind,
            AssignmentDate = duty.AssignmentDate,
            Reason = duty.Reason,
            Origin = duty.Origin,
            Province = duty.Province,
            District = duty.District,
            Place = duty.Place,
            InsideMahalli = duty.InsideMahalli,
            MahalliVerified = duty.MahalliVerified,
            Departure = duty.Departure,
            ReturnAt = duty.ReturnAt,
            OfficialVehicle = duty.OfficialVehicle,
            PriorDays = duty.PriorDays,
            PriorConfirmed = false,
            WorkKey = duty.WorkKey,
            Notes = "Düzeltme kaynağı: " + calculationId,
            Inspection = duty.Inspection,
            State = CalculationState.Taslak,
            CreatedBy = Session!.UserId,
            CreatedAt = DateTime.Now
        };
        var participant = new Data.ParticipantRow
        {
            PersonnelId = row.Participant.PersonnelId,
            SnapshotJson = row.Participant.SnapshotJson,
            AdvanceKurus = row.Participant.AdvanceKurus
        };
        copy.Participants.Add(participant);
        db.Duties.Add(copy);
        await Audit(db, "DUZELTME", "Calculation", calculationId.ToString(), "Yeni taslak açıldı.", row.TariffVersion, row.RuleSetVersion, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return copy.Id;
    }

    private async Task<PermanentDutyInput> BuildPermanent(Data.AppDbContext db, Data.PersonnelRow person, PermanentSave request, CancellationToken ct) => new()
    {
        Statute = person.Statute,
        IsExternalSecurity = person.IsExternalSecurity,
        KadroDerecesi = person.KadroDerecesi,
        AylikDerecesi = person.AylikDerecesi,
        EkGosterge = person.EkGosterge,
        AssignmentDate = request.AssignmentDate,
        TravelStart = request.TravelStart,
        TravelEnd = request.TravelEnd,
        DistanceKilometers = request.DistanceKilometers,
        DistanceSource = request.DistanceSource,
        OfficerTransportKurus = request.TransportKurus,
        Family = request.Family,
        Tariffs = await Tariffs(db, ct),
        AdvanceKurus = request.AdvanceKurus
    };

    private static void FillDuty(Data.DutyRow duty, TemporarySave request, CalculationState state)
    {
        duty.Number = request.Number.Trim();
        duty.Module = request.Kind == TemporaryMissionKind.HukumluTutukluSevki ? DutyModule.Escort : DutyModule.Temporary;
        duty.Kind = request.Kind;
        duty.AssignmentDate = request.AssignmentDate;
        duty.Reason = request.Reason.Trim();
        duty.Origin = request.Origin.Trim();
        duty.Province = request.Province.Trim();
        duty.District = request.District.Trim();
        duty.Place = request.Place.Trim();
        duty.InsideMahalli = request.InsideMahalli;
        duty.MahalliVerified = request.MahalliVerified;
        duty.Departure = request.Departure;
        duty.ReturnAt = request.Return;
        duty.OfficialVehicle = request.OfficialVehicle;
        duty.PriorDays = request.PriorDays;
        duty.PriorConfirmed = request.PriorConfirmed;
        duty.WorkKey = WorkKey(request.Province, request.District, request.Reason);
        duty.Notes = request.Notes;
        duty.Inspection = request.Inspection;
        duty.State = state;
    }

    private async Task<List<(Data.PersonnelRow Person, TemporaryDutyInput Input)>> LoadEscortPeople(Data.AppDbContext db, EscortSave request, CancellationToken ct)
    {
        var list = new List<(Data.PersonnelRow, TemporaryDutyInput)>();
        foreach (var personSave in request.People)
        {
            var person = await db.Personnel.AsNoTracking().FirstAsync(x => x.Id == personSave.PersonnelId, ct);
            var single = new TemporarySave(null, person.Id, request.Number, request.AssignmentDate, request.Kind, request.Reason, request.Origin, request.Province, request.District, "", request.InsideMahalli, request.MahalliVerified, request.Departure, request.Return, request.OfficialVehicle, request.PriorDays, request.PriorConfirmed, personSave.AdvanceKurus, null, InspectionScope.Yok, personSave.Stays, personSave.Transport, personSave.Other, false);
            list.Add((person, await BuildTemporary(db, person, single, ct)));
        }
        return list;
    }

    private async Task UpsertAdvance(Data.AppDbContext db, long personnelId, Data.CalculationRow calculation, string number, long amount, DateTime end, CancellationToken ct)
    {
        var due = DateOnly.FromDateTime(end).AddMonths(1);
        var row = await db.Advances.FirstOrDefaultAsync(x => x.CalculationId == calculation.Id, ct);
        if (row is null)
        {
            row = new Data.AdvanceRow { PersonnelId = personnelId, CalculationId = calculation.Id, Number = string.IsNullOrWhiteSpace(number) ? "AV-" + calculation.Id : number };
            db.Advances.Add(row);
        }
        row.AdvanceDate = DateOnly.FromDateTime(DateTime.Today);
        row.AmountKurus = amount;
        row.CalculationKurus = calculation.TotalKurus;
        row.PayableKurus = calculation.PayableKurus;
        row.RefundKurus = calculation.RefundKurus;
        row.DueDate = due;
        row.State = calculation.IsDefinitive ? AdvanceState.Acik : AdvanceState.Acik;
        if (row.DueDate < DateOnly.FromDateTime(DateTime.Today) && row.State != AdvanceState.MahsupEdildi)
            row.State = AdvanceState.Gecikti;
    }
}
