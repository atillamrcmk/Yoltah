using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Yoltah.Application;
using Yoltah.Domain;
using Yoltah.Infrastructure;
using Yoltah.Reporting;

namespace Yoltah.Desktop.ViewModels;

public partial class FamilyDraft : ObservableObject
{
    [ObservableProperty] private string _name = "";
    [ObservableProperty] private Choice<FamilyRelation>? _relation;
    [ObservableProperty] private bool _eligible = true;
    [ObservableProperty] private bool _spouseOfficer;
    [ObservableProperty] private Choice<SpouseRoute>? _route;
    [ObservableProperty] private bool _together = true;
    [ObservableProperty] private bool _paidElsewhere;
    public IReadOnlyList<Choice<SpouseRoute>> Routes { get; } =
    [
        new("Güzergâh belirsiz", SpouseRoute.Unspecified),
        new("Atanmadı", SpouseRoute.NotAppointed),
        new("Aynı yerden aynı yere", SpouseRoute.SamePlace),
        new("Farklı görev yeri", SpouseRoute.DifferentPlace)
    ];
    [ObservableProperty] private string _transport = "";
}

public partial class PermanentModel : ObservableObject, ILoadable
{
    private readonly YoltahApp _app;
    private int _searchGeneration;
    public PermanentModel(YoltahApp app) => _app = app;

    public ObservableCollection<PersonPick> People { get; } = [];
    public ObservableCollection<Choice<FamilyRelation>> Relations { get; } = Enum.GetValues<FamilyRelation>().Select(x => new Choice<FamilyRelation>(TurkishLabels.Relation(x), x)).ToList().ToObservable();
    public ObservableCollection<FamilyDraft> Family { get; } = [];
    public ObservableCollection<TextLine> Lines { get; } = [];
    public ObservableCollection<string> Findings { get; } = [];

    [ObservableProperty] private PersonPick? _person;
    [ObservableProperty] private string _oldPlace = "";
    [ObservableProperty] private string _newPlace = "";
    [ObservableProperty] private DateTime _assignment = DateTime.Today;
    [ObservableProperty] private string _approval = "";
    [ObservableProperty] private string _oldMahalli = "";
    [ObservableProperty] private string _newMahalli = "";
    [ObservableProperty] private string _fromProvince = "";
    [ObservableProperty] private string _fromDistrict = "";
    [ObservableProperty] private string _toProvince = "";
    [ObservableProperty] private string _toDistrict = "";
    [ObservableProperty] private string _kilometers = "";
    [ObservableProperty] private string _distanceSource = "Elle girildi";
    [ObservableProperty] private DateTime _travelStart = DateTime.Today;
    [ObservableProperty] private string _startClock = "08:00";
    [ObservableProperty] private DateTime _travelEnd = DateTime.Today;
    [ObservableProperty] private string _endClock = "18:00";
    [ObservableProperty] private string _transport = "";
    [ObservableProperty] private string _advance = "";
    [ObservableProperty] private string _total = "—";
    [ObservableProperty] private string _verification = "";
    [ObservableProperty] private string _personQuery = "";
    [ObservableProperty] private bool _partialTime;
    [ObservableProperty] private bool _subjectTo6245;
    [ObservableProperty] private bool _alreadyPaid;
    [ObservableProperty] private bool _halfDistance;
    [ObservableProperty] private string _linkedSpouse = "";
    [ObservableProperty] private string _status = "Mesafe uydurulmaz. Cetvelde yoksa elle girin.";

    public async Task LoadAsync()
    {
        await ReloadPeople(null);
    }

    partial void OnPersonQueryChanged(string value) => _ = ReloadPeople(value, ++_searchGeneration);

    private async Task ReloadPeople(string? term, int generation = 0)
    {
        if (generation != 0)
        {
            await Task.Delay(300);
            if (generation != _searchGeneration)
                return;
        }
        var page = await _app.SearchPersonnelAsync(string.IsNullOrWhiteSpace(term) ? null : term.Trim(), false, 1, 50, CancellationToken.None);
        var selected = Person?.Row.Id;
        People.Clear();
        foreach (var row in page.Items)
            People.Add(new PersonPick(row));
        Person = People.FirstOrDefault(x => x.Row.Id == selected) ?? Person;
    }

    [RelayCommand]
    private void AddFamily() => Family.Add(new FamilyDraft { Relation = Relations[0], Route = new Choice<SpouseRoute>("Güzergâh belirsiz", SpouseRoute.Unspecified) });

    [RelayCommand]
    private void RemoveFamily(FamilyDraft? row)
    {
        if (row is not null)
            Family.Remove(row);
    }

    [RelayCommand]
    private async Task FindDistanceAsync()
    {
        var km = await _app.FindDistanceAsync(FromProvince, FromDistrict, ToProvince, ToDistrict, CancellationToken.None);
        if (km is null)
        {
            Status = "Cetvelde kayıt yok. Kilometre tahmin edilmedi.";
            return;
        }
        Kilometers = km.Value.ToString(MoneyPolicy.Tr);
        DistanceSource = "Yerel mesafe cetveli";
    }

    [RelayCommand]
    private async Task CalculateAsync()
    {
        if (Person is null)
            return;
        try
        {
            var outcome = await _app.PreviewPermanentAsync(Build(false), CancellationToken.None);
            Total = Ui.Settled(outcome.TotalKurus, outcome.PreviewTotalKurus);
            Verification = TurkishLabels.Verification(outcome.Verification);
            Lines.Clear();
            foreach (var line in outcome.Lines)
                Lines.Add(new TextLine(line.Title + "  " + line.Formula, MoneyPolicy.Format(line.RoundedKurus)));
            Findings.Clear();
            foreach (var finding in outcome.Findings)
                Findings.Add(finding.Message);
            Status = outcome.CanFinalize ? "Kesinleştirilebilir." : "Kesin sonuç üretilmedi.";
        }
        catch (Exception ex)
        {
            Ui.Fail(_app, ex);
        }
    }

    [RelayCommand]
    private async Task SaveAsync(string mode)
    {
        if (Person is null)
            return;
        try
        {
            await _app.SavePermanentAsync(Build(mode == "kesin"), CancellationToken.None);
            Status = mode == "kesin" ? "Sürekli görev kaydı kesinleşti. Resmî ödeme emri değildir." : "Taslak kaydedildi.";
        }
        catch (Exception ex)
        {
            Ui.Fail(_app, ex);
        }
    }

    private PermanentSave Build(bool finalize) => new(
        null, Person!.Row.Id, OldPlace, NewPlace, DateOnly.FromDateTime(Assignment), Approval, OldMahalli, NewMahalli,
        Ui.At(TravelStart, StartClock, 8), Ui.At(TravelEnd, EndClock, 18),
        decimal.TryParse(Kilometers, System.Globalization.NumberStyles.Number, MoneyPolicy.Tr, out var km) ? km : 0,
        DistanceSource, Ui.Kurus(Transport), Ui.Kurus(Advance),
        Family.Select(x => new FamilyMemberInput
        {
            Relation = x.Relation?.Value ?? FamilyRelation.Diger,
            Eligible = x.Eligible,
            CivilServantSpouse = x.SpouseOfficer,
            SpouseRoute = x.SpouseOfficer ? x.Route?.Value ?? SpouseRoute.Unspecified : SpouseRoute.NotApplicable,
            TravelsWithOfficer = x.Together,
            PaidOnLinkedRecord = x.PaidElsewhere,
            TransportKurus = Ui.Kurus(x.Transport),
            DisplayName = x.Name
        }).ToList(), finalize, PartialTime, SubjectTo6245, AlreadyPaid, HalfDistance, LinkedSpouse);
}

public sealed record EscortLine(string Name, string Registry, string Total, string State, string Note);
public sealed record ShareLine(string Name, string Documented, string Cap, string Payable);

public partial class EscortModel : ObservableObject, ILoadable
{
    private readonly YoltahApp _app;
    private CancellationTokenSource? _cancel;

    public EscortModel(YoltahApp app) => _app = app;

    public TransferCostModel Transfer { get; } = new();
    public CollectiveTravelModel Collective { get; } = new();

    public ObservableCollection<PersonPick> People { get; } = [];
    public ObservableCollection<EscortLine> Results { get; } = [];
    public ObservableCollection<ShareLine> Shares { get; } = [];
    public ObservableCollection<Choice<TemporaryMissionKind>> Kinds { get; } = Enum.GetValues<TemporaryMissionKind>().Select(x => new Choice<TemporaryMissionKind>(TurkishLabels.Mission(x), x)).ToList().ToObservable();
    public ObservableCollection<Choice<int>> MahalliModes { get; } =
    [
        new("Mahalli doğrulanmadı", 0),
        new("Doğrulanmış mahalli içi", 1),
        new("Doğrulanmış mahalli dışı", 2)
    ];

    [ObservableProperty] private string _number = "";
    [ObservableProperty] private DateTime _assignment = DateTime.Today;
    [ObservableProperty] private Choice<TemporaryMissionKind>? _kind;
    [ObservableProperty] private string _reason = "";
    [ObservableProperty] private string _origin = "";
    [ObservableProperty] private string _province = "";
    [ObservableProperty] private string _district = "";
    [ObservableProperty] private Choice<int>? _mahalli;
    [ObservableProperty] private DateTime _departDay = DateTime.Today;
    [ObservableProperty] private string _departClock = "08:00";
    [ObservableProperty] private DateTime _returnDay = DateTime.Today;
    [ObservableProperty] private string _returnClock = "20:00";
    [ObservableProperty] private bool _officialVehicle = true;
    [ObservableProperty] private string _prior = "0";
    [ObservableProperty] private bool _priorConfirmed;
    [ObservableProperty] private string _invoiceNumber = "";
    [ObservableProperty] private DateTime _invoiceDate = DateTime.Today;
    [ObservableProperty] private string _invoiceTotal = "";
    [ObservableProperty] private bool _equalSplit;
    [ObservableProperty] private bool _institutionPaid;
    [ObservableProperty] private string _progress = "";
    [ObservableProperty] private string _status = "Ortak faturada kişi tutarı varsa onu kullanın. Eşit bölüşüm taslak kalır.";

    public async Task LoadAsync()
    {
        Kind ??= Kinds.First(x => x.Value == TemporaryMissionKind.HukumluTutukluSevki);
        Mahalli ??= MahalliModes[0];
        var page = await _app.SearchPersonnelAsync(null, false, 1, 100, CancellationToken.None);
        People.Clear();
        foreach (var row in page.Items)
            People.Add(new PersonPick(row));
    }

    [RelayCommand]
    private void CancelRun() => _cancel?.Cancel();

    [RelayCommand]
    private async Task CalculateAsync() => await RunAsync(false);

    [RelayCommand]
    private async Task SaveAsync() => await RunAsync(true);

    [RelayCommand]
    private async Task FillSampleAsync()
    {
        try
        {
            await EnsureSamplePeople();
            await LoadAsync();
            Number = "SVK-2026-001";
            Assignment = new DateTime(2026, 11, 24);
            Kind = Kinds.First(x => x.Value == TemporaryMissionKind.HukumluTutukluSevki);
            Reason = "Hükümlü ve tutuklu sevki. Anonim örnek. Kişi kimliği, plaka ve kurum hareketi yok.";
            Origin = "Örnek birim";
            Province = "Örnek il";
            District = "Örnek ilçe";
            Mahalli = MahalliModes[2];
            DepartDay = new DateTime(2026, 11, 24);
            DepartClock = "08:00";
            ReturnDay = new DateTime(2026, 11, 26);
            ReturnClock = "18:00";
            OfficialVehicle = true;
            Prior = "0";
            PriorConfirmed = true;
            InvoiceNumber = "F-SVK-2026";
            InvoiceDate = new DateTime(2026, 11, 24);
            InvoiceTotal = "2400";
            InstitutionPaid = false;
            EqualSplit = false;
            foreach (var person in People)
            {
                var sample = person.Row.RegistryNumber.StartsWith("SVK-", StringComparison.Ordinal);
                person.Chosen = sample;
                person.Advance = sample ? "0" : "";
                person.Transport = "";
                person.Share = sample ? "800" : "";
            }
            var request = BuildRequest(false);
            if (request is null)
                return;
            var views = await _app.PreviewEscortAsync(request, null, CancellationToken.None);
            ShowPreview(views);
            var saved = await _app.SaveEscortAsync(request, null, CancellationToken.None);
            FillTransfer();
            Collective.Office = "Örnek daire";
            Collective.Institution = "Örnek Kurum";
            Collective.Month = "Kasım";
            Collective.Year = "2026";
            Collective.Number = Number;
            Collective.Place = "Örnek il / Örnek ilçe";
            Collective.TransportKind = "Resmî araç";
            Collective.PreparedBy = "Ayşe Yönetici";
            Collective.Approver = "Birim yetkilisi";
            Collective.IssuedOn = "26.11.2026";
            Collective.LoadSampleCommand.Execute(null);
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "YOLTAH-sevk-ornek");
            var banner = "YOLTAH taslağı. Resmî onaylı belge değildir. Kesin tahakkuk değildir. Hükümlü kimliği yoktur.";
            var peopleRows = Results.Select(x => (x.Name + " " + x.Registry, x.Total + " — " + x.State, x.Note)).ToList();
            void WriteBundle(string target)
            {
                Directory.CreateDirectory(target);
                DraftPdf.WriteRows(Path.Combine(target, "sevk-personel-dokumu.pdf"), "Sevk personel dökümü", banner, peopleRows);
                TransferSheet.Write(Path.Combine(target, "sevk-personel-dokumu.xlsx"), banner, peopleRows);
                Transfer.WriteDocuments(target, "sevk-gideri");
                Collective.ExportTo(target);
            }
            try
            {
                WriteBundle(folder);
            }
            catch (IOException)
            {
                folder = Path.Combine(folder, "okunur");
                WriteBundle(folder);
            }
            Status = saved + " personel taslak kaydedildi. Belgeler: " + folder;
        }
        catch (Exception ex)
        {
            Ui.Fail(_app, ex);
        }
    }

    private async Task EnsureSamplePeople()
    {
        await SaveSample("SVK-01", "Sürücü", "Örnek", "Şoför", EmploymentStatute.Memur4A, 4, 0);
        await SaveSample("SVK-02", "Çavuş", "Örnek", "Jandarma uzman çavuş", EmploymentStatute.UzmanErbas, 1, 3600);
        await SaveSample("SVK-03", "Memur", "Örnek", "İnfaz ve koruma memuru", EmploymentStatute.Memur4A, 8, 0);
    }

    private async Task SaveSample(string registry, string first, string last, string title, EmploymentStatute statute, int degree, int ek)
    {
        var found = await _app.SearchPersonnelAsync(registry, true, 1, 20, CancellationToken.None);
        if (found.Items.Any(x => x.RegistryNumber == registry))
            return;
        await _app.SavePersonnelAsync(new PersonnelEdit(null, first, last, registry, title, statute, false, "Örnek birim", degree, degree, 1, ek, "Örnek birim", "Örnek ilçe", new DateOnly(2020, 1, 1), true, true), CancellationToken.None);
    }

    private void FillTransfer()
    {
        Transfer.StageId = "SVK-E1";
        Transfer.Class = Transfer.Classes.First(x => x.Value == TransferClass.State);
        Transfer.Daily = "850";
        Transfer.Days = "3";
        Transfer.Nightly = "800";
        Transfer.Nights = "1";
        Transfer.LodgingMode = Transfer.LodgingModes.First(x => x.Value == LodgingFunding.PaidToPersonnel);
        Transfer.StampedBase = "0";
        Transfer.Kilometers = "420";
        Transfer.Consumption = "8";
        Transfer.Unit = Transfer.Units[0];
        Transfer.Price = "45";
        Transfer.RoundTrip = false;
        Transfer.ActualFuel = "0";
        Transfer.Toll = "0";
        Transfer.SpecialCount = "0";
        Transfer.StateCount = "3";
        Transfer.CalculateCommand.Execute(null);
    }

    private EscortSave? BuildRequest(bool finalize)
    {
        var chosen = People.Where(x => x.Chosen).ToList();
        if (chosen.Count == 0)
        {
            Status = "Personel seçilmedi.";
            return null;
        }
        var mode = Mahalli?.Value ?? 0;
        var people = chosen.Select(x => new EscortPersonSave(x.Row.Id, Ui.Kurus(x.Advance), [], string.IsNullOrWhiteSpace(x.Transport) ? [] : [new ExpenseInput { Description = "Yol", AmountKurus = Ui.Kurus(x.Transport), PersonalVehicle = false }], [])).ToList();
        IReadOnlyList<SharedExpenseInput>? shared = null;
        if (!string.IsNullOrWhiteSpace(InvoiceNumber) || !string.IsNullOrWhiteSpace(InvoiceTotal))
        {
            var documented = chosen.Select(x => new SharedPersonAmount
            {
                PersonnelId = x.Row.Id,
                AmountKurus = string.IsNullOrWhiteSpace(x.Share) ? null : Ui.Kurus(x.Share),
                Free = false
            }).ToList();
            shared = [new SharedExpenseInput
            {
                InvoiceNumber = InvoiceNumber.Trim(),
                Date = DateOnly.FromDateTime(InvoiceDate),
                TotalKurus = Ui.Kurus(InvoiceTotal),
                InstitutionPaid = InstitutionPaid,
                EqualSplit = EqualSplit && documented.All(x => x.AmountKurus is null),
                People = documented
            }];
        }
        return new EscortSave(Number, DateOnly.FromDateTime(Assignment), Kind?.Value ?? TemporaryMissionKind.HukumluTutukluSevki,
            Reason, Origin, Province, District, Ui.At(DepartDay, DepartClock, 8), Ui.At(ReturnDay, ReturnClock, 20), OfficialVehicle,
            mode == 0 ? null : mode == 1, mode != 0, int.TryParse(Prior, out var prior) ? prior : 0, PriorConfirmed,
            people, finalize, shared);
    }

    private async Task RunAsync(bool finalize)
    {
        _cancel = new CancellationTokenSource();
        var request = BuildRequest(finalize);
        if (request is null)
            return;
        var progress = new Progress<int>(n => Progress = n + " / " + request.People.Count);
        try
        {
            if (!finalize)
            {
                var views = await _app.PreviewEscortAsync(request, progress, _cancel.Token);
                ShowPreview(views);
            }
            else
            {
                var saved = await _app.SaveEscortAsync(request, progress, _cancel.Token);
                Status = saved + " personel kaydedildi. Jandarma tutarı hesaplanmaz.";
            }
        }
        catch (OperationCanceledException)
        {
            Status = "İşlem iptal edildi.";
        }
        catch (Exception ex)
        {
            Ui.Fail(_app, ex);
        }
    }

    private void ShowPreview(IReadOnlyList<EscortPersonView> views)
    {
        Results.Clear();
        Shares.Clear();
        foreach (var view in views)
        {
            Results.Add(new EscortLine(view.Name, view.Registry, MoneyPolicy.Format(view.Outcome.TotalKurus ?? view.Outcome.PreviewTotalKurus), view.Outcome.CanFinalize ? "Uygun" : "Kesin değil", view.Error ?? string.Join(" ", view.Outcome.Findings.Select(x => x.Message))));
            foreach (var stay in view.Outcome.Stays)
                Shares.Add(new ShareLine(view.Name, MoneyPolicy.Format(stay.InvoiceKurus), MoneyPolicy.Format(stay.CapKurus), MoneyPolicy.Format(stay.PayableKurus)));
        }
        var payable = views.SelectMany(x => x.Outcome.Stays).Sum(x => x.PayableKurus);
        Status = views.Count(x => x.Outcome.CanFinalize) + " personel kesinleştirilebilir. Ortak konaklamanın ödenebilir toplamı " + MoneyPolicy.Format(payable) + ".";
    }
}
