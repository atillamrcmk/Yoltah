using ClosedXML.Excel;
using PdfSharp.Pdf.IO;
using Yoltah.Infrastructure;
using Yoltah.Reporting;

namespace Yoltah.IntegrationTests;

public class CollectiveDraftTests
{
    [Fact]
    public void Excel_errors_keep_their_cell_and_are_not_zero()
    {
        var path = Path.Combine(Path.GetTempPath(), "yoltah-hucre-hata.xlsx");
        using (var book = new XLWorkbook())
        {
            var sheet = book.AddWorksheet("H");
            sheet.Cell(2, 1).Value = XLError.NoValueAvailable;
            sheet.Cell(3, 2).Value = XLError.NameNotRecognized;
            sheet.Cell(4, 3).Value = XLError.IncompatibleValue;
            sheet.Cell(5, 4).Value = XLError.CellReference;
            book.SaveAs(path);
        }
        var errors = SheetErrorReport.Read(path);
        Assert.Equal(4, errors.Count);
        Assert.Contains(errors, error => error.Row == 2 && error.ColumnLetter == "A" && error.Error == "#N/A");
        Assert.Contains(errors, error => error.Error == "#NAME?");
        Assert.Contains(errors, error => error.Row == 3 && error.ColumnLetter == "B");
        Assert.Contains(errors, error => error.Row == 4 && error.ColumnLetter == "C");
        Assert.Contains(errors, error => error.Row == 5 && error.ColumnLetter == "D");
        Assert.DoesNotContain(errors, error => error.Error == "0");
    }

    [Fact]
    public void Draft_pdf_is_landscape_and_continues_on_another_page()
    {
        var rows = Enumerable.Range(1, 40).Select(index => new CollectivePdfRow(
            index.ToString(), "Personel " + index, "8", "2", "1400", "Uzman çavuş",
            "01.06.2026 12:00", "01.06.2026 21:30", "2/3", "850,00", "566,67", "Görev yeri",
            "Resmî araç", "0,00", "0,00", "0,00", "566,67", "Taslak")).ToList();
        var path = Path.Combine(Path.GetTempPath(), "yoltah-toplu.pdf");
        var pages = CollectiveDraftPdf.Write(path, "Daire", "Örnek Kurum", "Haziran", "2026", "1", "Düzenleyen", "Yetkili", "03.12.2026", "Resmî Örnek 29 değildir.", rows);
        Assert.True(pages > 1);
        using var document = PdfReader.Open(path, PdfDocumentOpenMode.Import);
        Assert.True(document.Pages[0].Width > document.Pages[0].Height);
        Assert.True(document.Pages[1].Width > document.Pages[1].Height);
    }

    [Fact]
    public void Excel_money_is_a_number_and_a_missing_amount_stays_blank()
    {
        var path = Path.Combine(Path.GetTempPath(), "yoltah-toplu.xlsx");
        CollectiveSheet.Write(path, "Taslak. Resmî belge değildir.", [("Personel B", 580.00m, "Satır"), ("Personel A", null, "Kesin tutar yok")]);
        using var book = new XLWorkbook(path);
        var amount = book.Worksheet(1).Cell(3, 2);
        var missing = book.Worksheet(1).Cell(4, 2);
        Assert.Equal(XLDataType.Number, amount.DataType);
        Assert.Equal(580d, amount.GetDouble());
        Assert.True(missing.Value.IsBlank);
    }
}
