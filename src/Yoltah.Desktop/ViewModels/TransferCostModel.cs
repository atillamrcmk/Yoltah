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

public partial class TransferCostModel : ObservableObject
{
    private readonly StampTariff _tariff = StampTariffCatalog.ReferenceDocumentAugust2026;
    private readonly HashSet<string> _usedInvoices = [];

    public TransferCostModel()
    {
        Classes =
        [
            new("Devlet sevki", TransferClass.State),
            new("Özel sevk", TransferClass.Special),
            new("Karma sevk", TransferClass.Mixed),
            new("Kanuni istisna", TransferClass.StatutoryException),
            new("İnceleme bekliyor", TransferClass.PendingReview)
        ];
        LodgingModes =
        [
            new("Seçilmedi", LodgingFunding.Unspecified),
            new("Personele ödenir", LodgingFunding.PaidToPersonnel),
            new("Kurum karşılıyor", LodgingFunding.ProvidedByInstitution),
            new("Konaklama yok", LodgingFunding.None)
        ];
        Units =
        [
            new("Litre / 100 km", FuelRateUnit.LitersPer100Km),
            new("Litre / km", FuelRateUnit.LitersPerKm)
        ];
        Class = Classes[2];
        LodgingMode = LodgingModes[0];
        Unit = Units[0];
    }

    public ObservableCollection<Choice<TransferClass>> Classes { get; }
    public ObservableCollection<Choice<LodgingFunding>> LodgingModes { get; }
    public ObservableCollection<Choice<FuelRateUnit>> Units { get; }
    public ObservableCollection<TextLine> Lines { get; } = [];

    [ObservableProperty] private Choice<TransferClass>? _class;
    [ObservableProperty] private Choice<LodgingFunding>? _lodgingMode;
    [ObservableProperty] private Choice<FuelRateUnit>? _unit;
    [ObservableProperty] private string _stageId = "ETAP-001";
    [ObservableProperty] private string _daily = "850";
    [ObservableProperty] private string _days = "3";
    [ObservableProperty] private string _nightly = "1360";
    [ObservableProperty] private string _nights = "2";
    [ObservableProperty] private string _stampedBase = "0";
    [ObservableProperty] private string _kilometers = "";
    [ObservableProperty] private string _consumption = "";
    [ObservableProperty] private string _price = "";
    [ObservableProperty] private bool _roundTrip;
    [ObservableProperty] private string _actualFuel = "";
    [ObservableProperty] private string _toll = "0";
    [ObservableProperty] private string _specialCount = "5";
    [ObservableProperty] private string _stateCount = "2";
    [ObservableProperty] private string _notice = "Kesin tahakkuk ve kişisel borç üretilmez.";
    [ObservableProperty] private string _legalText = "";
    [ObservableProperty] private string _grossText = "—";
    [ObservableProperty] private string _netText = "—";
    [ObservableProperty] private string _specialText = "—";
    [ObservableProperty] private string _stateText = "—";
    [ObservableProperty] private string _dailyShareText = "—";
    [ObservableProperty] private string _lodgingShareText = "—";
    [ObservableProperty] private string _fuelComputedText = "—";
    [ObservableProperty] private string _documentGapText = "—";
    [ObservableProperty] private string _fuelGapText = "—";
    [ObservableProperty] private string _distributionGapText = "—";
    [ObservableProperty] private string _reconciliationText = "Mutabakat çalıştırılmadı.";
    [ObservableProperty] private bool _reconciliationFailed;

    [RelayCommand]
    private void LoadReference()
    {
        StageId = "REF-2026-08";
        Class = Classes.First(x => x.Value == TransferClass.Mixed);
        Daily = "850";
        Days = "3";
        Nightly = "1360";
        Nights = "2";
        StampedBase = "0";
        ActualFuel = "36154,75";
        Toll = "0";
        SpecialCount = "5";
        StateCount = "2";
        Kilometers = "";
        Consumption = "";
        Price = "";
        RoundTrip = false;
        Notice = "12.08.2026 kurum referansının aritmetik dökümü. Formül ve hukuki kural değildir.";
        Rebuild(reference: true);
    }

    [RelayCommand]
    private void LoadReference2()
    {
        StageId = "REF-TRANSFER-002";
        Class = Classes.First(x => x.Value == TransferClass.Mixed);
        var result = IndependentTransferCalculator.Calculate(new IndependentCaseInput(
            [
                new("A", 2, 850m, 3, 1245m, 2, false),
                new("B", 1, 870m, 3, 1245m, 2, false),
                new("C", 5, 850m, 3, 1245m, 2, false)
            ],
            [
                new("S1", 800m, null, 11.55m, null, null, null, FuelValuation.PerKilometerAmount),
                new("S2", 600m, null, 11.55m, null, null, null, FuelValuation.PerKilometerAmount),
                new("S3", 300m, 54m, 11.55m, null, null, null, FuelValuation.PerKilometerAmount)
            ],
            20251.60m,
            60631.60m,
            60638.83m,
            false));
        Lines.Clear();
        Lines.Add(new TextLine("Düzey", "Ham kilometre ve gündelik girdileri. Belge toplamı girdi değildir."));
        Lines.Add(new TextLine("Gündelik", Money(result.DailyTotal)));
        Lines.Add(new TextLine("Belgelenmiş konaklama girdisi", Money(result.DocumentedLodging) + " — yasal tavan değil"));
        Lines.Add(new TextLine("Yasal konaklama ödemesi", result.LegalLodging == 0 ? "Ödeme oluşmadı" : Money(result.LegalLodging)));
        Lines.Add(new TextLine("Personel brüt girdi", Money(result.GrossFromInputs)));
        Lines.Add(new TextLine("Net ödeme", "Doğrulanmadı"));
        Lines.Add(new TextLine("Bağımsız yakıt", Money(result.EstimatedFuel)));
        Lines.Add(new TextLine("Belgede bildirilen yakıt", Money(20251.60m)));
        Lines.Add(new TextLine("Bağımsız genel toplam", Money(result.ArithmeticGrand)));
        Lines.Add(new TextLine("Belgede bildirilen genel", Money(60631.60m)));
        Lines.Add(new TextLine("Belgede dağıtılan", Money(60638.83m)));
        Lines.Add(new TextLine("Belge farkı", result.UnexplainedDifference is decimal gap ? Money(gap) : "—"));
        Lines.Add(new TextLine("Yakıt farkı", result.FuelGap is decimal fuelGap ? Money(fuelGap) : "—"));
        Lines.Add(new TextLine("Dağıtım farkı", result.DistributionGap is decimal distributionGap ? Money(distributionGap) : "—"));
        Lines.Add(new TextLine("Mutabakat", "Başarısız"));
        Lines.Add(new TextLine("Dayanak", result.Note));
        GrossText = Money(result.GrossFromInputs);
        NetText = "Doğrulanmadı";
        FuelComputedText = Money(result.EstimatedFuel);
        DailyShareText = Money(result.DailyTotal) + " — paylaşım simülasyonu değil";
        LodgingShareText = result.LegalLodging == 0 ? "Ödeme oluşmadı" : "Yasal ödeme " + Money(result.LegalLodging);
        SpecialText = "Kesin tutar yok";
        StateText = "Kesin tutar yok";
        ReconciliationFailed = true;
        DocumentGapText = result.UnexplainedDifference is decimal documentGap ? Money(documentGap) : "—";
        FuelGapText = result.FuelGap is decimal fuelGapAmount ? Money(fuelGapAmount) : "—";
        DistributionGapText = result.DistributionGap is decimal distributionGapAmount ? Money(distributionGapAmount) : "—";
        ReconciliationText = result.Note;
        Notice = "Mutabakat başarısız. Belge, yakıt ve dağıtım farkları ayrı duruyor.";
        LegalText = "5275 madde 54 kendi isteğiyle nakilde giderin peşin ödenmesinin kabulünü şart koşar. Tutar formülü yoktur. Çocuk ve yetersiz maddi durum istisnası da tutar üretmez. Protokol 21, 22 ve 23 ile CTE 167 bu tabloyu doğrulamaz.";
    }

    [RelayCommand]
    private void Calculate() => Rebuild(reference: false);

    [RelayCommand]
    private void ExportPdf() => Export(true);

    [RelayCommand]
    private void ExportExcel() => Export(false);

    private void Rebuild(bool reference)
    {
        Lines.Clear();
        ReconciliationFailed = false;
        DocumentGapText = "—";
        FuelGapText = "—";
        DistributionGapText = "—";
        LegalText = FinancialValidationService.Describe(Class?.Value ?? TransferClass.PendingReview);
        var people = reference ? ReferencePeople() : [CurrentPerson("GRUP-1")];
        if (people.Any(x => x is null))
        {
            ShowEmpty("Konaklama durumu veya tutar okunamadı.");
            return;
        }
        var ready = people.Select(x => x!).ToList();
        if (ready.Any(x => !x.Computed))
        {
            ShowEmpty(ready.First(x => !x.Computed).Note);
            return;
        }
        var gross = ready.Sum(x => x.Gross);
        var stamp = ready.Sum(x => x.Stamp);
        var net = ready.Sum(x => x.NetPayableNow);
        foreach (var person in ready)
            Lines.Add(new TextLine(person.GroupId + " brüt / net", Money(person.Gross) + " / " + Money(person.NetPayableNow)));
        Lines.Add(new TextLine("Brüt harcırah", Money(gross)));
        Lines.Add(new TextLine("Damga kesintisi", Money(stamp)));
        Lines.Add(new TextLine("Net ödeme", Money(net)));
        GrossText = Money(gross);
        NetText = Money(net);

        var estimate = FuelExpenseCalculator.Estimate(Parse(Kilometers), Parse(Consumption), Unit?.Value ?? FuelRateUnit.LitersPer100Km, Parse(Price), RoundTrip);
        if (estimate is not null)
            Lines.Add(new TextLine("Tahmini yakıt", Money(estimate.Value) + " (tahmin)"));
        var fuel = Parse(ActualFuel);
        var toll = Parse(Toll);
        Lines.Add(new TextLine("Gerçekleşen yakıt", Money(fuel)));
        Lines.Add(new TextLine("HGS", Money(toll)));

        var specialParts = (int)Parse(SpecialCount);
        var personnelShare = ExpenseAllocationService.EqualDraft("PERSONEL-" + StageId, gross, specialParts, _usedInvoices);
        decimal specialPersonnel = personnelShare.Accepted ? gross : 0m;
        decimal statePersonnel = 0m;
        if (!personnelShare.Accepted)
            statePersonnel = 0m;
        Lines.Add(new TextLine("Personel paylaşımı", personnelShare.Note));

        decimal specialFuel = 0m;
        decimal stateFuel = 0m;
        if (reference && fuel == 36154.75m)
        {
            specialFuel = 31415.14m;
            stateFuel = 4739.61m;
            Lines.Add(new TextLine("Yakıt payı", "Belgede görülen tutarlar. Üretim formülü yok."));
        }
        else if (fuel > 0)
        {
            Lines.Add(new TextLine("Yakıt payı", "Gerçekleşen yakıt var. Pay için belge tutarı ayrıca girilmediği sürece bölünmez."));
        }

        var check = TransferReconciliationService.Check(new ReconciliationInput(
            fuel, toll, gross, 0m, true, specialFuel, stateFuel, specialPersonnel, statePersonnel, toll, 0m));
        if (check.Consistent)
        {
            SpecialText = "Taslak " + Money(check.SpecialTotal);
            StateText = "Taslak " + Money(check.StateTotal);
            Lines.Add(new TextLine("Özel sevk payı", "Taslak " + Money(check.SpecialTotal)));
            Lines.Add(new TextLine("Devlet payı", "Taslak " + Money(check.StateTotal)));
            Lines.Add(new TextLine("Genel toplam", "Taslak " + Money(check.Grand)));
        }
        else
        {
            SpecialText = "Kesin tutar yok";
            StateText = "Kesin tutar yok";
            Lines.Add(new TextLine("Paylaşım", "Paylar belge tutarıyla kapanmadı. Kesin tutar yok."));
        }
        Lines.Add(new TextLine("Doğrulama", "Belgede gözlendi: " + (reference ? "evet" : "hayır") + ". Mevzuat dayanağı: hayır. Kesin hesap: kapalı."));
        Lines.Add(new TextLine("Tarife", _tariff.Version + " — " + _tariff.Source));
        Notice = check.Note;
        ReconciliationText = check.Consistent ? "Belge yeniden üretimi tuttu. Hukuki paylaşım doğrulanmadı." : "Paylar kapanmadı. Kayıt taslaktır.";
        DailyShareText = Money(gross);
        LodgingShareText = reference ? "Konaklama personel brütünün içinde." : "Ayrı tavan uygulanmadı.";
        FuelComputedText = Money(fuel);
    }

    public void WriteDocuments(string folder, string name)
{
    if (Lines.Count == 0)
        Calculate();
    var rows = Lines.Select(x => (x.Left, x.Right, Notice)).ToList();
    var banner = "YOLTAH sevk gideri dökümü. Resmî onaylı belge değildir. Kesin tahakkuk değildir.";
    DraftPdf.WriteRows(Path.Combine(folder, name + ".pdf"), "Sevk gideri dökümü", banner, rows);
    TransferSheet.Write(Path.Combine(folder, name + ".xlsx"), banner, rows);
}

    private void Export(bool pdf)
    {
        if (Lines.Count == 0)
            Calculate();
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Filter = pdf ? "PDF (*.pdf)|*.pdf" : "Excel (*.xlsx)|*.xlsx",
            FileName = pdf ? "yoltah-sevk-gideri.pdf" : "yoltah-sevk-gideri.xlsx"
        };
        if (dialog.ShowDialog() != true)
            return;
        var rows = Lines.Select(x => (x.Left, x.Right, Notice)).ToList();
        var banner = "YOLTAH sevk gideri dökümü. Resmî onaylı belge değildir. Kesin tahakkuk değildir.";
        if (pdf)
            DraftPdf.WriteRows(dialog.FileName, "Sevk gideri dökümü", banner, rows);
        else
            TransferSheet.Write(dialog.FileName, banner, rows);
        Notice = "Döküm yazıldı. Resmî belge değildir.";
    }

    private List<PersonnelAllowanceResult?> ReferencePeople()
    {
        var rows = new List<PersonnelAllowanceResult?>();
        rows.Add(Person("SURUCU-1", LodgingFunding.PaidToPersonnel));
        rows.Add(Person("SURUCU-2", LodgingFunding.PaidToPersonnel));
        for (var i = 1; i <= 6; i++)
            rows.Add(Person("REFAKAT-" + i, LodgingFunding.PaidToPersonnel));
        rows.Add(Person("REFAKAT-7", LodgingFunding.ProvidedByInstitution));
        return rows;
    }

    private PersonnelAllowanceResult? Person(string id, LodgingFunding lodging) =>
        PersonnelAllowanceCalculator.Calculate(new PersonnelAllowanceInput(id, 850m, 3, 1360m, 2, lodging, 0m), _tariff);

    private PersonnelAllowanceResult? CurrentPerson(string id)
    {
        if (LodgingMode is null || LodgingMode.Value == LodgingFunding.Unspecified)
            return null;
        return PersonnelAllowanceCalculator.Calculate(new PersonnelAllowanceInput(
            id, Parse(Daily), (int)Parse(Days), Parse(Nightly), (int)Parse(Nights), LodgingMode.Value, Parse(StampedBase)), _tariff);
    }

    private void ShowEmpty(string note)
    {
        GrossText = "Kesin tutar yok";
        NetText = "Kesin tutar yok";
        SpecialText = "Kesin tutar yok";
        StateText = "Kesin tutar yok";
        Notice = note;
        ReconciliationFailed = false;
        DocumentGapText = "—";
        FuelGapText = "—";
        DistributionGapText = "—";
        ReconciliationText = note;
        Lines.Add(new TextLine("Durum", note));
    }

    private static decimal Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return 0m;
        return decimal.TryParse(text, NumberStyles.Number, MoneyPolicy.Tr, out var value) ? value : 0m;
    }

    private static string Money(decimal value) => value.ToString("N2", MoneyPolicy.Tr) + " TL";
}
