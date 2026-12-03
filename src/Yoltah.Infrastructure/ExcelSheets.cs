using ClosedXML.Excel;
using Yoltah.Application;
using Yoltah.Domain;

namespace Yoltah.Infrastructure;

internal sealed record ParsedPerson(int RowNumber, PersonnelEdit? Edit, string? Error);
internal sealed record ParsedDistance(string? Error, string? FromProvince, string? FromDistrict, string? ToProvince, string? ToDistrict, decimal Kilometers, string? Source);

internal static class ExcelSheets
{
    private static readonly string[] Fields = ["Sicil", "Ad", "Soyad", "Unvan", "Statu", "Birim", "KadroDerecesi", "AylikDerecesi", "Kademe", "EkGosterge", "GorevYeri", "MemuriyetMahalli", "GoreveBaslama"];

    public static IReadOnlyList<string> Headers(string path)
    {
        using var book = new XLWorkbook(path);
        var row = book.Worksheet(1).Row(1);
        return row.CellsUsed().Select(c => c.GetString().Trim()).Where(s => s.Length > 0).ToList();
    }

    public static void WriteTemplate(string path)
    {
        using var book = new XLWorkbook();
        var sheet = book.AddWorksheet("Personel");
        for (var i = 0; i < Fields.Length; i++)
            sheet.Cell(1, i + 1).Value = Fields[i];
        sheet.Cell(2, 1).Value = "ORNEK-0000";
        sheet.Cell(2, 2).Value = "Ad";
        sheet.Cell(2, 3).Value = "Soyad (Örnek)";
        sheet.Cell(2, 5).Value = "4/A";
        sheet.Cell(2, 7).Value = 8;
        sheet.Cell(2, 8).Value = 8;
        sheet.Cell(2, 9).Value = 1;
        sheet.Cell(2, 10).Value = 0;
        sheet.Row(1).Style.Font.Bold = true;
        sheet.Columns().AdjustToContents();
        book.SaveAs(path);
    }

    public static ExcelPreview PreviewPersonnel(string path, IReadOnlyDictionary<string, string> map)
    {
        var parsed = ReadPersonnel(path, map);
        return new ExcelPreview(Headers(path), parsed.Take(300).Select(x => new ExcelRowPreview(x.RowNumber, x.Edit is null ? "" : x.Edit.RegistryNumber + " " + x.Edit.FirstName + " " + x.Edit.LastName, x.Error is null, x.Error)).ToList());
    }

    public static List<ParsedPerson> ReadPersonnel(string path, IReadOnlyDictionary<string, string> map)
    {
        using var book = new XLWorkbook(path);
        var sheet = book.Worksheet(1);
        var header = sheet.Row(1).CellsUsed().ToDictionary(c => c.GetString().Trim(), c => c.Address.ColumnNumber, StringComparer.OrdinalIgnoreCase);
        var last = sheet.LastRowUsed()?.RowNumber() ?? 1;
        var rows = new List<ParsedPerson>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var r = 2; r <= last; r++)
        {
            string Cell(string field)
            {
                var name = map.TryGetValue(field, out var chosen) && !string.IsNullOrWhiteSpace(chosen) ? chosen : field;
                return header.TryGetValue(name, out var col) ? sheet.Cell(r, col).GetString().Trim() : "";
            }
            if (Fields.All(f => string.IsNullOrWhiteSpace(Cell(f))))
                continue;
            var sicil = Cell("Sicil");
            var ad = Cell("Ad");
            var soyad = Cell("Soyad");
            if (string.IsNullOrWhiteSpace(sicil) || string.IsNullOrWhiteSpace(ad) || string.IsNullOrWhiteSpace(soyad))
            {
                rows.Add(new ParsedPerson(r, null, $"Satır {r}: sicil, ad veya soyad eksik."));
                continue;
            }
            if (!seen.Add(sicil))
            {
                rows.Add(new ParsedPerson(r, null, $"Satır {r}: dosyada mükerrer sicil."));
                continue;
            }
            if (!int.TryParse(Cell("KadroDerecesi"), out var kadro) || kadro is < 1 or > 15
                || !int.TryParse(Cell("AylikDerecesi"), out var aylik) || aylik is < 1 or > 15
                || !int.TryParse(Cell("EkGosterge"), out var ek) || ek < 0)
            {
                rows.Add(new ParsedPerson(r, null, $"Satır {r}: derece veya ek gösterge geçersiz."));
                continue;
            }
            int.TryParse(Cell("Kademe"), out var kademe);
            DateOnly? start = DateOnly.TryParse(Cell("GoreveBaslama"), out var date) ? date : null;
            var statute = Cell("Statu") switch
            {
                "4/B" => EmploymentStatute.Sozlesmeli4B,
                "Diğer" => EmploymentStatute.Diger,
                "Harici" => EmploymentStatute.HariciKurum,
                _ => EmploymentStatute.Memur4A
            };
            rows.Add(new ParsedPerson(r, new PersonnelEdit(null, ad, soyad, sicil, Cell("Unvan"), statute, statute == EmploymentStatute.HariciKurum, Cell("Birim"), kadro, aylik, kademe, ek, Cell("GorevYeri"), Cell("MemuriyetMahalli"), start, true, false), null));
        }
        return rows;
    }

    public static List<ParsedDistance> ReadDistances(string path)
    {
        using var book = new XLWorkbook(path);
        var sheet = book.Worksheet(1);
        var last = sheet.LastRowUsed()?.RowNumber() ?? 1;
        var rows = new List<ParsedDistance>();
        for (var r = 2; r <= last; r++)
        {
            var from = sheet.Cell(r, 1).GetString().Trim();
            var to = sheet.Cell(r, 3).GetString().Trim();
            if (from.Length == 0 && to.Length == 0)
                continue;
            if (!sheet.Cell(r, 5).TryGetValue(out double km) || km < 0)
            {
                rows.Add(new ParsedDistance($"Satır {r}: kilometre geçersiz.", null, null, null, null, 0, null));
                continue;
            }
            rows.Add(new ParsedDistance(null, from, sheet.Cell(r, 2).GetString().Trim(), to, sheet.Cell(r, 4).GetString().Trim(), (decimal)km, sheet.Cell(r, 6).GetString().Trim()));
        }
        return rows;
    }

    public static void WriteCalculation(string path, CalculationDetail detail)
    {
        using var book = new XLWorkbook();
        var sheet = book.AddWorksheet("Hesap");
        sheet.Cell(1, 1).Value = "YOLTAH hesap dökümü";
        sheet.Cell(2, 1).Value = detail.State == CalculationState.Kesinlesti ? "Kesinleşmiş kayıt. Resmî bildirim formu değildir." : "TASLAK. Kesin mali sonuç değildir.";
        sheet.Cell(3, 1).Value = detail.SnapshotName;
        var row = 5;
        sheet.Cell(row, 1).Value = "Kalem";
        sheet.Cell(row, 2).Value = "Formül";
        sheet.Cell(row, 3).Value = "Tutar";
        sheet.Cell(row, 4).Value = "Dayanak";
        foreach (var line in detail.Outcome.Lines)
        {
            row++;
            sheet.Cell(row, 1).Value = line.Title;
            sheet.Cell(row, 2).Value = line.Formula;
            sheet.Cell(row, 3).Value = MoneyPolicy.FromKurus(line.RoundedKurus);
            sheet.Cell(row, 4).Value = line.Citation;
        }
        row += 2;
        sheet.Cell(row, 1).Value = "Toplam";
        sheet.Cell(row, 3).Value = detail.Outcome.TotalKurus is null ? "" : MoneyPolicy.FromKurus(detail.Outcome.TotalKurus.Value);
        sheet.Columns().AdjustToContents();
        book.SaveAs(path);
    }

    public static void WriteReport(string path, ReportQuery query, ReportFigures figures)
    {
        using var book = new XLWorkbook();
        var sheet = book.AddWorksheet("Rapor");
        sheet.Cell(1, 1).Value = "YOLTAH gider raporu";
        sheet.Cell(2, 1).Value = query.From.ToString("dd.MM.yyyy") + " - " + query.To.ToString("dd.MM.yyyy");
        sheet.Cell(3, 1).Value = "Toplam";
        sheet.Cell(3, 2).Value = figures.Total;
        sheet.Cell(5, 1).Value = "Grup";
        sheet.Cell(5, 2).Value = "Tutar";
        sheet.Cell(5, 3).Value = "Adet";
        var row = 6;
        foreach (var line in figures.Lines)
        {
            sheet.Cell(row, 1).Value = line.Label;
            sheet.Cell(row, 2).Value = line.Amount;
            sheet.Cell(row, 3).Value = line.Count;
            row++;
        }
        book.SaveAs(path);
    }
}
