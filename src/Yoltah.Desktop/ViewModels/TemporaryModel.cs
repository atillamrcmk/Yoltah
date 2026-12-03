using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Yoltah.Application;
using Yoltah.Domain;
using Yoltah.Infrastructure;

namespace Yoltah.Desktop.ViewModels;

public partial class StayDraft : ObservableObject
{
    [ObservableProperty] private DateTime _date = DateTime.Today;
    [ObservableProperty] private string _invoice = "";
    [ObservableProperty] private string _number = "";
    [ObservableProperty] private bool _free;
}

public partial class SpendDraft : ObservableObject
{
    [ObservableProperty] private string _description = "";
    [ObservableProperty] private string _amount = "";
    [ObservableProperty] private bool _personal;
    [ObservableProperty] private string _explanation = "";
}

public partial class PersonPick : ObservableObject
{
    public PersonPick(PersonnelRow row) => Row = row;
    public PersonnelRow Row { get; }
    public string Label => Row.FullName + " · " + Row.RegistryNumber + (Row.IsSample ? " · ÖRNEK" : "");
    [ObservableProperty] private bool _chosen;
    [ObservableProperty] private string _advance = "";
    [ObservableProperty] private string _transport = "";
    [ObservableProperty] private string _share = "";
}

public sealed record TextLine(string Left, string Right);

public partial class TemporaryModel : ObservableObject, ILoadable
{
    private readonly YoltahApp _app;
    private readonly DispatcherTimer _timer;
    private int _searchGeneration;
    private long? _dutyId;
    private long? _calculationId;

    public TemporaryModel(YoltahApp app)
    {
        _app = app;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _timer.Tick += async (_, _) =>
        {
            _timer.Stop();
            await PreviewAsync();
        };
    }

    public ObservableCollection<PersonPick> People { get; } = [];
    public ObservableCollection<Choice<TemporaryMissionKind>> Kinds { get; } = Enum.GetValues<TemporaryMissionKind>().Select(x => new Choice<TemporaryMissionKind>(TurkishLabels.Mission(x), x)).ToList().ToObservable();
    public ObservableCollection<Choice<InspectionScope>> Scopes { get; } =
    [
        new("33/b değil", InspectionScope.Yok),
        new("Türkiye geneli 33/b", InspectionScope.Turkiye),
        new("Bölge 33/b", InspectionScope.Bolge),
        new("İl 33/b", InspectionScope.Il)
    ];
    public ObservableCollection<Choice<int>> MahalliModes { get; } =
    [
        new("Mahalli doğrulanmadı", 0),
        new("Doğrulanmış mahalli içi", 1),
        new("Doğrulanmış mahalli dışı", 2)
    ];
    public ObservableCollection<StayDraft> Stays { get; } = [];
    public ObservableCollection<SpendDraft> Transport { get; } = [];
    public ObservableCollection<SpendDraft> Other { get; } = [];
    public ObservableCollection<TextLine> Days { get; } = [];
    public ObservableCollection<TextLine> Lines { get; } = [];
    public ObservableCollection<string> Findings { get; } = [];
    public ObservableCollection<string> Citations { get; } = [];

    [ObservableProperty] private string _personQuery = "";
    [ObservableProperty] private PersonPick? _person;
    [ObservableProperty] private string _number = "";
    [ObservableProperty] private DateTime _assignment = DateTime.Today;
    [ObservableProperty] private Choice<TemporaryMissionKind>? _kind;
    [ObservableProperty] private string _reason = "";
    [ObservableProperty] private string _origin = "";
    [ObservableProperty] private string _province = "";
    [ObservableProperty] private string _district = "";
    [ObservableProperty] private string _place = "";
    [ObservableProperty] private Choice<int>? _mahalli;
    [ObservableProperty] private DateTime _departDay = DateTime.Today;
    [ObservableProperty] private string _departClock = "08:00";
    [ObservableProperty] private DateTime _returnDay = DateTime.Today;
    [ObservableProperty] private string _returnClock = "18:00";
    [ObservableProperty] private bool _officialVehicle;
    [ObservableProperty] private string _prior = "0";
    [ObservableProperty] private bool _priorConfirmed;
    [ObservableProperty] private string _advance = "";
    [ObservableProperty] private string _notes = "";
    [ObservableProperty] private Choice<InspectionScope>? _scope;
    [ObservableProperty] private string _daily = "—";
    [ObservableProperty] private string _travel = "—";
    [ObservableProperty] private string _lodging = "—";
    [ObservableProperty] private string _otherTotal = "—";
    [ObservableProperty] private string _total = "—";
    [ObservableProperty] private string _payable = "—";
    [ObservableProperty] private string _refund = "—";
    [ObservableProperty] private string _verification = "";
    [ObservableProperty] private string _status = "Personel seçin.";

    public async Task LoadAsync()
    {
        Kind ??= Kinds[0];
        Scope ??= Scopes[0];
        Mahalli ??= MahalliModes[0];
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
        if (selected is long id)
            Person = People.FirstOrDefault(x => x.Row.Id == id);
    }

    partial void OnPersonChanged(PersonPick? value) => Schedule();
    partial void OnDepartClockChanged(string value) => Schedule();
    partial void OnReturnClockChanged(string value) => Schedule();
    partial void OnProvinceChanged(string value) => Schedule();
    partial void OnDistrictChanged(string value) => Schedule();
    partial void OnReasonChanged(string value) => Schedule();
    partial void OnAdvanceChanged(string value) => Schedule();
    partial void OnOfficialVehicleChanged(bool value) => Schedule();
    partial void OnPriorChanged(string value) => Schedule();
    partial void OnPriorConfirmedChanged(bool value) => Schedule();

    private void Schedule()
    {
        if (Person is null)
            return;
        _timer.Stop();
        _timer.Start();
    }

    [RelayCommand]
    private void AddStay() => Stays.Add(new StayDraft { Date = DepartDay });

    [RelayCommand]
    private void AddTransport() => Transport.Add(new SpendDraft());

    [RelayCommand]
    private void AddOther() => Other.Add(new SpendDraft());

    [RelayCommand]
    private async Task SuggestAsync()
    {
        if (Person is null)
            return;
        try
        {
            var days = await _app.SuggestPriorDaysAsync(Person.Row.Id, Province, District, Reason, Ui.At(DepartDay, DepartClock, 8), CancellationToken.None);
            Prior = days.ToString();
            PriorConfirmed = true;
            Status = "Önceki kesin kayıtlar: " + days + " gün. Kayıt yoksa 0 görünür; teyidi siz verirsiniz.";
        }
        catch (Exception ex)
        {
            Ui.Fail(_app, ex);
        }
    }

    [RelayCommand]
    private Task CalculateAsync() => PreviewAsync();

    private async Task PreviewAsync()
    {
        if (Person is null)
            return;
        try
        {
            var outcome = await _app.PreviewTemporaryAsync(Build(false), CancellationToken.None);
            Show(outcome);
        }
        catch (Exception ex)
        {
            Status = ex is YoltahException known ? known.Message : "Hesap üretilemedi.";
        }
    }

    [RelayCommand]
    private async Task SaveAsync(string mode)
    {
        if (Person is null)
            return;
        try
        {
            var finalize = mode == "kesin";
            _calculationId = await _app.SaveTemporaryAsync(Build(finalize), CancellationToken.None);
            var saved = await _app.GetCalculationAsync(_calculationId.Value, CancellationToken.None);
            _dutyId = finalize ? null : saved?.OwnerId;
            Status = finalize ? "Kayıt kesinleşti. Bu onay harcama yetkilisi imzası değildir." : "Taslak kaydedildi.";
        }
        catch (Exception ex)
        {
            Ui.Fail(_app, ex);
        }
    }

    private TemporarySave Build(bool finalize)
    {
        var mode = Mahalli?.Value ?? 0;
        return new TemporarySave(
            _dutyId, Person!.Row.Id, Number, DateOnly.FromDateTime(Assignment), Kind?.Value ?? TemporaryMissionKind.GenelGecici,
            Reason, Origin, Province, District, Place, mode == 0 ? null : mode == 1, mode != 0,
            Ui.At(DepartDay, DepartClock, 8), Ui.At(ReturnDay, ReturnClock, 18), OfficialVehicle,
            int.TryParse(Prior, out var prior) ? prior : 0, PriorConfirmed, Ui.Kurus(Advance), Notes,
            Scope?.Value ?? InspectionScope.Yok,
            Stays.Select(x => new AccommodationInput { Date = DateOnly.FromDateTime(x.Date), InvoiceKurus = Ui.Kurus(x.Invoice), InvoiceNumber = x.Number, FreeOrInstitutionPaid = x.Free }).ToList(),
            Transport.Select(x => new ExpenseInput { Description = x.Description, AmountKurus = Ui.Kurus(x.Amount), Kind = x.Personal ? TransportKind.KisiselArac : TransportKind.Diger, PersonalVehicle = x.Personal, Explanation = x.Explanation }).ToList(),
            Other.Select(x => new ExpenseInput { Description = x.Description, AmountKurus = Ui.Kurus(x.Amount), Explanation = x.Explanation }).ToList(),
            finalize);
    }

    private void Show(CalculationOutcome outcome)
    {
        Daily = MoneyPolicy.Format(outcome.DailyKurus);
        Travel = MoneyPolicy.Format(outcome.TravelKurus);
        Lodging = MoneyPolicy.Format(outcome.AccommodationKurus);
        OtherTotal = MoneyPolicy.Format(outcome.OtherKurus);
        Total = Ui.Settled(outcome.TotalKurus, outcome.PreviewTotalKurus);
        Payable = MoneyPolicy.Format(outcome.PayableKurus);
        Refund = MoneyPolicy.Format(outcome.RefundKurus);
        Verification = TurkishLabels.Verification(outcome.Verification) + (outcome.CanFinalize ? " · kesinleştirilebilir" : " · kesin sonuç değil");
        Days.Clear();
        foreach (var day in outcome.Days)
            Days.Add(new TextLine(day.Date.ToString("dd.MM.yyyy"), day.Reason));
        Lines.Clear();
        foreach (var line in outcome.Lines)
            Lines.Add(new TextLine(line.Title + "  " + line.Formula, MoneyPolicy.Format(line.RoundedKurus)));
        Findings.Clear();
        foreach (var finding in outcome.Findings)
            Findings.Add(finding.Level + ": " + finding.Message);
        Citations.Clear();
        foreach (var citation in outcome.Citations)
            Citations.Add(citation.RuleCode + " — " + citation.Text);
        Status = outcome.CanFinalize ? "Kontrol engeli yok." : "Kesin mali sonuç üretilmedi.";
    }

    [RelayCommand]
    private async Task ExportAsync(string kind)
    {
        if (_calculationId is null)
        {
            Status = "Önce taslak veya kesin kayıt alın.";
            return;
        }
        var dialog = new Microsoft.Win32.SaveFileDialog { Filter = kind == "pdf" ? "PDF (*.pdf)|*.pdf" : "Excel (*.xlsx)|*.xlsx", FileName = "yoltah-hesap." + (kind == "pdf" ? "pdf" : "xlsx") };
        if (dialog.ShowDialog() != true)
            return;
        try
        {
            if (kind == "pdf")
                await Task.Run(() => _app.ExportPdfAsync(_calculationId.Value, dialog.FileName, CancellationToken.None));
            else
                await Task.Run(() => _app.ExportExcelAsync(_calculationId.Value, dialog.FileName, CancellationToken.None));
            Status = "Dosya yazıldı: " + dialog.FileName;
        }
        catch (Exception ex)
        {
            Ui.Fail(_app, ex);
        }
    }
}

internal static class ObservableList
{
    public static ObservableCollection<T> ToObservable<T>(this List<T> items) => new(items);
}
