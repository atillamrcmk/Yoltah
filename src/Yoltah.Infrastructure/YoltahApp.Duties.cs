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
        row.LinkedSpouseRegistry = (request.LinkedSpouseRegistry ?? "").Trim();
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
        var row = await db.Calculations.Include(x => x.Participant)!.ThenInclude(x => x!.Duty).Include(x => x.Participant)!.ThenInclude(x => x!.Stays).Include(x => x.Participant)!.ThenInclude(x => x!.Spends).Include(x => x.Permanent).FirstAsync(x => x.Id == calculationId, cancellationToken);
        if (row.State != CalculationState.Kesinlesti)
            throw new YoltahException("YLT-KAYIT-004", "Düzeltme taslağı yalnızca kesinleşmiş kayıttan açılır.");
        Data.CalculationRow draft;
        if (row.Participant?.Duty is not null)
        {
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
                PriorConfirmed = duty.PriorConfirmed,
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
            foreach (var stay in row.Participant.Stays)
                participant.Stays.Add(new Data.StayRow { Date = stay.Date, InvoiceKurus = stay.InvoiceKurus, InvoiceNumber = stay.InvoiceNumber, FreeOrInstitutionPaid = stay.FreeOrInstitutionPaid, CapKurus = stay.CapKurus, PayableKurus = stay.PayableKurus });
            foreach (var spend in row.Participant.Spends)
                participant.Spends.Add(new Data.SpendRow { IsTransport = spend.IsTransport, Description = spend.Description, AmountKurus = spend.AmountKurus, Kind = spend.Kind, PersonalVehicle = spend.PersonalVehicle, Explanation = spend.Explanation });
            copy.Participants.Add(participant);
            draft = new Data.CalculationRow
            {
                SupersedesId = row.Id,
                Version = row.Version + 1,
                CalculatedAt = DateTime.Now,
                TariffVersion = row.TariffVersion,
                RuleSetVersion = row.RuleSetVersion,
                Verification = row.Verification,
                IsDefinitive = false,
                State = CalculationState.Taslak,
                TotalKurus = row.TotalKurus,
                AdvanceKurus = row.AdvanceKurus,
                PayableKurus = row.PayableKurus,
                RefundKurus = row.RefundKurus,
                ResultJson = row.ResultJson
            };
            participant.Calculations.Add(draft);
            db.Duties.Add(copy);
        }
        else if (row.Permanent is not null)
        {
            var source = row.Permanent;
            var copy = new Data.PermanentRow
            {
                PersonnelId = source.PersonnelId,
                SnapshotJson = source.SnapshotJson,
                OldPlace = source.OldPlace,
                NewPlace = source.NewPlace,
                AssignmentDate = source.AssignmentDate,
                Approval = source.Approval,
                OldMahalli = source.OldMahalli,
                NewMahalli = source.NewMahalli,
                TravelStart = source.TravelStart,
                TravelEnd = source.TravelEnd,
                DistanceKilometers = source.DistanceKilometers,
                DistanceSource = source.DistanceSource,
                TransportKurus = source.TransportKurus,
                AdvanceKurus = source.AdvanceKurus,
                FamilyJson = source.FamilyJson,
                LinkedSpouseRegistry = source.LinkedSpouseRegistry,
                State = CalculationState.Taslak,
                CreatedBy = Session!.UserId,
                CreatedAt = DateTime.Now
            };
            draft = new Data.CalculationRow
            {
                SupersedesId = row.Id,
                Version = row.Version + 1,
                CalculatedAt = DateTime.Now,
                TariffVersion = row.TariffVersion,
                RuleSetVersion = row.RuleSetVersion,
                Verification = row.Verification,
                IsDefinitive = false,
                State = CalculationState.Taslak,
                TotalKurus = row.TotalKurus,
                AdvanceKurus = row.AdvanceKurus,
                PayableKurus = row.PayableKurus,
                RefundKurus = row.RefundKurus,
                ResultJson = row.ResultJson
            };
            copy.Calculations.Add(draft);
            db.Permanents.Add(copy);
        }
        else
            throw new YoltahException("YLT-KAYIT-004", "Düzeltme taslağı için kaynak görev bulunamadı.");

        var documents = await db.Documents.AsNoTracking().Where(x => x.CalculationId == row.Id).ToListAsync(cancellationToken);
        var links = documents.Select(document => new Data.DocumentRow { Kind = document.Kind, Path = document.Path, CreatedAt = DateTime.Now, IsDraft = true }).ToList();
        db.Documents.AddRange(links);
        await Audit(db, "DUZELTME", "Calculation", calculationId.ToString(), "Taslak açıldı. Avans kaydı kopyalanmadı.", row.TariffVersion, row.RuleSetVersion, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        foreach (var link in links)
            link.CalculationId = draft.Id;
        if (links.Count > 0)
            await db.SaveChangesAsync(cancellationToken);
        return draft.Id;
    }

    public async Task<CalculationOutcome> RecalculateDraftAsync(long draftCalculationId, CancellationToken cancellationToken)
    {
        Require(Permissions.CanCalculate);
        await using var db = Create();
        var row = await db.Calculations.AsNoTracking().Include(x => x.Participant)!.ThenInclude(x => x!.Duty).Include(x => x.Participant)!.ThenInclude(x => x!.Stays).Include(x => x.Participant)!.ThenInclude(x => x!.Spends).Include(x => x.Permanent).FirstAsync(x => x.Id == draftCalculationId, cancellationToken);
        if (row.State != CalculationState.Taslak)
            throw new YoltahException("YLT-KAYIT-005", "Yalnızca düzeltme taslağı yeniden hesaplanır.");
        var tariffs = await Tariffs(db, cancellationToken);
        if (row.Participant?.Duty is not null)
        {
            var duty = row.Participant.Duty;
            var snap = JsonSerializer.Deserialize<PersonnelSnapshot>(row.Participant.SnapshotJson, Json)!;
            var input = new TemporaryDutyInput
            {
                Statute = snap.Statute,
                IsExternalSecurity = snap.IsExternalSecurity,
                Inspection = duty.Inspection,
                KadroDerecesi = snap.KadroDerecesi,
                AylikDerecesi = snap.AylikDerecesi,
                EkGosterge = snap.EkGosterge,
                InsideMemuriyetMahalli = duty.InsideMahalli,
                MemuriyetMahalliVerified = duty.MahalliVerified,
                Departure = duty.Departure,
                Return = duty.ReturnAt,
                PriorCalendarDays = duty.PriorDays,
                PriorDaysConfirmed = duty.PriorConfirmed,
                OfficialVehicle = duty.OfficialVehicle,
                Tariffs = tariffs,
                AdvanceKurus = row.Participant.AdvanceKurus,
                Accommodations = row.Participant.Stays.Select(s => new AccommodationInput { Date = s.Date, InvoiceKurus = s.InvoiceKurus, InvoiceNumber = s.InvoiceNumber, FreeOrInstitutionPaid = s.FreeOrInstitutionPaid }).ToList(),
                TransportExpenses = row.Participant.Spends.Where(s => s.IsTransport).Select(s => new ExpenseInput { Description = s.Description, AmountKurus = s.AmountKurus, Kind = s.Kind, PersonalVehicle = s.PersonalVehicle, Explanation = s.Explanation }).ToList(),
                OtherExpenses = row.Participant.Spends.Where(s => !s.IsTransport).Select(s => new ExpenseInput { Description = s.Description, AmountKurus = s.AmountKurus, Kind = s.Kind, Explanation = s.Explanation }).ToList()
            };
            return TemporaryDutyCalculator.Calculate(input);
        }
        var permanent = row.Permanent ?? throw new YoltahException("YLT-KAYIT-004", "Taslak kaynağı bulunamadı.");
        var person = JsonSerializer.Deserialize<PersonnelSnapshot>(permanent.SnapshotJson, Json)!;
        var family = JsonSerializer.Deserialize<List<FamilyMemberInput>>(permanent.FamilyJson, Json) ?? [];
        return PermanentDutyCalculator.Calculate(new PermanentDutyInput
        {
            Statute = person.Statute,
            IsExternalSecurity = person.IsExternalSecurity,
            KadroDerecesi = person.KadroDerecesi,
            AylikDerecesi = person.AylikDerecesi,
            EkGosterge = person.EkGosterge,
            AssignmentDate = permanent.AssignmentDate,
            TravelStart = permanent.TravelStart,
            TravelEnd = permanent.TravelEnd,
            DistanceKilometers = permanent.DistanceKilometers,
            OfficerTransportKurus = permanent.TransportKurus,
            Family = family,
            AdvanceKurus = permanent.AdvanceKurus,
            Tariffs = tariffs
        });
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
        PartialTime = request.PartialTime,
        AdministrationSubjectTo6245 = request.SubjectTo6245,
        AlreadyPaidContinuousDuty = request.AlreadyHasContinuousDuty,
        HalfDistanceAsAppointedSpouse = request.HalfDistanceAsSpouse,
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
        var shared = request.Shared ?? [];
        var duplicateInvoice = shared.GroupBy(x => x.InvoiceNumber.Trim()).Any(g => g.Key.Length > 0 && g.Count() > 1);
        var invoiceNumbers = shared.Select(x => x.InvoiceNumber.Trim()).Where(x => x.Length > 0).Distinct().ToList();
        var usedInvoices = invoiceNumbers.Count == 0
            ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            : (await db.Stays.AsNoTracking().Where(x => x.InvoiceNumber != null && invoiceNumbers.Contains(x.InvoiceNumber)).Select(x => x.InvoiceNumber!).ToListAsync(ct)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var list = new List<(Data.PersonnelRow, TemporaryDutyInput)>();
        foreach (var personSave in request.People)
        {
            var person = await db.Personnel.AsNoTracking().FirstAsync(x => x.Id == personSave.PersonnelId, ct);
            var stays = personSave.Stays.ToList();
            var blocks = new List<string>();
            var equal = false;
            if (duplicateInvoice)
                blocks.Add("Aynı fatura numarası iki ortak giderde kullanıldı.");
            if (shared.Any(x => usedInvoices.Contains(x.InvoiceNumber.Trim())))
                blocks.Add("Bu fatura numarası başka bir kayıtta kullanılmış.");
            foreach (var cost in shared)
            {
                var mine = cost.People.FirstOrDefault(x => x.PersonnelId == person.Id);
                if (mine is null)
                    continue;
                if (stays.Any(s => s.Date == cost.Date))
                {
                    blocks.Add("Aynı gün hem ortak hem bireysel konaklama var.");
                    continue;
                }
                if (cost.InstitutionPaid || mine.Free)
                {
                    stays.Add(new AccommodationInput { Date = cost.Date, InvoiceKurus = 0, InvoiceNumber = cost.InvoiceNumber, FreeOrInstitutionPaid = true });
                    continue;
                }
                var documented = cost.People.Select(x => x.AmountKurus).ToList();
                if (!SharedCost.TryAllocate(cost.TotalKurus, documented, cost.EqualSplit, out var shares, out var error))
                {
                    blocks.Add(error ?? "Ortak gider dağıtılamadı.");
                    continue;
                }
                var index = cost.People.ToList().FindIndex(x => x.PersonnelId == person.Id);
                if (cost.EqualSplit && cost.People.All(x => x.AmountKurus is null))
                    equal = true;
                stays.Add(new AccommodationInput
                {
                    Date = cost.Date,
                    InvoiceKurus = shares[index],
                    InvoiceNumber = cost.InvoiceNumber,
                    FreeOrInstitutionPaid = false
                });
            }
            var single = new TemporarySave(null, person.Id, request.Number, request.AssignmentDate, request.Kind, request.Reason, request.Origin, request.Province, request.District, "", request.InsideMahalli, request.MahalliVerified, request.Departure, request.Return, request.OfficialVehicle, request.PriorDays, request.PriorConfirmed, personSave.AdvanceKurus, null, InspectionScope.Yok, stays, personSave.Transport, personSave.Other, false);
            list.Add((person, await BuildTemporary(db, person, single, ct, equal, blocks)));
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
