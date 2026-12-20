using System.Reflection;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp;
using PdfSharp.Pdf;
using Yoltah.Domain;

namespace Yoltah.Reporting;

public static class DraftPdf
{
    static DraftPdf()
    {
        if (GlobalFontSettings.FontResolver is null)
            GlobalFontSettings.FontResolver = new NotoResolver();
    }

    public static void EnsureFont() { }

    public static void Write(string path, string institution, string personnel, CalculationOutcome outcome, bool finalized)
    {
        var document = new PdfDocument();
        document.Info.Title = "YOLTAH hesap dökümü";
        document.Info.Author = institution;
        var font = new XFont("Noto Sans", 10, XFontStyleEx.Regular);
        var bold = new XFont("Noto Sans", 12, XFontStyleEx.Regular);
        var small = new XFont("Noto Sans", 8, XFontStyleEx.Regular);
        PdfPage? page = null;
        XGraphics? gfx = null;
        var y = 48d;
        var pageNo = 0;

        void NewPage()
        {
            gfx?.Dispose();
            page = document.AddPage();
            page.Size = PageSize.A4;
            gfx = XGraphics.FromPdfPage(page);
            pageNo++;
            y = 42;
            gfx.DrawString(institution, bold, XBrushes.Black, new XRect(36, y, 520, 18), XStringFormats.TopLeft);
            y += 18;
            gfx.DrawString(finalized ? "Hesap dökümü – resmî Örnek 27/28/29 ve e-Yolluk belgesi değildir" : "TASLAK – kesin mali sonuç ve e-Yolluk belgesi değildir", font, XBrushes.DarkRed, new XRect(36, y, 520, 16), XStringFormats.TopLeft);
            DrawHeader(gfx, font);
            y = 102;
        }

        NewPage();
        gfx!.DrawString(personnel + "   " + outcome.MissionLabel, font, XBrushes.Black, new XRect(36, y, 520, 16), XStringFormats.TopLeft);
        y += 16;
        gfx.DrawString("Tarife " + outcome.TariffVersion + "   Kural " + outcome.RuleSetVersion + "   " + TurkishLabels.Verification(outcome.Verification), small, XBrushes.Black, new XRect(36, y, 520, 14), XStringFormats.TopLeft);
        y += 20;
        foreach (var line in outcome.Lines)
        {
            if (y > 760) NewPage();
            gfx.DrawString(line.Title, font, XBrushes.Black, new XRect(36, y, 120, 28), XStringFormats.TopLeft);
            gfx.DrawString(Trim(line.Formula, 70), small, XBrushes.Black, new XRect(160, y, 250, 28), XStringFormats.TopLeft);
            gfx.DrawString(MoneyPolicy.Format(line.RoundedKurus), font, XBrushes.Black, new XRect(420, y, 140, 16), XStringFormats.TopLeft);
            y += 30;
        }
        y += 8;
        gfx.DrawString("Toplam: " + MoneyPolicy.Format(outcome.TotalKurus), bold, XBrushes.Black, new XRect(36, y, 500, 18), XStringFormats.TopLeft);
        y += 16;
        gfx.DrawString("Avans: " + MoneyPolicy.Format(outcome.AdvanceKurus) + "    Ödenecek: " + MoneyPolicy.Format(outcome.PayableKurus) + "    İade: " + MoneyPolicy.Format(outcome.RefundKurus), font, XBrushes.Black, new XRect(36, y, 520, 16), XStringFormats.TopLeft);
        y += 22;
        foreach (var citation in outcome.Citations)
        {
            if (y > 760) NewPage();
            gfx.DrawString(Trim(citation.RuleCode + " – " + citation.Text, 110), small, XBrushes.Black, new XRect(36, y, 520, 24), XStringFormats.TopLeft);
            y += 22;
        }
        y += 24;
        gfx.DrawString("Düzenleyen imza alanı", small, XBrushes.Black, new XRect(36, y, 200, 14), XStringFormats.TopLeft);
        gfx.DrawString("Kontrol imza alanı", small, XBrushes.Black, new XRect(320, y, 200, 14), XStringFormats.TopLeft);
        gfx.Dispose();
        gfx = null;
        for (var i = 0; i < document.PageCount; i++)
        {
            using var g = XGraphics.FromPdfPage(document.Pages[i]);
            g.DrawString((i + 1) + " / " + document.PageCount, small, XBrushes.Black, new XRect(480, 810, 80, 12), XStringFormats.TopLeft);
        }
        document.Save(path);
    }

    private static void DrawHeader(XGraphics gfx, XFont font)
    {
        gfx.DrawRectangle(XPens.DarkGray, 36, 78, 523, 18);
        gfx.DrawString("Kalem", font, XBrushes.Black, new XRect(40, 80, 100, 14), XStringFormats.TopLeft);
        gfx.DrawString("Hesaplama", font, XBrushes.Black, new XRect(164, 80, 200, 14), XStringFormats.TopLeft);
        gfx.DrawString("Tutar", font, XBrushes.Black, new XRect(424, 80, 100, 14), XStringFormats.TopLeft);
    }

    public static void WriteRows(string path, string title, string banner, IReadOnlyList<(string Label, string Value, string Note)> rows)
    {
        var document = new PdfDocument();
        document.Info.Title = title;
        var font = new XFont("Noto Sans", 11, XFontStyleEx.Regular);
        var bold = new XFont("Noto Sans", 14, XFontStyleEx.Regular);
        var page = document.AddPage();
        page.Size = PageSize.A4;
        var gfx = XGraphics.FromPdfPage(page);
        var y = 42d;
        void NewPage()
        {
            gfx.Dispose();
            page = document.AddPage();
            page.Size = PageSize.A4;
            gfx = XGraphics.FromPdfPage(page);
            y = 42;
        }
        gfx.DrawString(title, bold, XBrushes.Black, new XRect(36, y, 520, 20), XStringFormats.TopLeft);
        y += 24;
        foreach (var line in Wrap(banner, 78))
        {
            gfx.DrawString(line, font, XBrushes.Black, new XRect(36, y, 520, 15), XStringFormats.TopLeft);
            y += 15;
        }
        y += 10;
        foreach (var row in rows)
        {
            var notes = Wrap(row.Note, 78).ToList();
            if (notes.Count == 0)
                notes.Add("");
            if (y > 760)
                NewPage();
            gfx.DrawString(row.Label, bold, XBrushes.Black, new XRect(36, y, 340, 16), XStringFormats.TopLeft);
            gfx.DrawString(row.Value, font, XBrushes.Black, new XRect(380, y, 176, 16), XStringFormats.TopRight);
            y += 16;
            foreach (var line in notes)
            {
                if (y > 790)
                    NewPage();
                gfx.DrawString(line, font, XBrushes.Black, new XRect(36, y, 520, 15), XStringFormats.TopLeft);
                y += 15;
            }
            y += 8;
        }
        gfx.Dispose();
        document.Save(path);
    }

    private static IEnumerable<string> Wrap(string text, int width)
    {
        var words = text.Split(' ');
        var line = "";
        foreach (var word in words)
        {
            var next = line.Length == 0 ? word : line + " " + word;
            if (next.Length > width && line.Length > 0)
            {
                yield return line;
                line = word;
            }
            else
                line = next;
        }
        if (line.Length > 0)
            yield return line;
    }

    private static string Trim(string value, int max) => value.Length <= max ? value : value[..max];

    private sealed class NotoResolver : IFontResolver
    {
        private static readonly byte[] Bytes = Load();

        public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic) => new("NotoSans");

        public byte[]? GetFont(string faceName) => Bytes;

        private static byte[] Load()
        {
            var name = typeof(NotoResolver).Assembly.GetManifestResourceNames().First(x => x.EndsWith("NotoSans-Regular.ttf", StringComparison.OrdinalIgnoreCase));
            using var stream = typeof(NotoResolver).Assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException("Yazı tipi bulunamadı.");
            using var memory = new MemoryStream();
            stream.CopyTo(memory);
            return memory.ToArray();
        }
    }
}
