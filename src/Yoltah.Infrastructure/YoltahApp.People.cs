using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Yoltah.Application;
using Yoltah.Domain;
using Data = Yoltah.Infrastructure.Data;

namespace Yoltah.Infrastructure;

public sealed partial class YoltahApp
{
    public async Task<BootstrapResult> InitializeAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (File.Exists(DatabasePath))
            {
                await using var probe = new SqliteConnection(_connection);
                await probe.OpenAsync(cancellationToken);
                await using var cmd = probe.CreateCommand();
                cmd.CommandText = "PRAGMA integrity_check;";
                var result = (string?)await cmd.ExecuteScalarAsync(cancellationToken);
                if (!string.Equals(result, "ok", StringComparison.OrdinalIgnoreCase))
                    return new BootstrapResult(false, false, "Veri tabanı bütünlük denetimini geçemedi. Dosya korundu; yedekten geri yükleyin. Kod: YLT-DB-002");
            }
            await using var db = Create();
            await db.Database.EnsureCreatedAsync(cancellationToken);
            await EnsureColumn(db, "PermanentAssignments", "LinkedSpouseRegistry", "TEXT NOT NULL DEFAULT ''", cancellationToken);
            Data.CatalogSeed.Apply(db);
            if (await db.Users.AnyAsync(cancellationToken))
            {
                var last = await db.Backups.Where(x => x.Succeeded).OrderByDescending(x => x.At).Select(x => (DateTime?)x.At).FirstOrDefaultAsync(cancellationToken);
                if (last is null || last.Value.Date < DateTime.Today)
                {
                    try { await BackupInternal(null, "gunluk", cancellationToken); }
                    catch { FileLog.Write(DataDirectory, "YLT-YED-001"); }
                }
            }
            return new BootstrapResult(true, !await db.Users.AnyAsync(cancellationToken), null);
        }
        catch (IOException)
        {
            return new BootstrapResult(false, false, "Veri klasörüne yazılamadı veya disk doldu. Yeni boş veri tabanı oluşturulmadı. Kod: YLT-IO-001");
        }
        catch (Exception)
        {
            FileLog.Write(DataDirectory, "YLT-DB-001");
            return new BootstrapResult(false, false, "Veri tabanı açılamadı. Mevcut dosya silinmedi. Kod: YLT-DB-001");
        }
    }

    private static async Task EnsureColumn(Data.AppDbContext db, string table, string column, string definition, CancellationToken cancellationToken)
    {
        var connection = db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);
        await using var check = connection.CreateCommand();
        check.CommandText = $"SELECT COUNT(*) FROM pragma_table_info('{table}') WHERE name = '{column}'";
        var count = Convert.ToInt32(await check.ExecuteScalarAsync(cancellationToken));
        if (count > 0)
            return;
        await using var alter = connection.CreateCommand();
        alter.CommandText = $"ALTER TABLE \"{table}\" ADD COLUMN \"{column}\" {definition}";
        await alter.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<AuthSession> SetupAdminAsync(SetupRequest request, CancellationToken cancellationToken)
    {
        Data.Secret.ValidatePassword(request.Password, request.Username);
        await using var db = Create();
        if (await db.Users.AnyAsync(cancellationToken))
            throw new YoltahException("YLT-AUTH-004", "Yönetici zaten oluşturulmuş.");
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.DisplayName))
            throw new YoltahException("YLT-AUTH-003", "Kullanıcı adı ve ad soyad zorunludur.");
        var (hash, salt) = Data.Secret.Hash(request.Password);
        var user = new Data.UserRow
        {
            Username = request.Username.Trim(),
            DisplayName = request.DisplayName.Trim(),
            PasswordHash = hash,
            PasswordSalt = salt,
            Iterations = Data.Secret.Iterations,
            Role = AppRole.SistemYoneticisi
        };
        db.Users.Add(user);
        var institution = await db.Institutions.FirstAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(request.InstitutionName))
            institution.Name = request.InstitutionName.Trim();
        await db.SaveChangesAsync(cancellationToken);
        Session = new AuthSession(user.Id, user.Username, user.DisplayName, user.Role);
        await Audit(db, "KURULUM", "Users", user.Id.ToString(), "İlk yönetici oluşturuldu.", null, null, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return Session;
    }

    public async Task<AuthSession> LoginAsync(string username, string password, CancellationToken cancellationToken)
    {
        await using var db = Create();
        var user = await db.Users.FirstOrDefaultAsync(x => x.Username == username.Trim(), cancellationToken);
        if (user is null || !user.IsActive || !Data.Secret.Verify(password, user.PasswordHash, user.PasswordSalt, user.Iterations))
            throw new YoltahException("YLT-AUTH-005", "Kullanıcı adı veya parola hatalı.");
        Session = new AuthSession(user.Id, user.Username, user.DisplayName, user.Role);
        await Audit(db, "GIRIS", "Users", user.Id.ToString(), "Oturum açıldı.", null, null, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return Session;
    }

    public void Logout() => Session = null;

    public async Task<OverviewData> OverviewAsync(CancellationToken cancellationToken)
    {
        RequireRead();
        await using var db = Create();
        var start = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var end = start.AddMonths(1);
        var totals = await db.Calculations.AsNoTracking()
            .Where(x => x.State == CalculationState.Kesinlesti && x.CalculatedAt >= start && x.CalculatedAt < end)
            .Select(x => x.TotalKurus ?? 0).ToListAsync(cancellationToken);
        var completed = totals.Count;
        var pending = await db.Calculations.AsNoTracking().CountAsync(x => x.State == CalculationState.Taslak || x.State == CalculationState.Hesaplandi, cancellationToken);
        var open = await db.Advances.AsNoTracking().CountAsync(x => x.State != AdvanceState.MahsupEdildi, cancellationToken);
        var missing = await db.Stays.AsNoTracking().CountAsync(x => !x.FreeOrInstitutionPaid && (x.InvoiceNumber == null || x.InvoiceNumber == ""), cancellationToken);
        var recent = await db.Audits.AsNoTracking().OrderByDescending(x => x.At).Take(8)
            .Select(x => x.At.ToString("dd.MM.yyyy HH:mm") + "  " + x.Action + "  " + x.EntityName).ToListAsync(cancellationToken);
        return new OverviewData(MoneyPolicy.Format(totals.Sum()), completed, pending, open, missing, recent);
    }

    public async Task<Paged<PersonnelRow>> SearchPersonnelAsync(string? term, bool includePassive, int page, int pageSize, CancellationToken cancellationToken)
    {
        RequireRead();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 10, 100);
        await using var db = Create();
        var query = db.Personnel.AsNoTracking().AsQueryable();
        if (!includePassive) query = query.Where(x => x.IsActive);
        if (!string.IsNullOrWhiteSpace(term))
        {
            var t = term.Trim();
            query = query.Where(x => x.FirstName.Contains(t) || x.LastName.Contains(t) || x.RegistryNumber.Contains(t) || x.Title.Contains(t));
        }
        var total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderBy(x => x.LastName).ThenBy(x => x.FirstName).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        var items = rows.Select(x => new Application.PersonnelRow(x.Id, (x.FirstName + " " + x.LastName).Trim(), x.RegistryNumber, x.Title, TurkishLabels.Statute(x.Statute), x.AylikDerecesi, x.EkGosterge, x.GorevYeri, x.IsActive, x.IsSample)).ToList();
        return new Paged<Application.PersonnelRow>(items, total, page, pageSize);
    }

    public async Task<PersonnelEdit?> GetPersonnelAsync(long id, CancellationToken cancellationToken)
    {
        RequireRead();
        await using var db = Create();
        var x = await db.Personnel.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        return x is null ? null : ToEdit(x);
    }

    public async Task<IReadOnlyList<PersonnelChangeRow>> PersonnelHistoryAsync(long id, CancellationToken cancellationToken)
    {
        RequireRead();
        await using var db = Create();
        return await db.PersonnelChanges.AsNoTracking().Where(x => x.PersonnelId == id).OrderByDescending(x => x.At)
            .Select(x => new Application.PersonnelChangeRow(x.At, x.Field, x.OldValue, x.NewValue)).ToListAsync(cancellationToken);
    }

    public async Task<long> SavePersonnelAsync(PersonnelEdit edit, CancellationToken cancellationToken)
    {
        Require(Permissions.CanEditPersonnel);
        ValidatePerson(edit);
        await using var db = Create();
        var registry = edit.RegistryNumber.Trim();
        if (await db.Personnel.AnyAsync(x => x.RegistryNumber == registry && x.Id != edit.Id, cancellationToken))
            throw new YoltahException("YLT-PRS-001", "Bu sicil numarası kayıtlı.");
        Data.PersonnelRow entity;
        if (edit.Id is null)
        {
            entity = new Data.PersonnelRow();
            db.Personnel.Add(entity);
        }
        else
        {
            entity = await db.Personnel.Include(x => x.Changes).FirstAsync(x => x.Id == edit.Id, cancellationToken);
            Track(entity, edit);
        }
        Apply(entity, edit);
        entity.UpdatedAt = DateTime.Now;
        await db.SaveChangesAsync(cancellationToken);
        await Audit(db, edit.Id is null ? "EKLE" : "GUNCELLE", "Personnel", entity.Id.ToString(), entity.RegistryNumber, null, null, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return entity.Id;
    }

    public async Task SetPersonnelActiveAsync(long id, bool active, CancellationToken cancellationToken)
    {
        Require(Permissions.CanEditPersonnel);
        await using var db = Create();
        var entity = await db.Personnel.FirstAsync(x => x.Id == id, cancellationToken);
        entity.Changes.Add(new Data.PersonnelChangeRow { At = DateTime.Now, Field = "Aktif", OldValue = entity.IsActive.ToString(), NewValue = active.ToString() });
        entity.IsActive = active;
        entity.UpdatedAt = DateTime.Now;
        await Audit(db, active ? "AKTIF" : "PASIF", "Personnel", id.ToString(), "Geçmiş mali kayıtlar duruyor.", null, null, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<IReadOnlyList<string>> ExcelHeadersAsync(string path, CancellationToken cancellationToken) =>
        Task.FromResult(ExcelSheets.Headers(path));

    public Task<ExcelPreview> PreviewPersonnelExcelAsync(string path, IReadOnlyDictionary<string, string> map, CancellationToken cancellationToken)
    {
        Require(Permissions.CanEditPersonnel);
        return Task.FromResult(ExcelSheets.PreviewPersonnel(path, map));
    }

    public async Task<ImportResult> ImportPersonnelAsync(string path, IReadOnlyDictionary<string, string> map, CancellationToken cancellationToken)
    {
        Require(Permissions.CanEditPersonnel);
        List<ParsedPerson> preview;
        try
        {
            preview = ExcelSheets.ReadPersonnel(path, map);
        }
        catch (YoltahException)
        {
            throw;
        }
        catch (Exception)
        {
            throw new YoltahException("YLT-DOSYA-007", "Excel dosyası okunamadı. Kayıtlar değiştirilmedi.");
        }
        await using var db = Create();
        var existing = await db.Personnel.Select(x => x.RegistryNumber).ToListAsync(cancellationToken);
        var known = existing.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var saved = 0;
        var errors = new List<string>();
        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
        foreach (var row in preview)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (row.Error is not null)
            {
                errors.Add(row.Error);
                continue;
            }
            if (!known.Add(row.Edit!.RegistryNumber))
            {
                errors.Add($"Satır {row.RowNumber}: sicil mükerrer.");
                continue;
            }
            var entity = new Data.PersonnelRow { UpdatedAt = DateTime.Now };
            Apply(entity, row.Edit);
            db.Personnel.Add(entity);
            saved++;
        }
        await db.SaveChangesAsync(cancellationToken);
        await Audit(db, "AKTAR", "Personnel", saved.ToString(), "Excel aktarımı", null, null, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return new ImportResult(saved, errors.Count, errors);
    }

    public Task<string> WritePersonnelTemplateAsync(string path, CancellationToken cancellationToken)
    {
        ExcelSheets.WriteTemplate(path);
        return Task.FromResult(path);
    }

    public async Task LoadSamplesAsync(CancellationToken cancellationToken)
    {
        Require(Permissions.CanEditPersonnel);
        await using var db = Create();
        if (await db.Personnel.AnyAsync(x => x.IsSample, cancellationToken))
            return;
        var samples = new (string Ad, string Soyad, string Sicil, string Unvan, int Derece, int Ek)[]
        {
            ("Ayşe", "Demir", "ORNEK-1001", "İnfaz ve koruma memuru", 8, 1600),
            ("Mehmet", "Kaya", "ORNEK-1002", "İnfaz ve koruma başmemuru", 5, 2200),
            ("Selin", "Acar", "ORNEK-1003", "Şoför", 10, 0),
            ("Kerem", "Yıldız", "ORNEK-1004", "Memur", 3, 3600),
            ("Deniz", "Şahin", "ORNEK-1005", "Şube müdürü", 1, 6400),
            ("Ece", "Koç", "ORNEK-1006", "Kurum müdürü", 1, 8000)
        };
        foreach (var sample in samples)
        {
            db.Personnel.Add(new Data.PersonnelRow
            {
                FirstName = sample.Ad,
                LastName = sample.Soyad + " (Örnek)",
                RegistryNumber = sample.Sicil,
                Title = sample.Unvan,
                Statute = EmploymentStatute.Memur4A,
                DepartmentName = "Örnek mutemetlik",
                KadroDerecesi = sample.Derece,
                AylikDerecesi = sample.Derece,
                Kademe = 1,
                EkGosterge = sample.Ek,
                GorevYeri = "Örnek Kapalı Ceza İnfaz Kurumu",
                MemuriyetMahalli = "Örnek ilçe",
                IsActive = true,
                IsSample = true,
                UpdatedAt = DateTime.Now
            });
        }
        await Audit(db, "ORNEK", "Personnel", "6", "Örnek personel yüklendi.", null, null, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static PersonnelEdit ToEdit(Data.PersonnelRow x) => new(
        x.Id, x.FirstName, x.LastName, x.RegistryNumber, x.Title, x.Statute, x.IsExternalSecurity, x.DepartmentName,
        x.KadroDerecesi, x.AylikDerecesi, x.Kademe, x.EkGosterge, x.GorevYeri, x.MemuriyetMahalli, x.StartDate, x.IsActive, x.IsSample);

    private static void Apply(Data.PersonnelRow entity, PersonnelEdit edit)
    {
        entity.FirstName = edit.FirstName.Trim();
        entity.LastName = edit.LastName.Trim();
        entity.RegistryNumber = edit.RegistryNumber.Trim();
        entity.Title = edit.Title.Trim();
        entity.Statute = edit.Statute;
        entity.IsExternalSecurity = edit.IsExternalSecurity;
        entity.DepartmentName = edit.DepartmentName.Trim();
        entity.KadroDerecesi = edit.KadroDerecesi;
        entity.AylikDerecesi = edit.AylikDerecesi;
        entity.Kademe = edit.Kademe;
        entity.EkGosterge = edit.EkGosterge;
        entity.GorevYeri = edit.GorevYeri.Trim();
        entity.MemuriyetMahalli = edit.MemuriyetMahalli.Trim();
        entity.StartDate = edit.StartDate;
        entity.IsActive = edit.IsActive;
        entity.IsSample = edit.IsSample;
    }

    private static void Track(Data.PersonnelRow entity, PersonnelEdit edit)
    {
        void Add(string field, string oldValue, string newValue)
        {
            if (oldValue != newValue)
                entity.Changes.Add(new Data.PersonnelChangeRow { At = DateTime.Now, Field = field, OldValue = oldValue, NewValue = newValue });
        }
        Add("Ad", entity.FirstName, edit.FirstName.Trim());
        Add("Soyad", entity.LastName, edit.LastName.Trim());
        Add("Unvan", entity.Title, edit.Title.Trim());
        Add("Derece", entity.AylikDerecesi.ToString(), edit.AylikDerecesi.ToString());
        Add("Ek gösterge", entity.EkGosterge.ToString(), edit.EkGosterge.ToString());
        Add("Statü", entity.Statute.ToString(), edit.Statute.ToString());
    }

    private static void ValidatePerson(PersonnelEdit edit)
    {
        if (string.IsNullOrWhiteSpace(edit.FirstName) || string.IsNullOrWhiteSpace(edit.LastName) || string.IsNullOrWhiteSpace(edit.RegistryNumber))
            throw new YoltahException("YLT-PRS-002", "Ad, soyad ve sicil zorunludur.");
        if (edit.KadroDerecesi is < 1 or > 15 || edit.AylikDerecesi is < 1 or > 15 || edit.EkGosterge < 0 || edit.Kademe < 0)
            throw new YoltahException("YLT-PRS-003", "Derece, kademe veya ek gösterge geçersiz.");
    }
}
