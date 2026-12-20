using System.Collections.ObjectModel;
using System.IO;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Yoltah.Domain;
using Yoltah.Infrastructure;
using Yoltah.Reporting;
using Yoltah.RuleEngine;

namespace Yoltah.Desktop.ViewModels;

public sealed class CollectiveRow
{
    public string Name { get; init; } = "";
    public string Title { get; init; } = "";
    public string Degree { get; init; } = "";
    public string Ek { get; init; } = "";
    public string Fraction { get; init; } = "";
    public string OneDay { get; init; } = "";
    public string Daily { get; init; } = "";
    public string Total { get; init; } = "";
    public string Status { get; init; } = "";
}

public partial class CollectiveTravelModel : ObservableObject
{
    private CollectiveComputation? _last;

    public ObservableCollection<CollectiveRow> Rows { get; } = [];

    [ObservableProperty] private string _office = "Örnek daire";
    [ObservableProperty] private string _institution = "Örnek Kurum";
    [ObservableProperty] private string _month = "Haziran";
    [ObservableProperty] private string _year = "2026";
    [ObservableProperty] private string _number = "1";
    [ObservableProperty] private string _place = "Görev yeri";
    [ObservableProperty] private string _transportKind = "Resmî araç";
    [ObservableProperty] private string _preparedBy = "";
    [ObservableProperty] private string _approver = "";
    [ObservableProperty] private string _issuedOn = "03.12.2026";
    [ObservableProperty] private string _notice = "Kesin belge üretilmez. Eksik satır sıfır gösterilmez.";
    [ObservableProperty] private string _lineTotalText = "Kesin toplam yok";
    [ObservableProperty] private string _grandTotalText = "Kesin toplam yok";

    [RelayCommand]
    private void LoadSample()
    {
        _last = CollectiveTravelCalculator.Calculate(Sample(contractVerified: false));
        Show(_last);
        Notice = "Personel A'nın sözleşmesi doğrulanmadı. Üç uzman çavuşun satır toplamı genel toplam değildir.";
    }

    [RelayCommand]
    private void LoadVerifiedContract()
    {
        _last = CollectiveTravelCalculator.Calculate(Sample(contractVerified: true));
        Show(_last);
    }

    [RelayCommand]
    private void WriteSamples()
    {
        if (_last is null)
            LoadSample();
        var folder = Path.Combine(AppContext.BaseDirectory, "toplu-cikti");
        Directory.CreateDirectory(folder);
        WriteFiles(folder);
        Notice = "Taslak dosyalar yazıldı: " + folder;
    }

    private void Show(CollectiveComputation result)
    {
        Rows.Clear();
        foreach (var line in result.Lines)
        {
            Rows.Add(new CollectiveRow
            {
                Name = line.Name,
                Title = line.Title,
                Degree = line.Degree?.ToString() ?? "—",
                Ek = line.Ek?.ToString() ?? "—",
                Fraction = line.FractionText,
                OneDay = line.FullDaily is decimal full ? Money(full) : "Kesin tutar yok",
                Daily = line.LineRoundedDaily is decimal daily ? Money(daily) : "Kesin tutar yok",
                Total = line.LineTotal is decimal total ? Money(total) : "Kesin tutar yok",
                Status = line.Complete ? "Hesaplandı" : "Eksik"
            });
        }
        LineTotalText = result.LineRoundedGrand is decimal lineGrand ? "Satır yuvarlama " + Money(lineGrand) : "Kesin toplam yok";
        GrandTotalText = result.TotalRoundedGrand is decimal grand ? "Toplam yuvarlama " + Money(grand) : "Kesin toplam yok";
        if (result.CompletedLineSubtotal is decimal sub)
            Notice = "Tamamlanan satırların ara toplamı " + Money(sub) + ". Bu genel kesin toplam değildir. " + result.Note;
        else
            Notice = result.Note;
    }

    public void ExportTo(string folder)
{
    Directory.CreateDirectory(folder);
    if (_last is null)
        LoadSample();
    WriteFiles(folder);
}

    private void WriteFiles(string folder)
    {
        var result = _last ?? CollectiveTravelCalculator.Calculate(Sample(false));
        var pdfRows = result.Lines.Select((line, index) => new CollectivePdfRow(
            (index + 1).ToString(), line.Name, line.Degree?.ToString() ?? "", line.Step?.ToString() ?? "", line.Ek?.ToString() ?? "",
            line.Title, "01.06.2026 12:00", "01.06.2026 21:30", line.FractionText,
            Text(line.FullDaily), Text(line.LineRoundedDaily), Place, TransportKind, "0,00", "0,00", "0,00", Text(line.LineTotal), line.Complete ? "Taslak" : "Eksik")).ToList();
        CollectiveDraftPdf.Write(Path.Combine(folder, "toplu-seyahat-taslak.pdf"), Office, Institution, Month, Year, Number, PreparedBy, Approver, IssuedOn,
            "Kurum içi hazırlık çıktısıdır. Resmî Örnek 29 olarak onaylanmamıştır. Yuvarlama politikası seçilmemiştir.", pdfRows);
        CollectiveSheet.Write(Path.Combine(folder, "toplu-seyahat-taslak.xlsx"), "Taslak. Formül hatası sıfıra çevrilmez. Resmî belge değildir.",
            result.Lines.Select(line => (line.Name, line.LineTotal, line.Complete ? "Hesaplandı" : line.Note)).ToList());
    }

    private static CollectiveTrip Sample(bool contractVerified) => new(
        new DateTime(2026, 6, 1, 12, 0, 0),
        new DateTime(2026, 6, 1, 21, 30, 0),
        true,
        [
            new("B", "Personel B", "Jandarma uzman çavuş", EmploymentStatute.UzmanErbas, true, 1, 2, 3600, null, false, 0, 0, 0),
            new("C", "Personel C", "Jandarma uzman çavuş", EmploymentStatute.UzmanErbas, true, 8, 2, 1400, null, false, 0, 0, 0),
            new("D", "Personel D", "Jandarma uzman çavuş", EmploymentStatute.UzmanErbas, true, 8, 2, 1400, null, false, 0, 0, 0),
            new("A", "Personel A", "4/B sözleşmeli şoför", EmploymentStatute.Sozlesmeli4B, false, 12, 2, null, contractVerified ? 850m : null, contractVerified, 0, 0, 0)
        ]);

    private static string Money(decimal value) => value.ToString("N2", MoneyPolicy.Tr) + " TL";
    private static string Text(decimal? value) => value is decimal amount ? amount.ToString("N2", MoneyPolicy.Tr) : "Kesin tutar yok";
}
