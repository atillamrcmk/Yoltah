using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Markup;
using Yoltah.Infrastructure;

namespace Yoltah.Desktop;

public partial class App : System.Windows.Application
{
    public static YoltahApp Backend { get; private set; } = null!;
    private static Mutex? _singleDatabase;

    protected override async void OnStartup(StartupEventArgs e)
    {
        StartupLog.Enabled = e.Args.Contains("--olcum");
        StartupLog.Mark("OnStartup");
        base.OnStartup(e);
        StartupLog.Mark("kaynak sözlükleri yüklü");
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(XmlLanguage.GetLanguage("tr-TR")));
        DispatcherUnhandledException += (_, args) =>
        {
            Backend?.NoteFault(args.Exception.GetType().Name);
            MessageBox.Show(args.Exception is Yoltah.Domain.YoltahException known ? known.Message : "Beklenmeyen hata oluştu. İşlem geri alındıysa kayıt yarım kalmamıştır.", "YOLTAH", MessageBoxButton.OK, MessageBoxImage.Warning);
            args.Handled = true;
        };
        StartupLog.Mark("bağımlılık kabı yok, doğrudan kurulum");
        var dataArg = Array.IndexOf(e.Args, "--veri");
        Backend = dataArg >= 0 && dataArg + 1 < e.Args.Length ? new YoltahApp(e.Args[dataArg + 1]) : YoltahApp.CreateDefault();
#if DEBUG
        if (dataArg < 0 && e.Args.Contains("--gelistirme"))
        {
            DevLogin.Enabled = true;
            Backend = new YoltahApp(DevLogin.DataDirectory);
        }
#endif
        StartupLog.Mark("uygulama nesnesi");
        var mutexName = "Local\\YOLTAH-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Backend.DatabasePath.ToUpperInvariant())));
        _singleDatabase = new Mutex(true, mutexName, out var first);
        if (!first)
        {
            MessageBox.Show("Bu veri tabanı başka bir YOLTAH penceresinde açık. İkinci pencere açılmadı.", "YOLTAH", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }
        var boot = await Backend.InitializeAsync(CancellationToken.None);
        StartupLog.Mark("veri tabanı hazır");
        if (!boot.Ok)
        {
            MessageBox.Show(boot.Error ?? "Uygulama açılamadı.", "YOLTAH", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
            return;
        }
        if (e.Args.Contains("--bag"))
        {
            Directory.CreateDirectory(Backend.DataDirectory);
            Trace.AutoFlush = true;
            PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Warning;
            PresentationTraceSources.DataBindingSource.Listeners.Add(new TextWriterTraceListener(Path.Combine(Backend.DataDirectory, "binding.txt")));
        }
        StartupLog.Mark("pencere oluşturuluyor");
        var window = new MainWindow(new ViewModels.ShellModel(Backend, boot.NeedsSetup));
        StartupLog.Mark("pencere oluştu");
        window.ContentRendered += (_, _) =>
        {
            StartupLog.Mark("ilk çizim");
            StartupLog.Write(Backend.DataDirectory);
        };
        MainWindow = window;
        window.Show();
        StartupLog.Mark("Show çağrıldı");
    }
}
