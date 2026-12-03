using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Yoltah.Application;
using Yoltah.Domain;
using Yoltah.Infrastructure;

namespace Yoltah.Desktop.ViewModels;

public interface ILoadable
{
    Task LoadAsync();
}

public partial class ShellModel : ObservableObject
{
    private readonly YoltahApp _app;
    private bool _firstSetup;

    public ShellModel(YoltahApp app, bool needsSetup)
    {
        _app = app;
        _firstSetup = needsSetup;
        SetupMode = needsSetup;
    }

    public YoltahApp App => _app;
    public string Version => _app.Version;

    [ObservableProperty] private bool _setupMode;
    [ObservableProperty] private bool _signedIn;
    [ObservableProperty] private string _username = "";
    [ObservableProperty] private string _password = "";
    [ObservableProperty] private string _displayName = "";
    [ObservableProperty] private string _institution = "";
    [ObservableProperty] private string _who = "";
    [ObservableProperty] private string _org = "Kurum seçilmedi";
    [ObservableProperty] private string _tariffYear = "—";
    [ObservableProperty] private string _backupText = "Yedek yok";
    [ObservableProperty] private string _dbText = "Yerel";
    [ObservableProperty] private object? _page;

    [RelayCommand]
    private async Task EnterAsync()
    {
        try
        {
            if (_firstSetup)
            {
                await _app.SetupAdminAsync(new SetupRequest(Username.Trim(), DisplayName.Trim(), Password, Institution.Trim()), CancellationToken.None);
                _firstSetup = false;
                SetupMode = false;
            }
            else
                await _app.LoginAsync(Username.Trim(), Password, CancellationToken.None);
            Password = "";
            await RefreshChromeAsync();
            SignedIn = true;
            Open("genel");
        }
        catch (Exception ex)
        {
            Ui.Fail(_app, ex);
        }
    }

    public async Task RefreshChromeAsync()
    {
        var session = _app.Session!;
        Who = session.DisplayName + " · " + TurkishLabels.Role(session.Role);
        var institution = await _app.InstitutionAsync(CancellationToken.None);
        Org = string.IsNullOrWhiteSpace(institution.Name) ? "Kurum adı girilmedi" : institution.Name;
        var tariffs = await _app.TariffsAsync(CancellationToken.None);
        TariffYear = tariffs.FirstOrDefault()?.Year.ToString() ?? "—";
        var backups = await _app.BackupHistoryAsync(CancellationToken.None);
        BackupText = backups.Count == 0 ? "Henüz yok" : backups[0].At.ToString("dd.MM.yyyy HH:mm");
        DbText = "Yerel · " + _app.DatabasePath;
    }

    [RelayCommand]
    private void Open(string key)
    {
        Page = key switch
        {
            "gecici" => new TemporaryModel(_app),
            "surekli" => new PermanentModel(_app),
            "sevk" => new EscortModel(_app),
            "gecmis" => new HistoryModel(_app),
            "personel" => new PersonnelModel(_app),
            "avans" => new AdvanceModel(_app),
            "rapor" => new ReportModel(_app),
            "mevzuat" => new LegalModel(_app),
            "ayar" => new SettingsModel(_app, RefreshChromeAsync),
            _ => new OverviewModel(_app, Open)
        };
        if (Page is ILoadable loadable)
            _ = Load(loadable);
    }

    private async Task Load(ILoadable loadable)
    {
        try { await loadable.LoadAsync(); }
        catch (Exception ex) { Ui.Fail(_app, ex); }
    }
}
