using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using Yoltah.Application;
using Yoltah.Domain;
using Yoltah.Infrastructure;

namespace Yoltah.Desktop.ViewModels;

public partial class HistoryModel : ObservableObject, ILoadable
{
    private readonly YoltahApp _app;
    public HistoryModel(YoltahApp app) => _app = app;

    public CollectiveTravelModel Collective { get; } = new();
    public ObservableCollection<HistoryRow> Rows { get; } = [];
    [ObservableProperty] private string _term = "";
    [ObservableProperty] private HistoryRow? _selected;
    [ObservableProperty] private string _detail = "";
    [ObservableProperty] private string _reason = "";
    [ObservableProperty] private string _pageText = "";

    public async Task LoadAsync() => await SearchAsync();

    [RelayCommand]
    private async Task SearchAsync()
    {
        var page = await _app.SearchHistoryAsync(Term, 1, 50, CancellationToken.None);
        Rows.Clear();
        foreach (var row in page.Items)
            Rows.Add(row);
        PageText = page.Total + " kayıt";
    }

    partial void OnSelectedChanged(HistoryRow? value)
    {
        if (value is not null)
            _ = ShowAsync(value.CalculationId);
    }

    private async Task ShowAsync(long id)
    {
        var detail = await _app.GetCalculationAsync(id, CancellationToken.None);
        if (detail is null)
            return;
        Detail = detail.SnapshotName + Environment.NewLine + detail.Outcome.InputSummary + Environment.NewLine
            + string.Join(Environment.NewLine, detail.Outcome.Lines.Select(x => x.Title + " | " + x.Formula + " | " + MoneyPolicy.Format(x.RoundedKurus) + " | " + x.Citation));
    }

    [RelayCommand]
    private async Task CancelItemAsync()
    {
        if (Selected is null || string.IsNullOrWhiteSpace(Reason))
            return;
        try
        {
            await _app.CancelAsync(Selected.CalculationId, Reason, CancellationToken.None);
            await SearchAsync();
        }
        catch (Exception ex)
        {
            Ui.Fail(_app, ex);
        }
    }

    [RelayCommand]
    private async Task CorrectAsync()
    {
        if (Selected is null)
            return;
        try
        {
            var id = await _app.CorrectAsync(Selected.CalculationId, CancellationToken.None);
            Detail = "Düzeltme taslağı açıldı. Hesap kaydı: " + id + ". Önceki kesin kayıt ve avans satırı duruyor.";
        }
        catch (Exception ex)
        {
            Ui.Fail(_app, ex);
        }
    }

    [RelayCommand]
    private async Task ExportAsync(string kind)
    {
        if (Selected is null)
            return;
        var dialog = new SaveFileDialog { Filter = kind == "pdf" ? "PDF|*.pdf" : "Excel|*.xlsx", FileName = "yoltah-" + Selected.CalculationId + (kind == "pdf" ? ".pdf" : ".xlsx") };
        if (dialog.ShowDialog() != true)
            return;
        try
        {
            if (kind == "pdf")
                await Task.Run(() => _app.ExportPdfAsync(Selected.CalculationId, dialog.FileName, CancellationToken.None));
            else
                await Task.Run(() => _app.ExportExcelAsync(Selected.CalculationId, dialog.FileName, CancellationToken.None));
            Detail = "Yazıldı: " + dialog.FileName + "  Belge taslak hesap dökümüdür; Örnek 27/28/29 formu değildir.";
        }
        catch (Exception ex)
        {
            Ui.Fail(_app, ex);
        }
    }

    [RelayCommand]
    private async Task PrintAsync()
    {
        if (Selected is null)
            return;
        var detail = await _app.GetCalculationAsync(Selected.CalculationId, CancellationToken.None);
        if (detail is null)
            return;
        var doc = new FlowDocument { PagePadding = new Thickness(48), FontFamily = new System.Windows.Media.FontFamily("Segoe UI"), FontSize = 13 };
        doc.Blocks.Add(new Paragraph(new Run(detail.State == CalculationState.Kesinlesti ? "Hesap dökümü. Resmî form değildir." : "TASLAK. Kesin mali sonuç değildir.")) { FontSize = 16, FontWeight = FontWeights.SemiBold });
        doc.Blocks.Add(new Paragraph(new Run(detail.SnapshotName)));
        foreach (var line in detail.Outcome.Lines)
            doc.Blocks.Add(new Paragraph(new Run(line.Title + " — " + line.Formula + " — " + MoneyPolicy.Format(line.RoundedKurus))));
        doc.Blocks.Add(new Paragraph(new Run("Toplam: " + MoneyPolicy.Format(detail.Outcome.TotalKurus))));
        var dialog = new PrintDialog();
        if (dialog.ShowDialog() == true)
            dialog.PrintDocument(((IDocumentPaginatorSource)doc).DocumentPaginator, "YOLTAH");
    }
}

public partial class AdvanceModel : ObservableObject, ILoadable
{
    private readonly YoltahApp _app;
    public AdvanceModel(YoltahApp app) => _app = app;
    public ObservableCollection<AdvanceRow> Rows { get; } = [];
    public ObservableCollection<PersonPick> People { get; } = [];
    [ObservableProperty] private bool _onlyOpen = true;
    [ObservableProperty] private PersonPick? _person;
    [ObservableProperty] private string _number = "";
    [ObservableProperty] private DateTime _date = DateTime.Today;
    [ObservableProperty] private string _amount = "";
    [ObservableProperty] private string _notes = "";
    [ObservableProperty] private AdvanceRow? _selected;
    [ObservableProperty] private string _status = "Süre aşımı hakkı kendiliğinden düşürmez.";

    public async Task LoadAsync()
    {
        var page = await _app.SearchPersonnelAsync(null, false, 1, 100, CancellationToken.None);
        People.Clear();
        foreach (var row in page.Items)
            People.Add(new PersonPick(row));
        await RefreshAsync();
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        var rows = await _app.AdvancesAsync(OnlyOpen, CancellationToken.None);
        Rows.Clear();
        foreach (var row in rows)
            Rows.Add(row);
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (Person is null)
            return;
        try
        {
            await _app.SaveAdvanceAsync(new AdvanceEdit(null, Number, Person.Row.Id, null, DateOnly.FromDateTime(Date), Ui.Kurus(Amount), Notes), CancellationToken.None);
            Status = "Avans kaydedildi.";
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            Ui.Fail(_app, ex);
        }
    }

    [RelayCommand]
    private async Task SettleAsync()
    {
        if (Selected is null)
            return;
        try
        {
            await _app.SettleAdvanceAsync(Selected.Id, CancellationToken.None);
            Status = "Mahsup yazıldı.";
            await RefreshAsync();
        }
        catch (Exception ex)
        {
            Ui.Fail(_app, ex);
        }
    }
}

public partial class ReportModel : ObservableObject, ILoadable
{
    private readonly YoltahApp _app;
    public ReportModel(YoltahApp app) => _app = app;
    public ObservableCollection<ReportLine> Lines { get; } = [];
    [ObservableProperty] private DateTime _from = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    [ObservableProperty] private DateTime _to = DateTime.Today;
    [ObservableProperty] private string _total = "—";
    [ObservableProperty] private string _count = "0";

    public Task LoadAsync() => RunAsync();

    [RelayCommand]
    private async Task RunAsync()
    {
        var figures = await _app.ReportAsync(new ReportQuery(DateOnly.FromDateTime(From), DateOnly.FromDateTime(To)), CancellationToken.None);
        Total = figures.Total;
        Count = figures.Count.ToString();
        Lines.Clear();
        foreach (var line in figures.Lines)
            Lines.Add(line);
    }

    [RelayCommand]
    private async Task ExportAsync()
    {
        var dialog = new SaveFileDialog { Filter = "Excel|*.xlsx", FileName = "yoltah-rapor.xlsx" };
        if (dialog.ShowDialog() != true)
            return;
        await Task.Run(() => _app.ExportReportAsync(new ReportQuery(DateOnly.FromDateTime(From), DateOnly.FromDateTime(To)), dialog.FileName, CancellationToken.None));
    }
}

public partial class LegalModel : ObservableObject, ILoadable
{
    private readonly YoltahApp _app;
    public LegalModel(YoltahApp app) => _app = app;
    public ObservableCollection<TariffRow> Tariffs { get; } = [];
    public ObservableCollection<RuleRow> Rules { get; } = [];
    [ObservableProperty] private TariffRow? _selected;
    [ObservableProperty] private string _status = "Doğrulanmamış tarife kesin hesaba girmez.";

    public async Task LoadAsync()
    {
        Tariffs.Clear();
        foreach (var row in await _app.TariffsAsync(CancellationToken.None))
            Tariffs.Add(row);
        Rules.Clear();
        foreach (var row in await _app.RulesAsync(CancellationToken.None))
            Rules.Add(row);
    }

    [RelayCommand]
    private async Task ImportAsync()
    {
        var dialog = new OpenFileDialog { Filter = "JSON|*.json" };
        if (dialog.ShowDialog() != true)
            return;
        try
        {
            await _app.ImportTariffJsonAsync(dialog.FileName, CancellationToken.None);
            Status = "Tarife içe aktarıldı ve inceleme bekliyor. Eski tarife silinmedi.";
            await LoadAsync();
        }
        catch (Exception ex)
        {
            Ui.Fail(_app, ex);
        }
    }

    [RelayCommand]
    private async Task VerifyAsync()
    {
        if (Selected is null)
            return;
        try
        {
            await _app.MarkTariffVerifiedAsync(Selected.Id, CancellationToken.None);
            Status = "Tarife doğrulandı olarak işaretlendi. Bu işlem mevzuat metninin kendisi değildir.";
            await LoadAsync();
        }
        catch (Exception ex)
        {
            Ui.Fail(_app, ex);
        }
    }
}

public partial class SettingsModel : ObservableObject, ILoadable
{
    private readonly YoltahApp _app;
    private readonly Func<Task> _refresh;
    public SettingsModel(YoltahApp app, Func<Task> refresh)
    {
        _app = app;
        _refresh = refresh;
    }

    public ObservableCollection<string> Provinces { get; } = [];
    public ObservableCollection<LocationEdit> Locations { get; } = [];
    public ObservableCollection<DistanceEdit> Distances { get; } = [];
    public ObservableCollection<UserRow> Users { get; } = [];
    public ObservableCollection<BackupInfo> Backups { get; } = [];
    public ObservableCollection<Choice<AppRole>> Roles { get; } = Enum.GetValues<AppRole>().Select(x => new Choice<AppRole>(TurkishLabels.Role(x), x)).ToList().ToObservable();

    [ObservableProperty] private string _name = "";
    [ObservableProperty] private string _unit = "";
    [ObservableProperty] private string _province = "";
    [ObservableProperty] private string _district = "";
    [ObservableProperty] private string _locProvince = "";
    [ObservableProperty] private string _locDistrict = "";
    [ObservableProperty] private string _settlement = "";
    [ObservableProperty] private string _classification = "";
    [ObservableProperty] private string _locNote = "";
    [ObservableProperty] private string _fromProvince = "";
    [ObservableProperty] private string _fromDistrict = "";
    [ObservableProperty] private string _toProvince = "";
    [ObservableProperty] private string _toDistrict = "";
    [ObservableProperty] private string _kilometers = "";
    [ObservableProperty] private string _source = "";
    [ObservableProperty] private string _userName = "";
    [ObservableProperty] private string _display = "";
    [ObservableProperty] private string _userPassword = "";
    [ObservableProperty] private Choice<AppRole>? _role;
    [ObservableProperty] private string _backupPassword = "";
    [ObservableProperty] private string _status = "";
    public string About => "YOLTAH " + _app.Version + " internetsiz hesap, mali kontrol ve kurum içi kayıt aracıdır. e-Yolluk, HYS, BKMYS veya UYAP yerine geçmez. Bu sistemlere bağlanmaz ve veri göndermez. Adalet Bakanlığı veya CTE ürünü değildir. Kesinleşmiş kayıt harcama yetkilisinin imzası yerine geçmez. Resmî tahakkuk, kurum örnekleriyle doğrulanmadan tamamlanmış sayılmaz. Self-contained klasörün tamamı taşınır; tek EXE yeterli değildir.";

    public async Task LoadAsync()
    {
        var institution = await _app.InstitutionAsync(CancellationToken.None);
        Name = institution.Name;
        Unit = institution.UnitName;
        Province = institution.Province;
        District = institution.District;
        Provinces.Clear();
        foreach (var province in await _app.ProvincesAsync(CancellationToken.None))
            Provinces.Add(province);
        Locations.Clear();
        foreach (var row in await _app.LocationsAsync(CancellationToken.None))
            Locations.Add(row);
        await LoadDistancesAsync();
        Users.Clear();
        if (_app.Session?.Role == AppRole.SistemYoneticisi)
        {
            foreach (var user in await _app.UsersAsync(CancellationToken.None))
                Users.Add(user);
        }
        Role ??= Roles[0];
        Backups.Clear();
        foreach (var backup in await _app.BackupHistoryAsync(CancellationToken.None))
            Backups.Add(backup);
    }

    [RelayCommand]
    private async Task SaveInstitutionAsync()
    {
        try
        {
            await _app.SaveInstitutionAsync(new InstitutionEdit(Name, Unit, Province, District), CancellationToken.None);
            await _refresh();
            Status = "Kurum kaydedildi.";
        }
        catch (Exception ex) { Ui.Fail(_app, ex); }
    }

    [RelayCommand]
    private async Task SaveLocationAsync()
    {
        try
        {
            await _app.SaveLocationAsync(new LocationEdit(null, LocProvince, LocDistrict, Settlement, Classification, DateOnly.FromDateTime(DateTime.Today), LocNote, null, DateOnly.FromDateTime(DateTime.Today), null), CancellationToken.None);
            Status = "Memuriyet mahalli kaydı eklendi.";
            await LoadAsync();
        }
        catch (Exception ex) { Ui.Fail(_app, ex); }
    }

    [RelayCommand]
    private async Task SaveDistanceAsync()
    {
        try
        {
            if (!decimal.TryParse(Kilometers, System.Globalization.NumberStyles.Number, MoneyPolicy.Tr, out var km))
                throw new YoltahException("YLT-MESAFE-001", "Kilometre okunamadı.");
            await _app.SaveDistanceAsync(new DistanceEdit(null, FromProvince, FromDistrict, ToProvince, ToDistrict, km, string.IsNullOrWhiteSpace(Source) ? "Elle girildi" : Source, DateOnly.FromDateTime(DateTime.Today)), CancellationToken.None);
            Status = "Mesafe kaydedildi.";
            await LoadDistancesAsync();
        }
        catch (Exception ex) { Ui.Fail(_app, ex); }
    }

    [RelayCommand]
    private async Task ImportDistanceAsync()
    {
        var dialog = new OpenFileDialog { Filter = "Excel|*.xlsx" };
        if (dialog.ShowDialog() != true)
            return;
        try
        {
            var result = await Task.Run(() => _app.ImportDistancesAsync(dialog.FileName, CancellationToken.None));
            Status = result.Saved + " mesafe alındı, " + result.Rejected + " satır reddedildi.";
            await LoadDistancesAsync();
        }
        catch (Exception ex) { Ui.Fail(_app, ex); }
    }

    private async Task LoadDistancesAsync()
    {
        Distances.Clear();
        foreach (var row in await _app.DistancesAsync(null, CancellationToken.None))
            Distances.Add(row);
    }

    [RelayCommand]
    private async Task SaveUserAsync()
    {
        try
        {
            await _app.SaveUserAsync(new UserEdit(null, UserName, Display, Role?.Value ?? AppRole.Denetci, UserPassword, true), CancellationToken.None);
            UserPassword = "";
            Status = "Kullanıcı kaydedildi.";
            await LoadAsync();
        }
        catch (Exception ex) { Ui.Fail(_app, ex); }
    }

    [RelayCommand]
    private async Task BackupAsync()
    {
        try
        {
            var info = await Task.Run(() => _app.BackupAsync(string.IsNullOrWhiteSpace(BackupPassword) ? null : BackupPassword, CancellationToken.None));
            Status = "Yedek: " + info.Path;
            await _refresh();
            await LoadAsync();
        }
        catch (Exception ex) { Ui.Fail(_app, ex); }
    }

    [RelayCommand]
    private async Task RestoreAsync()
    {
        var dialog = new OpenFileDialog { Filter = "Yedek|*.db;*.yoltahbak" };
        if (dialog.ShowDialog() != true)
            return;
        try
        {
            await Task.Run(() => _app.RestoreAsync(dialog.FileName, string.IsNullOrWhiteSpace(BackupPassword) ? null : BackupPassword, CancellationToken.None));
            Status = "Geri yükleme tamam. Oturumu kapatıp yeniden açın.";
        }
        catch (Exception ex) { Ui.Fail(_app, ex); }
    }
}
