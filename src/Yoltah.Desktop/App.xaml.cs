using System.Windows;
using System.Windows.Markup;
using Yoltah.Infrastructure;

namespace Yoltah.Desktop;

public partial class App : System.Windows.Application
{
    public static YoltahApp Backend { get; private set; } = null!;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(XmlLanguage.GetLanguage("tr-TR")));
        DispatcherUnhandledException += (_, args) =>
        {
            Backend?.NoteFault(args.Exception.GetType().Name);
            MessageBox.Show(args.Exception is Yoltah.Domain.YoltahException known ? known.Message : "Beklenmeyen hata oluştu. İşlem geri alındıysa kayıt yarım kalmamıştır.", "YOLTAH", MessageBoxButton.OK, MessageBoxImage.Warning);
            args.Handled = true;
        };
        Backend = YoltahApp.CreateDefault();
        var boot = await Backend.InitializeAsync(CancellationToken.None);
        if (!boot.Ok)
        {
            MessageBox.Show(boot.Error ?? "Uygulama açılamadı.", "YOLTAH", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
            return;
        }
        var window = new MainWindow(new ViewModels.ShellModel(Backend, boot.NeedsSetup));
        MainWindow = window;
        window.Show();
    }
}
