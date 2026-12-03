using Yoltah.Domain;

namespace Yoltah.Application;

public sealed record BootstrapResult(bool Ok, bool NeedsSetup, string? Error);

public sealed record AuthSession(long UserId, string Username, string DisplayName, AppRole Role);

public sealed record SetupRequest(string Username, string DisplayName, string Password, string InstitutionName);

public sealed record PersonnelEdit(
    long? Id,
    string FirstName,
    string LastName,
    string RegistryNumber,
    string Title,
    EmploymentStatute Statute,
    bool IsExternalSecurity,
    string DepartmentName,
    int KadroDerecesi,
    int AylikDerecesi,
    int Kademe,
    int EkGosterge,
    string GorevYeri,
    string MemuriyetMahalli,
    DateOnly? StartDate,
    bool IsActive,
    bool IsSample);

public sealed record PersonnelRow(
    long Id,
    string FullName,
    string RegistryNumber,
    string Title,
    string Statute,
    int AylikDerecesi,
    int EkGosterge,
    string GorevYeri,
    bool IsActive,
    bool IsSample);

public sealed record PersonnelChangeRow(DateTime At, string Field, string? OldValue, string? NewValue);

public sealed record Paged<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public sealed record ExcelRowPreview(int RowNumber, string Summary, bool Ok, string? Error);

public sealed record ExcelPreview(IReadOnlyList<string> Headers, IReadOnlyList<ExcelRowPreview> Rows);

public sealed record ImportResult(int Saved, int Rejected, IReadOnlyList<string> Errors);

public sealed record TemporarySave(
    long? DutyId,
    long PersonnelId,
    string Number,
    DateOnly AssignmentDate,
    TemporaryMissionKind Kind,
    string Reason,
    string Origin,
    string Province,
    string District,
    string Place,
    bool? InsideMahalli,
    bool MahalliVerified,
    DateTime Departure,
    DateTime Return,
    bool OfficialVehicle,
    int PriorDays,
    bool PriorConfirmed,
    long AdvanceKurus,
    string? Notes,
    InspectionScope Inspection,
    IReadOnlyList<AccommodationInput> Stays,
    IReadOnlyList<ExpenseInput> Transport,
    IReadOnlyList<ExpenseInput> Other,
    bool Finalize);

public sealed record PermanentSave(
    long? Id,
    long PersonnelId,
    string OldPlace,
    string NewPlace,
    DateOnly AssignmentDate,
    string Approval,
    string OldMahalli,
    string NewMahalli,
    DateTime TravelStart,
    DateTime TravelEnd,
    decimal DistanceKilometers,
    string? DistanceSource,
    long TransportKurus,
    long AdvanceKurus,
    IReadOnlyList<FamilyMemberInput> Family,
    bool Finalize,
    bool PartialTime = false,
    bool SubjectTo6245 = false,
    bool AlreadyHasContinuousDuty = false,
    bool HalfDistanceAsSpouse = false,
    string? LinkedSpouseRegistry = null);

public sealed record EscortSave(
    string Number,
    DateOnly AssignmentDate,
    TemporaryMissionKind Kind,
    string Reason,
    string Origin,
    string Province,
    string District,
    DateTime Departure,
    DateTime Return,
    bool OfficialVehicle,
    bool? InsideMahalli,
    bool MahalliVerified,
    int PriorDays,
    bool PriorConfirmed,
    IReadOnlyList<EscortPersonSave> People,
    bool Finalize,
    IReadOnlyList<SharedExpenseInput>? Shared = null);

public sealed class SharedExpenseInput
{
    public string InvoiceNumber { get; init; } = "";
    public long TotalKurus { get; init; }
    public DateOnly Date { get; init; }
    public bool InstitutionPaid { get; init; }
    public bool EqualSplit { get; init; }
    public IReadOnlyList<SharedPersonAmount> People { get; init; } = [];
}

public sealed class SharedPersonAmount
{
    public long PersonnelId { get; init; }
    public long? AmountKurus { get; init; }
    public bool Free { get; init; }
}

public sealed record EscortPersonSave(
    long PersonnelId,
    long AdvanceKurus,
    IReadOnlyList<AccommodationInput> Stays,
    IReadOnlyList<ExpenseInput> Transport,
    IReadOnlyList<ExpenseInput> Other);

public sealed record EscortPersonView(string Name, string Registry, CalculationOutcome Outcome, string? Error);

public sealed record HistoryRow(
    long CalculationId,
    string Number,
    string Module,
    string Personnel,
    string Registry,
    DateTime Departure,
    string State,
    string Verification,
    string Total,
    bool IsSample);

public sealed record CalculationDetail(long Id, CalculationState State, string SnapshotName, CalculationOutcome Outcome, long? OwnerId);

public sealed record AdvanceEdit(
    long? Id,
    string Number,
    long PersonnelId,
    long? CalculationId,
    DateOnly AdvanceDate,
    long AmountKurus,
    string? Notes);

public sealed record AdvanceRow(
    long Id,
    string Number,
    string Personnel,
    string Advance,
    string? Total,
    string? Payable,
    string? Refund,
    DateOnly? Due,
    string State,
    bool Overdue);

public sealed record TariffRow(long Id, int Year, string Version, string Period, string Verification, string Source);

public sealed record RuleRow(string Code, string Name, string Article, string Status, string Formula, string Scope);

public sealed record LocationEdit(
    long? Id,
    string Province,
    string District,
    string Settlement,
    string Classification,
    DateOnly? VerifiedOn,
    string? Notes,
    string? SourceDocument,
    DateOnly? ValidFrom,
    DateOnly? ValidTo);

public sealed record DistanceEdit(
    long? Id,
    string FromProvince,
    string FromDistrict,
    string ToProvince,
    string ToDistrict,
    decimal Kilometers,
    string Source,
    DateOnly UpdatedOn);

public sealed record InstitutionEdit(string Name, string UnitName, string Province, string District);

public sealed record UserEdit(long? Id, string Username, string DisplayName, AppRole Role, string? Password, bool IsActive);

public sealed record UserRow(long Id, string Username, string DisplayName, string Role, bool IsActive);

public sealed record OverviewData(
    string MonthTotal,
    int Completed,
    int Pending,
    int OpenAdvances,
    int MissingDocuments,
    IReadOnlyList<string> Recent);

public sealed record ReportQuery(DateOnly From, DateOnly To);

public sealed record ReportFigures(string Total, int Count, IReadOnlyList<ReportLine> Lines);

public sealed record ReportLine(string Label, string Amount, int Count);

public sealed record BackupInfo(DateTime At, string Path, string Kind, bool Succeeded, string Size);

public interface IYoltahApp
{
    string DatabasePath { get; }
    string DataDirectory { get; }
    AuthSession? Session { get; }
    Task<BootstrapResult> InitializeAsync(CancellationToken cancellationToken);
    Task<AuthSession> SetupAdminAsync(SetupRequest request, CancellationToken cancellationToken);
    Task<AuthSession> LoginAsync(string username, string password, CancellationToken cancellationToken);
    void Logout();

    Task<OverviewData> OverviewAsync(CancellationToken cancellationToken);
    Task<Paged<PersonnelRow>> SearchPersonnelAsync(string? term, bool includePassive, int page, int pageSize, CancellationToken cancellationToken);
    Task<PersonnelEdit?> GetPersonnelAsync(long id, CancellationToken cancellationToken);
    Task<IReadOnlyList<PersonnelChangeRow>> PersonnelHistoryAsync(long id, CancellationToken cancellationToken);
    Task<long> SavePersonnelAsync(PersonnelEdit edit, CancellationToken cancellationToken);
    Task SetPersonnelActiveAsync(long id, bool active, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>> ExcelHeadersAsync(string path, CancellationToken cancellationToken);
    Task<ExcelPreview> PreviewPersonnelExcelAsync(string path, IReadOnlyDictionary<string, string> map, CancellationToken cancellationToken);
    Task<ImportResult> ImportPersonnelAsync(string path, IReadOnlyDictionary<string, string> map, CancellationToken cancellationToken);
    Task<string> WritePersonnelTemplateAsync(string path, CancellationToken cancellationToken);
    Task LoadSamplesAsync(CancellationToken cancellationToken);

    Task<CalculationOutcome> PreviewTemporaryAsync(TemporarySave request, CancellationToken cancellationToken);
    Task<long> SaveTemporaryAsync(TemporarySave request, CancellationToken cancellationToken);
    Task<int> SuggestPriorDaysAsync(long personnelId, string province, string district, string reason, DateTime departure, CancellationToken cancellationToken);
    Task<CalculationOutcome> PreviewPermanentAsync(PermanentSave request, CancellationToken cancellationToken);
    Task<long> SavePermanentAsync(PermanentSave request, CancellationToken cancellationToken);
    Task<IReadOnlyList<EscortPersonView>> PreviewEscortAsync(EscortSave request, IProgress<int>? progress, CancellationToken cancellationToken);
    Task<int> SaveEscortAsync(EscortSave request, IProgress<int>? progress, CancellationToken cancellationToken);

    Task<Paged<HistoryRow>> SearchHistoryAsync(string? term, int page, int pageSize, CancellationToken cancellationToken);
    Task<CalculationDetail?> GetCalculationAsync(long id, CancellationToken cancellationToken);
    Task CancelAsync(long calculationId, string reason, CancellationToken cancellationToken);
    Task<long> CorrectAsync(long calculationId, CancellationToken cancellationToken);
    Task<CalculationOutcome> RecalculateDraftAsync(long draftCalculationId, CancellationToken cancellationToken);

    Task<IReadOnlyList<AdvanceRow>> AdvancesAsync(bool onlyOpen, CancellationToken cancellationToken);
    Task<long> SaveAdvanceAsync(AdvanceEdit edit, CancellationToken cancellationToken);
    Task SettleAdvanceAsync(long id, CancellationToken cancellationToken);

    Task<IReadOnlyList<TariffRow>> TariffsAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<RuleRow>> RulesAsync(CancellationToken cancellationToken);
    Task ImportTariffJsonAsync(string path, CancellationToken cancellationToken);
    Task MarkTariffVerifiedAsync(long id, CancellationToken cancellationToken);

    Task<IReadOnlyList<string>> ProvincesAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<LocationEdit>> LocationsAsync(CancellationToken cancellationToken);
    Task SaveLocationAsync(LocationEdit edit, CancellationToken cancellationToken);
    Task<IReadOnlyList<DistanceEdit>> DistancesAsync(string? term, CancellationToken cancellationToken);
    Task SaveDistanceAsync(DistanceEdit edit, CancellationToken cancellationToken);
    Task<ImportResult> ImportDistancesAsync(string path, CancellationToken cancellationToken);
    Task<decimal?> FindDistanceAsync(string fromProvince, string fromDistrict, string toProvince, string toDistrict, CancellationToken cancellationToken);

    Task<InstitutionEdit> InstitutionAsync(CancellationToken cancellationToken);
    Task SaveInstitutionAsync(InstitutionEdit edit, CancellationToken cancellationToken);
    Task<IReadOnlyList<UserRow>> UsersAsync(CancellationToken cancellationToken);
    Task SaveUserAsync(UserEdit edit, CancellationToken cancellationToken);

    Task<string> ExportPdfAsync(long calculationId, string path, CancellationToken cancellationToken);
    Task<string> ExportExcelAsync(long calculationId, string path, CancellationToken cancellationToken);
    Task<ReportFigures> ReportAsync(ReportQuery query, CancellationToken cancellationToken);
    Task<string> ExportReportAsync(ReportQuery query, string path, CancellationToken cancellationToken);

    Task<BackupInfo> BackupAsync(string? passphrase, CancellationToken cancellationToken);
    Task RestoreAsync(string path, string? passphrase, CancellationToken cancellationToken);
    Task<IReadOnlyList<BackupInfo>> BackupHistoryAsync(CancellationToken cancellationToken);
    string Version { get; }
}
