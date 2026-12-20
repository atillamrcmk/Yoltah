using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using Yoltah.Application;
using Yoltah.Domain;
using Yoltah.Infrastructure;

namespace Yoltah.Desktop.ViewModels;

public partial class PersonnelModel : ObservableObject, ILoadable
{
    private readonly YoltahApp _app;
    private int _page = 1;

    public PersonnelModel(YoltahApp app) => _app = app;

    public ObservableCollection<PersonnelRow> Rows { get; } = [];
    public ObservableCollection<Choice<EmploymentStatute>> Statutes { get; } =
    [
        new("657 sayılı Kanun 4/A", EmploymentStatute.Memur4A),
        new("657 sayılı Kanun 4/B", EmploymentStatute.Sozlesmeli4B),
        new("Diğer statü", EmploymentStatute.Diger),
        new("Harici kurum personeli", EmploymentStatute.HariciKurum),
        new("Uzman erbaş", EmploymentStatute.UzmanErbas)
    ];
    public ObservableCollection<string> Headers { get; } = [];
    public ObservableCollection<MapChoice> Maps { get; } = [];
    public ObservableCollection<ExcelRowPreview> PreviewRows { get; } = [];
    public ObservableCollection<PersonnelChangeRow> Changes { get; } = [];

    [ObservableProperty] private string _term = "";
    [ObservableProperty] private bool _showAll;
    [ObservableProperty] private string _pageText = "";
    [ObservableProperty] private PersonnelRow? _selected;
    [ObservableProperty] private string _first = "";
    [ObservableProperty] private string _last = "";
    [ObservableProperty] private string _registry = "";
    [ObservableProperty] private string _title = "";
    [ObservableProperty] private Choice<EmploymentStatute>? _statute;
    [ObservableProperty] private bool _external;
    [ObservableProperty] private string _department = "";
    [ObservableProperty] private string _kadro = "8";
    [ObservableProperty] private string _aylik = "8";
    [ObservableProperty] private string _kademe = "1";
    [ObservableProperty] private string _ek = "0";
    [ObservableProperty] private string _place = "";
    [ObservableProperty] private string _mahalli = "";
    [ObservableProperty] private DateTime? _start = DateTime.Today;
    [ObservableProperty] private bool _active = true;
    [ObservableProperty] private string _excelPath = "";
    [ObservableProperty] private string _info = "";
    private long? _id;

    public async Task LoadAsync()
    {
        Statute ??= Statutes[0];
        await SearchAsync();
    }

    [RelayCommand]
    private async Task SearchAsync()
    {
        _page = 1;
        await ReadPageAsync();
    }

    [RelayCommand]
    private async Task NextAsync()
    {
        _page++;
        await ReadPageAsync();
    }

    private async Task ReadPageAsync()
    {
        var page = await _app.SearchPersonnelAsync(Term, ShowAll, _page, 50, CancellationToken.None);
        if (page.Items.Count == 0 && _page > 1)
        {
            _page--;
            return;
        }
        Rows.Clear();
        foreach (var row in page.Items)
            Rows.Add(row);
        PageText = page.Page + " / " + Math.Max(1, (int)Math.Ceiling(page.Total / (double)page.PageSize)) + "  ·  " + page.Total + " kayıt";
    }

    partial void OnSelectedChanged(PersonnelRow? value)
    {
        if (value is null)
            return;
        _ = FillAsync(value.Id);
    }

    private async Task FillAsync(long id)
    {
        try
        {
            var edit = await _app.GetPersonnelAsync(id, CancellationToken.None);
            if (edit is null)
                return;
            _id = edit.Id;
            First = edit.FirstName;
            Last = edit.LastName;
            Registry = edit.RegistryNumber;
            Title = edit.Title;
            Statute = Statutes.First(x => x.Value == edit.Statute);
            External = edit.IsExternalSecurity;
            Department = edit.DepartmentName;
            Kadro = edit.KadroDerecesi.ToString();
            Aylik = edit.AylikDerecesi.ToString();
            Kademe = edit.Kademe.ToString();
            Ek = edit.EkGosterge.ToString();
            Place = edit.GorevYeri;
            Mahalli = edit.MemuriyetMahalli;
            Start = edit.StartDate?.ToDateTime(TimeOnly.MinValue);
            Active = edit.IsActive;
            Changes.Clear();
            foreach (var change in await _app.PersonnelHistoryAsync(id, CancellationToken.None))
                Changes.Add(change);
        }
        catch (Exception ex)
        {
            Ui.Fail(_app, ex);
        }
    }

    [RelayCommand]
    private void NewPerson()
    {
        _id = null;
        Selected = null;
        First = Last = Registry = Title = Department = Place = Mahalli = "";
        Kadro = Aylik = "8";
        Kademe = "1";
        Ek = "0";
        Active = true;
        External = false;
        Changes.Clear();
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            var edit = new PersonnelEdit(_id, First, Last, Registry, Title, Statute?.Value ?? EmploymentStatute.Memur4A, External, Department,
                int.Parse(Kadro), int.Parse(Aylik), int.Parse(Kademe), int.Parse(Ek), Place, Mahalli,
                Start is null ? null : DateOnly.FromDateTime(Start.Value), Active, false);
            _id = await _app.SavePersonnelAsync(edit, CancellationToken.None);
            Info = "Personel kaydedildi.";
            await ReadPageAsync();
        }
        catch (Exception ex)
        {
            Ui.Fail(_app, ex);
        }
    }

    [RelayCommand]
    private async Task ToggleAsync()
    {
        if (_id is null)
            return;
        try
        {
            await _app.SetPersonnelActiveAsync(_id.Value, !Active, CancellationToken.None);
            Active = !Active;
            await ReadPageAsync();
        }
        catch (Exception ex)
        {
            Ui.Fail(_app, ex);
        }
    }

    [RelayCommand]
    private async Task SamplesAsync()
    {
        try
        {
            await _app.LoadSamplesAsync(CancellationToken.None);
            Info = "Örnek personel yüklendi. Bu kayıtlar gerçek kişi değildir.";
            await SearchAsync();
        }
        catch (Exception ex)
        {
            Ui.Fail(_app, ex);
        }
    }

    [RelayCommand]
    private async Task PickExcelAsync()
    {
        var dialog = new OpenFileDialog { Filter = "Excel (*.xlsx)|*.xlsx" };
        if (dialog.ShowDialog() != true)
            return;
        ExcelPath = dialog.FileName;
        var headers = await Task.Run(() => _app.ExcelHeadersAsync(ExcelPath, CancellationToken.None));
        Headers.Clear();
        foreach (var header in headers)
            Headers.Add(header);
        Maps.Clear();
        foreach (var field in new[] { "Sicil", "Ad", "Soyad", "Unvan", "Statu", "Birim", "KadroDerecesi", "AylikDerecesi", "Kademe", "EkGosterge", "GorevYeri", "MemuriyetMahalli", "GoreveBaslama" })
            Maps.Add(new MapChoice(field, Headers.FirstOrDefault(x => x.Equals(field, StringComparison.OrdinalIgnoreCase)) ?? ""));
    }

    [RelayCommand]
    private async Task PreviewExcelAsync()
    {
        if (ExcelPath.Length == 0)
            return;
        try
        {
            var preview = await Task.Run(() => _app.PreviewPersonnelExcelAsync(ExcelPath, Map(), CancellationToken.None));
            PreviewRows.Clear();
            foreach (var row in preview.Rows)
                PreviewRows.Add(row);
            Info = preview.Rows.Count(x => !x.Ok) + " hatalı satır.";
        }
        catch (Exception ex)
        {
            Ui.Fail(_app, ex);
        }
    }

    [RelayCommand]
    private async Task ImportExcelAsync()
    {
        if (ExcelPath.Length == 0)
            return;
        try
        {
            var result = await Task.Run(() => _app.ImportPersonnelAsync(ExcelPath, Map(), CancellationToken.None));
            Info = result.Saved + " kayıt alındı. " + result.Rejected + " satır reddedildi.";
            await SearchAsync();
        }
        catch (Exception ex)
        {
            Ui.Fail(_app, ex);
        }
    }

    [RelayCommand]
    private async Task TemplateAsync()
    {
        var dialog = new SaveFileDialog { Filter = "Excel (*.xlsx)|*.xlsx", FileName = "personel-sablon.xlsx" };
        if (dialog.ShowDialog() != true)
            return;
        await Task.Run(() => _app.WritePersonnelTemplateAsync(dialog.FileName, CancellationToken.None));
        Info = "Şablon yazıldı.";
    }

    private Dictionary<string, string> Map() => Maps.ToDictionary(x => x.Field, x => x.Header);
}

public sealed record Choice<T>(string Label, T Value);

public partial class MapChoice : ObservableObject
{
    public MapChoice(string field, string header)
    {
        Field = field;
        _header = header;
    }

    public string Field { get; }
    [ObservableProperty] private string _header;
}
