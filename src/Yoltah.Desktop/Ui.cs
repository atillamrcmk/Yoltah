using System.Globalization;
using System.Windows;
using Yoltah.Domain;
using Yoltah.Infrastructure;

namespace Yoltah.Desktop;

public static class Ui
{
    public static long Kurus(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return 0;
        var valueText = text.Trim();
        if (!decimal.TryParse(valueText, NumberStyles.Number, MoneyPolicy.Tr, out var value)
            && !decimal.TryParse(valueText, NumberStyles.Number, CultureInfo.InvariantCulture, out value))
            throw new YoltahException("YLT-GIRIS", "Tutar okunamadı.");
        if (value < 0)
            throw new YoltahException("YLT-GIRIS", "Negatif tutar girilemez.");
        return MoneyPolicy.ToKurus(value);
    }

    public static DateTime At(DateTime? day, string? clock, int fallbackHour)
    {
        var date = (day ?? DateTime.Today).Date;
        if (!TimeOnly.TryParse(clock, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)
            && !TimeOnly.TryParse(clock, MoneyPolicy.Tr, DateTimeStyles.None, out time))
            time = new TimeOnly(fallbackHour, 0);
        return date.Add(time.ToTimeSpan());
    }

    public static string Settled(long? finalAmount, long? preview)
    {
        if (finalAmount is long value)
            return MoneyPolicy.Format(value);
        if (preview is > 0)
            return "Önizleme " + MoneyPolicy.Format(preview);
        return "Kesin tutar yok";
    }

    public static void Fail(YoltahApp app, Exception ex)
    {
        if (ex is YoltahException known)
        {
            MessageBox.Show(known.Message, "YOLTAH", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        app.NoteFault(ex.GetType().Name);
        MessageBox.Show("İşlem tamamlanamadı. Ayrıntı günlüğe kod olarak yazıldı.", "YOLTAH", MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}

public sealed class BoolVis : System.Windows.Data.IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var on = value is true;
        if (Invert)
            on = !on;
        return on ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is Visibility.Visible;
}
