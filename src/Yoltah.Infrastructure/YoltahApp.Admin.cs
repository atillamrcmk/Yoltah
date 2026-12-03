using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Yoltah.Application;
using Yoltah.Domain;
using Yoltah.Reporting;
using Yoltah.RuleEngine;
using Data = Yoltah.Infrastructure.Data;

namespace Yoltah.Infrastructure;

public sealed partial class YoltahApp
{
    public async Task<IReadOnlyList<AdvanceRow>> AdvancesAsync(bool onlyOpen, CancellationToken cancellationToken)
    {
        RequireRead();
        await using var db = Create();
        var today = DateOnly.FromDateTime(DateTime.Today);
        var rows = await db.Advances.AsNoTracking().Include(x => x.Personnel).Where(x => !onlyOpen || x.State != AdvanceState.MahsupEdildi).OrderByDescending(x => x.AdvanceDate).ToListAsync(cancellationToken);
        return rows.Select(x =>
        {
            var overdue = x.State != AdvanceState.MahsupEdildi && x.DueDate is not null && x.DueDate < today;
            return new Application.AdvanceRow(
                x.Id, x.Number, ((x.Personnel?.FirstName ?? "") + " " + (x.Personnel?.LastName ?? "")).Trim(),
                MoneyPolicy.Format(x.AmountKurus), x.CalculationKurus is null ? null : MoneyPolicy.Format(x.CalculationKurus),
                x.PayableKurus is null ? null : MoneyPolicy.Format(x.PayableKurus), x.RefundKurus is null ? null : MoneyPolicy.Format(x.RefundKurus),
                x.DueDate, x.State == AdvanceState.MahsupEdildi ? "Mahsup edildi" : overdue ? "Gecikti" : "Açık", overdue);
        }).ToList();
    }

    public async Task<long> SaveAdvanceAsync(AdvanceEdit edit, CancellationToken cancellationToken)
    {
        Require(Permissions.CanCalculate);
        if (edit.AmountKurus < 0 || string.IsNullOrWhiteSpace(edit.Number))
            throw new YoltahException("YLT-AV-001", "Avans numarası ve tutar geçersiz.");
        await using var db = Create();
        var row = edit.Id is null ? new Data.AdvanceRow { PersonnelId = edit.PersonnelId } : await db.Advances.FirstAsync(x => x.Id == edit.Id, cancellationToken);
        if (row.State == AdvanceState.MahsupEdildi)
            throw new YoltahException("YLT-AV-002", "Mahsup edilmiş avans değiştirilemez.");
        row.Number = edit.Number.Trim();
        row.PersonnelId = edit.PersonnelId;
        row.CalculationId = edit.CalculationId;
        row.AdvanceDate = edit.AdvanceDate;
        row.AmountKurus = edit.AmountKurus;
        row.Notes = edit.Notes;
        row.State = AdvanceState.Acik;
        if (edit.Id is null)
            db.Advances.Add(row);
        await Audit(db, "AVANS", "Advance", edit.Number, null, null, null, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return row.Id;
    }

    public async Task SettleAdvanceAsync(long id, CancellationToken cancellationToken)
    {
        Require(Permissions.CanFinalize);
        await using var db = Create();
        var row = await db.Advances.FirstAsync(x => x.Id == id, cancellationToken);
        if (row.CalculationId is null)
            throw new YoltahException("YLT-AV-003", "Mahsup için kesinleşmiş hesap bağlantısı yok.");
        var calculation = await db.Calculations.FirstAsync(x => x.Id == row.CalculationId, cancellationToken);
        if (!calculation.IsDefinitive || calculation.TotalKurus is null)
            throw new YoltahException("YLT-AV-004", "Bağlı hesap kesin değil. Hak düşürülmedi.");
        var split = AdvanceSettlement.Split(calculation.TotalKurus.Value, row.AmountKurus);
        row.CalculationKurus = calculation.TotalKurus;
        row.PayableKurus = split.Payable;
        row.RefundKurus = split.Refund;
        row.SettlementDate = DateOnly.FromDateTime(DateTime.Today);
        row.State = AdvanceState.MahsupEdildi;
        await Audit(db, "MAHSUP", "Advance", row.Id.ToString(), null, calculation.TariffVersion, calculation.RuleSetVersion, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TariffRow>> TariffsAsync(CancellationToken cancellationToken)
    {
        RequireRead();
        await using var db = Create();
        var rows = await db.TariffVersions.AsNoTracking().OrderByDescending(x => x.ValidFrom).ToListAsync(cancellationToken);
        return rows.Select(x => new TariffRow(x.Id, x.Year, x.Version, x.ValidFrom.ToString("dd.MM.yyyy") + " – " + (x.ValidTo?.ToString("dd.MM.yyyy") ?? "açık"), TurkishLabels.Verification(x.Verification), x.Source)).ToList();
    }

    public async Task<IReadOnlyList<RuleRow>> RulesAsync(CancellationToken cancellationToken)
    {
        RequireRead();
        await using var db = Create();
        var rows = await db.LegalRules.AsNoTracking().OrderBy(x => x.Code).ToListAsync(cancellationToken);
        return rows.Select(x => new RuleRow(x.Code, x.Name, x.Article, TurkishLabels.Verification(x.Status), x.Formula, x.Scope)).ToList();
    }

    public async Task ImportTariffJsonAsync(string path, CancellationToken cancellationToken)
    {
        Require(Permissions.CanVerifyTariff);
        await BackupInternal(null, "tarife-oncesi", cancellationToken);
        var model = JsonSerializer.Deserialize<TariffFile>(await File.ReadAllTextAsync(path, cancellationToken), Json)
            ?? throw new YoltahException("YLT-TAR-001", "Tarife dosyası okunamadı.");
        if (model.Bands is null || model.Bands.Count == 0)
            throw new YoltahException("YLT-TAR-001", "Tarife dilimi yok.");
        await using var db = Create();
        if (await db.TariffVersions.AnyAsync(x => x.Year == model.Year && x.Version == model.Version, cancellationToken))
            throw new YoltahException("YLT-TAR-002", "Bu tarife sürümü zaten var. Eski tarife silinmedi.");
        db.TariffVersions.Add(new Data.TariffVersionRow
        {
            Year = model.Year,
            Version = model.Version,
            ValidFrom = model.ValidFrom,
            ValidTo = model.ValidTo,
            Verification = VerificationStatus.PendingReview,
            Source = model.Source ?? "Yerel JSON içe aktarma",
            Bands = model.Bands.Select(b => new Data.TariffBandRow
            {
                Code = b.Code,
                Name = b.Name,
                MinEkInclusive = b.MinEk,
                MaxEkExclusive = b.MaxEkExclusive,
                MinDerece = b.MinDerece,
                MaxDerece = b.MaxDerece,
                DailyKurus = MoneyPolicy.ToKurus(b.Daily),
                Priority = b.Priority,
                IsInspectorBase = b.InspectorBase
            }).ToList()
        });
        lock (_gate) _tariffs = null;
        await Audit(db, "TARIFE", "Tariff", model.Version, "İçe aktarıldı, inceleme bekliyor.", model.Version, null, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task MarkTariffVerifiedAsync(long id, CancellationToken cancellationToken)
    {
        Require(Permissions.CanVerifyTariff);
        await using var db = Create();
        var row = await db.TariffVersions.FirstAsync(x => x.Id == id, cancellationToken);
        row.Verification = VerificationStatus.Verified;
        lock (_gate) _tariffs = null;
        await Audit(db, "TARIFE-DOGRULA", "Tariff", row.Version, Session!.Username, row.Version, null, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>> ProvincesAsync(CancellationToken cancellationToken)
    {
        RequireRead();
        await using var db = Create();
        return await db.Provinces.AsNoTracking().OrderBy(x => x.Name).Select(x => x.Name).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<LocationEdit>> LocationsAsync(CancellationToken cancellationToken)
    {
        RequireRead();
        await using var db = Create();
        return await db.Locations.AsNoTracking().OrderBy(x => x.Province)
            .Select(x => new LocationEdit(x.Id, x.Province, x.District, x.Settlement, x.Classification, x.VerifiedOn, x.Notes, x.SourceDocument, x.ValidFrom, x.ValidTo)).ToListAsync(cancellationToken);
    }

    public async Task SaveLocationAsync(LocationEdit edit, CancellationToken cancellationToken)
    {
        Require(Permissions.CanEditSettings);
        await using var db = Create();
        var row = edit.Id is null ? new Data.LocationRow() : await db.Locations.FirstAsync(x => x.Id == edit.Id, cancellationToken);
        row.Province = edit.Province.Trim();
        row.District = edit.District.Trim();
        row.Settlement = edit.Settlement.Trim();
        row.Classification = edit.Classification.Trim();
        row.VerifiedOn = edit.VerifiedOn;
        row.Notes = edit.Notes;
        row.SourceDocument = edit.SourceDocument;
        row.ValidFrom = edit.ValidFrom;
        row.ValidTo = edit.ValidTo;
        if (edit.Id is null) db.Locations.Add(row);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DistanceEdit>> DistancesAsync(string? term, CancellationToken cancellationToken)
    {
        RequireRead();
        await using var db = Create();
        var query = db.Distances.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(term))
        {
            var t = term.Trim();
            query = query.Where(x => x.FromProvince.Contains(t) || x.ToProvince.Contains(t) || x.FromDistrict.Contains(t) || x.ToDistrict.Contains(t));
        }
        return await query.OrderBy(x => x.FromProvince).Take(200)
            .Select(x => new DistanceEdit(x.Id, x.FromProvince, x.FromDistrict, x.ToProvince, x.ToDistrict, x.Kilometers, x.Source, x.UpdatedOn)).ToListAsync(cancellationToken);
    }

    public async Task SaveDistanceAsync(DistanceEdit edit, CancellationToken cancellationToken)
    {
        Require(Permissions.CanEditSettings);
        if (edit.Kilometers < 0)
            throw new YoltahException("YLT-MESAFE-001", "Negatif kilometre kaydedilmez.");
        await using var db = Create();
        var row = edit.Id is null ? new Data.DistanceRow() : await db.Distances.FirstAsync(x => x.Id == edit.Id, cancellationToken);
        row.FromProvince = edit.FromProvince.Trim();
        row.FromDistrict = edit.FromDistrict.Trim();
        row.ToProvince = edit.ToProvince.Trim();
        row.ToDistrict = edit.ToDistrict.Trim();
        row.Kilometers = edit.Kilometers;
        row.Source = edit.Source.Trim();
        row.UpdatedOn = edit.UpdatedOn;
        if (edit.Id is null) db.Distances.Add(row);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<ImportResult> ImportDistancesAsync(string path, CancellationToken cancellationToken)
    {
        Require(Permissions.CanEditSettings);
        var rows = ExcelSheets.ReadDistances(path);
        await using var db = Create();
        var errors = new List<string>();
        var saved = 0;
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        foreach (var row in rows)
        {
            if (row.Error is not null) { errors.Add(row.Error); continue; }
            db.Distances.Add(new Data.DistanceRow
            {
                FromProvince = row.FromProvince!,
                FromDistrict = row.FromDistrict ?? "",
                ToProvince = row.ToProvince!,
                ToDistrict = row.ToDistrict ?? "",
                Kilometers = row.Kilometers,
                Source = row.Source ?? "Excel",
                UpdatedOn = DateOnly.FromDateTime(DateTime.Today)
            });
            saved++;
        }
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return new ImportResult(saved, errors.Count, errors);
    }

    public async Task<decimal?> FindDistanceAsync(string fromProvince, string fromDistrict, string toProvince, string toDistrict, CancellationToken cancellationToken)
    {
        RequireRead();
        await using var db = Create();
        var row = await db.Distances.AsNoTracking().FirstOrDefaultAsync(x =>
            x.FromProvince == fromProvince && x.FromDistrict == fromDistrict && x.ToProvince == toProvince && x.ToDistrict == toDistrict, cancellationToken);
        return row?.Kilometers;
    }

    public async Task<InstitutionEdit> InstitutionAsync(CancellationToken cancellationToken)
    {
        RequireRead();
        await using var db = Create();
        var row = await db.Institutions.AsNoTracking().FirstAsync(cancellationToken);
        return new InstitutionEdit(row.Name, row.UnitName, row.Province, row.District);
    }

    public async Task SaveInstitutionAsync(InstitutionEdit edit, CancellationToken cancellationToken)
    {
        Require(Permissions.CanEditSettings);
        await using var db = Create();
        var row = await db.Institutions.FirstAsync(cancellationToken);
        row.Name = edit.Name.Trim();
        row.UnitName = edit.UnitName.Trim();
        row.Province = edit.Province.Trim();
        row.District = edit.District.Trim();
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<UserRow>> UsersAsync(CancellationToken cancellationToken)
    {
        Require(Permissions.CanManageUsers);
        await using var db = Create();
        var rows = await db.Users.AsNoTracking().OrderBy(x => x.Username).ToListAsync(cancellationToken);
        return rows.Select(x => new Application.UserRow(x.Id, x.Username, x.DisplayName, TurkishLabels.Role(x.Role), x.IsActive)).ToList();
    }

    public async Task SaveUserAsync(UserEdit edit, CancellationToken cancellationToken)
    {
        Require(Permissions.CanManageUsers);
        await using var db = Create();
        var row = edit.Id is null ? new Data.UserRow() : await db.Users.FirstAsync(x => x.Id == edit.Id, cancellationToken);
        if (edit.Id is null || !string.IsNullOrWhiteSpace(edit.Password))
        {
            Data.Secret.ValidatePassword(edit.Password ?? "", edit.Username);
            var (hash, salt) = Data.Secret.Hash(edit.Password!);
            row.PasswordHash = hash;
            row.PasswordSalt = salt;
            row.Iterations = Data.Secret.Iterations;
        }
        row.Username = edit.Username.Trim();
        row.DisplayName = edit.DisplayName.Trim();
        row.Role = edit.Role;
        row.IsActive = edit.IsActive;
        if (edit.Id is null) db.Users.Add(row);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<string> ExportPdfAsync(long calculationId, string path, CancellationToken cancellationToken)
    {
        RequireRead();
        ExcelSheets.GuardWrite(path);
        var detail = await GetCalculationAsync(calculationId, cancellationToken) ?? throw new YoltahException("YLT-PDF-001", "Hesap bulunamadı.");
        var institution = await InstitutionAsync(cancellationToken);
        DraftPdf.Write(path, string.IsNullOrWhiteSpace(institution.Name) ? "Kurum adı girilmedi" : institution.Name, detail.SnapshotName, detail.Outcome, detail.State == CalculationState.Kesinlesti);
        await using var db = Create();
        db.Documents.Add(new Data.DocumentRow { CalculationId = calculationId, Kind = "PDF", Path = path, CreatedAt = DateTime.Now, IsDraft = true });
        await db.SaveChangesAsync(cancellationToken);
        return path;
    }

    public async Task<string> ExportExcelAsync(long calculationId, string path, CancellationToken cancellationToken)
    {
        RequireRead();
        ExcelSheets.GuardWrite(path);
        var detail = await GetCalculationAsync(calculationId, cancellationToken) ?? throw new YoltahException("YLT-XLS-001", "Hesap bulunamadı.");
        ExcelSheets.WriteCalculation(path, detail);
        return path;
    }

    public async Task<ReportFigures> ReportAsync(ReportQuery query, CancellationToken cancellationToken)
    {
        RequireRead();
        await using var db = Create();
        var from = query.From.ToDateTime(TimeOnly.MinValue);
        var to = query.To.ToDateTime(TimeOnly.MaxValue);
        var rows = await db.Calculations.AsNoTracking().Include(x => x.Participant)!.ThenInclude(x => x!.Duty)
            .Where(x => x.State == CalculationState.Kesinlesti && x.CalculatedAt >= from && x.CalculatedAt <= to).ToListAsync(cancellationToken);
        var lines = rows.GroupBy(x => x.Participant?.Duty?.Kind.ToString() ?? "Sürekli")
            .Select(g => new ReportLine(g.Key, MoneyPolicy.Format(g.Sum(x => x.TotalKurus ?? 0)), g.Count())).ToList();
        return new ReportFigures(MoneyPolicy.Format(rows.Sum(x => x.TotalKurus ?? 0)), rows.Count, lines);
    }

    public async Task<string> ExportReportAsync(ReportQuery query, string path, CancellationToken cancellationToken)
    {
        var figures = await ReportAsync(query, cancellationToken);
        ExcelSheets.WriteReport(path, query, figures);
        return path;
    }

    public async Task<BackupInfo> BackupAsync(string? passphrase, CancellationToken cancellationToken)
    {
        Require(Permissions.CanBackup);
        return await BackupInternal(passphrase, "manuel", cancellationToken);
    }

    public async Task RestoreAsync(string path, string? passphrase, CancellationToken cancellationToken)
    {
        Require(Permissions.CanBackup);
        await BackupInternal(null, "geri-yukleme-oncesi", cancellationToken);
        var temp = Path.Combine(DataDirectory, "restore-temp.db");
        var head = File.ReadAllBytes(path);
        if (head.Length >= 4 && head.AsSpan(0, 4).SequenceEqual("YLTB"u8))
        {
            if (string.IsNullOrWhiteSpace(passphrase))
                throw new YoltahException("YLT-YED-002", "Bu yedek parola ile korunuyor.");
            BackupCipher.Decrypt(path, temp, passphrase);
        }
        else File.Copy(path, temp, true);
        await using (var probe = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = temp, Pooling = false }.ToString()))
        {
            await probe.OpenAsync(cancellationToken);
            await using var cmd = probe.CreateCommand();
            cmd.CommandText = "PRAGMA integrity_check;";
            var result = (string?)await cmd.ExecuteScalarAsync(cancellationToken);
            if (!string.Equals(result, "ok", StringComparison.OrdinalIgnoreCase))
                throw new YoltahException("YLT-YED-003", "Yedek bütünlük denetimini geçemedi. Çalışan veri tabanı değiştirilmedi.");
        }
        SqliteConnection.ClearAllPools();
        foreach (var extra in new[] { DatabasePath + "-wal", DatabasePath + "-shm" })
            if (File.Exists(extra)) File.Delete(extra);
        File.Copy(temp, DatabasePath, true);
        File.Delete(temp);
        lock (_gate) _tariffs = null;
    }

    public async Task<IReadOnlyList<BackupInfo>> BackupHistoryAsync(CancellationToken cancellationToken)
    {
        RequireRead();
        await using var db = Create();
        return await db.Backups.AsNoTracking().OrderByDescending(x => x.At).Take(50)
            .Select(x => new BackupInfo(x.At, x.Path, x.Kind, x.Succeeded, x.SizeBytes.ToString())).ToListAsync(cancellationToken);
    }

    private async Task<BackupInfo> BackupInternal(string? passphrase, string kind, CancellationToken ct)
    {
        var folder = Path.Combine(DataDirectory, "yedek");
        Directory.CreateDirectory(folder);
        var temp = Path.Combine(folder, "olusan-" + Guid.NewGuid().ToString("N") + ".db");
        var destination = new SqliteConnectionStringBuilder { DataSource = temp, Pooling = false, Mode = SqliteOpenMode.ReadWriteCreate }.ToString();
        await using (var source = new SqliteConnection(_connection))
        await using (var dest = new SqliteConnection(destination))
        {
            await source.OpenAsync(ct);
            await dest.OpenAsync(ct);
            source.BackupDatabase(dest);
        }
        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        var finalPath = Path.Combine(folder, "yoltah-" + stamp + (string.IsNullOrWhiteSpace(passphrase) ? ".db" : ".yoltahbak"));
        if (string.IsNullOrWhiteSpace(passphrase))
            File.Move(temp, finalPath, true);
        else
        {
            BackupCipher.Encrypt(temp, finalPath, passphrase);
            File.Delete(temp);
        }
        var info = new FileInfo(finalPath);
        var hash = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(finalPath, ct)));
        await using var db = Create();
        db.Backups.Add(new Data.BackupRow { At = DateTime.Now, Path = finalPath, Kind = kind, SizeBytes = info.Length, Sha256 = hash, Succeeded = true, Message = string.IsNullOrWhiteSpace(passphrase) ? "Düz dosya" : "Parola korumalı" });
        await db.SaveChangesAsync(ct);
        var old = Directory.GetFiles(folder).OrderByDescending(File.GetCreationTimeUtc).Skip(30);
        foreach (var file in old)
        {
            try { File.Delete(file); } catch { /* saklama temizliği başarısız olsa da yedek durur */ }
        }
        return new BackupInfo(DateTime.Now, finalPath, kind, true, info.Length.ToString());
    }

    private sealed class TariffFile
    {
        public int Year { get; set; }
        public string Version { get; set; } = "";
        public DateOnly ValidFrom { get; set; }
        public DateOnly? ValidTo { get; set; }
        public string? Source { get; set; }
        public List<TariffBandFile>? Bands { get; set; }
    }

    private sealed class TariffBandFile
    {
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public int? MinEk { get; set; }
        public int? MaxEkExclusive { get; set; }
        public int? MinDerece { get; set; }
        public int? MaxDerece { get; set; }
        public decimal Daily { get; set; }
        public int Priority { get; set; }
        public bool InspectorBase { get; set; }
    }
}

internal static class BackupCipher
{
    public static void Encrypt(string source, string dest, string passphrase)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var nonce = RandomNumberGenerator.GetBytes(12);
        var key = Rfc2898DeriveBytes.Pbkdf2(passphrase, salt, Data.Secret.Iterations, HashAlgorithmName.SHA256, 32);
        var plain = File.ReadAllBytes(source);
        var cipher = new byte[plain.Length];
        var tag = new byte[16];
        using var aes = new AesGcm(key, 16);
        aes.Encrypt(nonce, plain, cipher, tag);
        using var fs = File.Create(dest);
        fs.Write("YLTB"u8);
        fs.Write(salt);
        fs.Write(nonce);
        fs.Write(tag);
        fs.Write(cipher);
    }

    public static void Decrypt(string source, string dest, string passphrase)
    {
        var all = File.ReadAllBytes(source);
        var salt = all.AsSpan(4, 16).ToArray();
        var nonce = all.AsSpan(20, 12).ToArray();
        var tag = all.AsSpan(32, 16).ToArray();
        var cipher = all.AsSpan(48).ToArray();
        var key = Rfc2898DeriveBytes.Pbkdf2(passphrase, salt, Data.Secret.Iterations, HashAlgorithmName.SHA256, 32);
        var plain = new byte[cipher.Length];
        using var aes = new AesGcm(key, 16);
        aes.Decrypt(nonce, cipher, tag, plain);
        File.WriteAllBytes(dest, plain);
    }
}

internal static class FileLog
{
    public static void Write(string dataDirectory, string code)
    {
        try
        {
            var dir = Path.Combine(dataDirectory, "log");
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "yoltah.log");
            File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + code + Environment.NewLine);
            if (new FileInfo(path).Length > 2_000_000)
            {
                File.Move(path, Path.Combine(dir, "yoltah-" + DateTime.Now.ToString("yyyyMMddHHmmss") + ".log"), true);
                foreach (var old in Directory.GetFiles(dir, "yoltah-*.log").OrderByDescending(f => f).Skip(5))
                    File.Delete(old);
            }
        }
        catch
        {
            // Log yazılamazsa mali işlem ayrıca geri alınır.
        }
    }
}
