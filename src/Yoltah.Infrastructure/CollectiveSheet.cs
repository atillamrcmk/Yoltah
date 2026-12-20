using ClosedXML.Excel;

namespace Yoltah.Infrastructure;

public sealed record SheetCellError(string Sheet, int Row, int Column, string ColumnLetter, string Error, string Expected);

public static class SheetErrorReport
{
    public static IReadOnlyList<SheetCellError> Read(string path)
    {
        ExcelSheets.GuardRead(path);
        using var book = new XLWorkbook(path);
        var errors = new List<SheetCellError>();
        foreach (var sheet in book.Worksheets)
        {
            foreach (var cell in sheet.CellsUsed())
            {
                if (!cell.Value.IsError)
                    continue;
                errors.Add(new SheetCellError(sheet.Name, cell.Address.RowNumber, cell.Address.ColumnNumber, cell.Address.ColumnLetter, ErrorLabel(cell.Value.GetError()), "Parasal tutar veya metin. Hata sıfır kabul edilmez."));
            }
        }
        return errors;
    }

    private static string ErrorLabel(XLError error) => error switch
    {
        XLError.NoValueAvailable => "#N/A",
        XLError.NameNotRecognized => "#NAME?",
        XLError.IncompatibleValue => "#VALUE!",
        XLError.CellReference => "#REF!",
        XLError.DivisionByZero => "#DIV/0!",
        XLError.NullValue => "#NULL!",
        XLError.NumberInvalid => "#NUM!",
        _ => error.ToString()
    };
}

public static class CollectiveSheet
{
    public static void Write(string path, string banner, IReadOnlyList<(string Label, decimal? Amount, string Status)> rows)
    {
        ExcelSheets.GuardWrite(path);
        using var book = new XLWorkbook();
        var sheet = book.AddWorksheet("Toplu bildirim");
        sheet.Style.Font.FontName = "Calibri";
        sheet.Style.Font.FontSize = 12;
        sheet.Cell(1, 1).Value = banner;
        sheet.Range(1, 1, 1, 3).Merge();
        sheet.Row(1).Style.Alignment.WrapText = true;
        sheet.Row(1).Height = 36;
        sheet.Cell(2, 1).Value = "Kalem";
        sheet.Cell(2, 2).Value = "Tutar";
        sheet.Cell(2, 3).Value = "Durum";
        sheet.Row(2).Style.Font.Bold = true;
        var index = 3;
        foreach (var row in rows)
        {
            sheet.Cell(index, 1).Value = row.Label;
            if (row.Amount is decimal amount)
            {
                sheet.Cell(index, 2).Value = amount;
                sheet.Cell(index, 2).Style.NumberFormat.Format = "#,##0.00";
            }
            sheet.Cell(index, 3).Value = row.Status;
            sheet.Row(index).Style.Alignment.WrapText = true;
            index++;
        }
        sheet.Column(1).Width = 32;
        sheet.Column(2).Width = 16;
        sheet.Column(3).Width = 56;
        sheet.SheetView.FreezeRows(2);
        book.SaveAs(path);
    }
}
