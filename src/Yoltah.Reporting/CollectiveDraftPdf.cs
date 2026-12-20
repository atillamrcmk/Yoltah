using PdfSharp;
using PdfSharp.Drawing;
using PdfSharp.Pdf;

namespace Yoltah.Reporting;

public sealed record CollectivePdfRow(
    string Order,
    string Name,
    string Degree,
    string Step,
    string Ek,
    string Title,
    string Departure,
    string ReturnAt,
    string Fraction,
    string OneDay,
    string Daily,
    string Place,
    string TransportKind,
    string Transport,
    string Lodging,
    string Other,
    string Total,
    string Status);

public static class CollectiveDraftPdf
{
    public static int Write(string path, string office, string institution, string month, string year, string number, string preparedBy, string approver, string issuedOn, string banner, IReadOnlyList<CollectivePdfRow> rows)
    {
        DraftPdf.EnsureFont();
        var document = new PdfDocument();
        document.Info.Title = "Toplu seyahatler yolluk bildirimi taslağı";
        var font = new XFont("Noto Sans", 8, XFontStyleEx.Regular);
        var bold = new XFont("Noto Sans", 11, XFontStyleEx.Regular);
        var page = document.AddPage();
        page.Size = PageSize.A4;
        page.Orientation = PageOrientation.Landscape;
        var gfx = XGraphics.FromPdfPage(page);
        var y = DrawHeader(gfx, bold, font, office, institution, month, year, number, banner);
        var index = 0;
        foreach (var row in rows)
        {
            if (y > 520)
            {
                gfx.Dispose();
                page = document.AddPage();
                page.Size = PageSize.A4;
                page.Orientation = PageOrientation.Landscape;
                gfx = XGraphics.FromPdfPage(page);
                y = DrawHeader(gfx, bold, font, office, institution, month, year, number, banner);
            }
            DrawRow(gfx, font, y, row, index % 2 == 1);
            y += 16;
            index++;
        }
        if (y > 500)
        {
            gfx.Dispose();
            page = document.AddPage();
            page.Size = PageSize.A4;
            page.Orientation = PageOrientation.Landscape;
            gfx = XGraphics.FromPdfPage(page);
            y = 36;
        }
        y += 18;
        gfx.DrawString("Personel beyanı: Tutarlar taslaktır. İmza resmi ödeme belgesi oluşturmaz.", font, XBrushes.Black, new XRect(28, y, 760, 14), XStringFormats.TopLeft);
        y += 28;
        gfx.DrawString("Düzenleyen: " + preparedBy, font, XBrushes.Black, new XRect(28, y, 360, 14), XStringFormats.TopLeft);
        gfx.DrawString("Birim yetkilisi: " + approver, font, XBrushes.Black, new XRect(420, y, 360, 14), XStringFormats.TopLeft);
        y += 18;
        gfx.DrawString("Belge tarihi: " + issuedOn, font, XBrushes.Black, new XRect(28, y, 360, 14), XStringFormats.TopLeft);
        gfx.Dispose();
        var count = document.PageCount;
        document.Save(path);
        return count;
    }

    private static double DrawHeader(XGraphics gfx, XFont bold, XFont font, string office, string institution, string month, string year, string number, string banner)
    {
        gfx.DrawString("Toplu Seyahatler Yolluk Bildirimi — taslak", bold, XBrushes.Black, new XRect(28, 24, 780, 14), XStringFormats.TopLeft);
        gfx.DrawString($"Dairesi: {office}    Kurum: {institution}    Ay: {month}    Bütçe yılı: {year}    Sıra: {number}", font, XBrushes.Black, new XRect(28, 40, 780, 12), XStringFormats.TopLeft);
        gfx.DrawString(banner, font, XBrushes.Black, new XRect(28, 52, 780, 12), XStringFormats.TopLeft);
        var x = 24d;
        for (var i = 0; i < Columns.Length; i++)
        {
            gfx.DrawString(Columns[i].Header, font, XBrushes.Black, new XRect(x, 70, Columns[i].Width, 12), XStringFormats.TopLeft);
            x += Columns[i].Width;
        }
        return 86;
    }

    private static void DrawRow(XGraphics gfx, XFont font, double y, CollectivePdfRow row, bool shade)
    {
        if (shade)
            gfx.DrawRectangle(new XSolidBrush(XColor.FromArgb(240, 244, 248)), new XRect(26, y - 2, 790, 15));
        var values = new[] { row.Order, row.Name, row.Degree, row.Step, row.Ek, row.Title, row.Departure, row.ReturnAt, row.Fraction, row.OneDay, row.Daily, row.Place, row.TransportKind, row.Transport, row.Lodging, row.Other, row.Total, row.Status };
        var x = 24d;
        for (var i = 0; i < values.Length; i++)
        {
            var column = Columns[i];
            var rect = new XRect(x, y, column.Width - 4, 12);
            gfx.DrawString(Trim(values[i], column.Chars), font, XBrushes.Black, rect, column.Money ? XStringFormats.TopRight : XStringFormats.TopLeft);
            x += column.Width;
        }
    }

    private static readonly (string Header, double Width, int Chars, bool Money)[] Columns =
    [
        ("Sıra", 26, 4, false),
        ("Ad", 64, 12, false),
        ("Dr", 20, 3, false),
        ("Kd", 20, 3, false),
        ("Ek", 28, 5, false),
        ("Unvan", 88, 18, false),
        ("Gidiş", 62, 13, false),
        ("Dönüş", 62, 13, false),
        ("Kesir", 28, 5, false),
        ("1 gün", 40, 8, true),
        ("Gündelik", 48, 9, true),
        ("Yer", 56, 11, false),
        ("Taşıt", 42, 8, false),
        ("Ücret", 36, 7, true),
        ("Konak.", 36, 7, true),
        ("Diğer", 32, 6, true),
        ("Toplam", 44, 8, true),
        ("Durum", 36, 7, false)
    ];

    private static string Trim(string value, int max) => string.IsNullOrEmpty(value) ? "" : value.Length <= max ? value : value[..max];
}
