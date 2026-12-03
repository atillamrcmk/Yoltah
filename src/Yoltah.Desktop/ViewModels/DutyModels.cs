using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Yoltah.Application;
using Yoltah.Domain;
using Yoltah.Infrastructure;

namespace Yoltah.Desktop.ViewModels;

public partial class FamilyDraft : ObservableObject
{
    [ObservableProperty] private string _name = "";
    [ObservableProperty] private Choice<FamilyRelation>? _relation;
    [ObservableProperty] private bool _eligible = true;
    [ObservableProperty] private bool _spouseOfficer;
    [ObservableProperty] private bool _together = true;
    [ObservableProperty] private string _transport = "";
}

public partial class PermanentModel : ObservableObject, ILoadable
{
    private readonly YoltahApp _app;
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
    [ObservableProperty] private string _status = "Mesafe uydurulmaz. Cetvelde yoksa elle girin.";

    public async Task LoadAsync()
    {
        var page = await _app.SearchPersonnelAsync(null, false, 1, 100, CancellationToken.None);
        People.Clear();
        foreach (var row in page.Items)
            People.Add(new PersonPick(row));
    }

    [RelayCommand]
    private void AddFamily() => Family.Add(new FamilyDraft { Relation = Relations[0] });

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
            Total = MoneyPolicy.Format(outcome.TotalKurus ?? outcome.PreviewTotalKurus);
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
            TravelsWithOfficer = x.Together,
            TransportKurus = Ui.Kurus(x.Transport),
            DisplayName = x.Name
        }).ToList(), finalize);
}

public sealed record EscortLine(string Name, string Registry, string Total, string State, string Note);

public partial class EscortModel : ObservableObject, ILoadable
{
    private readonly YoltahApp _app;
    private CancellationTokenSource? _cancel;

    public EscortModel(YoltahApp app) => _app = app;

    public ObservableCollection<PersonPick> People { get; } = [];
    public ObservableCollection<EscortLine> Results { get; } = [];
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
    [ObservableProperty] private string _progress = "";
    [ObservableProperty] private string _status = "Her personelin gündeliği kendi derece ve ek göstergesine göre hesaplanır.";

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

    private async Task RunAsync(bool finalize)
    {
        _cancel = new CancellationTokenSource();
        var chosen = People.Where(x => x.Chosen).ToList();
        if (chosen.Count == 0)
        {
            Status = "Personel seçilmedi.";
            return;
        }
        var mode = Mahalli?.Value ?? 0;
        var request = new EscortSave(Number, DateOnly.FromDateTime(Assignment), Kind?.Value ?? TemporaryMissionKind.HukumluTutukluSevki,
            Reason, Origin, Province, District, Ui.At(DepartDay, DepartClock, 8), Ui.At(ReturnDay, ReturnClock, 20), OfficialVehicle,
            mode == 0 ? null : mode == 1, mode != 0, int.TryParse(Prior, out var prior) ? prior : 0, PriorConfirmed,
            chosen.Select(x => new EscortPersonSave(x.Row.Id, Ui.Kurus(x.Advance), [], string.IsNullOrWhiteSpace(x.Transport) ? [] : [new ExpenseInput { Description = "Yol", AmountKurus = Ui.Kurus(x.Transport), PersonalVehicle = false }], [])).ToList(),
            finalize);
        var progress = new Progress<int>(n => Progress = n + " / " + chosen.Count);
        try
        {
            if (!finalize)
            {
                var views = await _app.PreviewEscortAsync(request, progress, _cancel.Token);
                Results.Clear();
                foreach (var view in views)
                    Results.Add(new EscortLine(view.Name, view.Registry, MoneyPolicy.Format(view.Outcome.TotalKurus ?? view.Outcome.PreviewTotalKurus), view.Outcome.CanFinalize ? "Uygun" : "Kesin değil", view.Error ?? string.Join(" ", view.Outcome.Findings.Select(x => x.Message))));
                Status = views.Count(x => x.Outcome.CanFinalize) + " personel kesinleştirilebilir. Hatalı satır diğerlerini durdurmaz.";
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
}
