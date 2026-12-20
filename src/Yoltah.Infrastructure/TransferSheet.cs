using ClosedXML.Excel;

namespace Yoltah.Infrastructure;

public static class TransferSheet
{
    public static void Write(string path, string banner, IReadOnlyList<(string Label, string Value, string Note)> rows)
    {
        ExcelSheets.GuardWrite(path);
        using var book = new XLWorkbook();
        var sheet = book.AddWorksheet("Sevk gideri");
        sheet.Style.Font.FontName = "Calibri";
        sheet.Style.Font.FontSize = 12;
        sheet.Cell(1, 1).Value = banner;
        sheet.Range(1, 1, 1, 3).Merge();
        sheet.Row(1).Style.Alignment.WrapText = true;
        sheet.Row(1).Height = 48;
        sheet.Cell(2, 1).Value = "Kalem";
        sheet.Cell(2, 2).Value = "Tutar";
        sheet.Cell(2, 3).Value = "Dayanak";
        sheet.Row(2).Style.Font.Bold = true;
        var rowIndex = 3;
        foreach (var row in rows)
        {
            sheet.Cell(rowIndex, 1).Value = row.Label;
            sheet.Cell(rowIndex, 2).Value = row.Value;
            sheet.Cell(rowIndex, 3).Value = row.Note;
            sheet.Row(rowIndex).Style.Alignment.WrapText = true;
            sheet.Row(rowIndex).Height = Math.Max(22, 16 + row.Note.Length / 68d * 16);
            rowIndex++;
        }
        sheet.Column(1).Width = 36;
        sheet.Column(2).Width = 28;
        sheet.Column(3).Width = 72;
        sheet.SheetView.FreezeRows(2);
        book.SaveAs(path);
    }
}
