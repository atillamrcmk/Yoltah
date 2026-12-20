#if DEBUG
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Yoltah.Desktop.ViewModels;

namespace Yoltah.Desktop;

/// <summary>
/// Yalnız Debug derlemesinde ve --gelistirme ile açılır. Ayrı veri klasörü kullanır;
/// asıl veri tabanında bilinen parolalı hesap oluşmaz.
/// </summary>
internal static class DevLogin
{
    private const string Username = "gelistirici";
    private const string Password = "YerelDeneme2026";

    public static bool Enabled { get; set; }

    public static string DataDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YOLTAH-Gelistirme");

    public static void Attach(Panel panel, PasswordBox secret, ShellModel model)
    {
        if (!Enabled)
            return;
        var button = new Button
        {
            Content = "Geliştirici girişi",
            Style = (Style)panel.FindResource("QuietButton"),
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 8, 0, 0)
        };
        System.Windows.Automation.AutomationProperties.SetAutomationId(button, "GelistiriciGirisi");
        button.Click += (_, _) =>
        {
            if (model.SetupMode)
            {
                model.Institution = "Geliştirme Kurumu";
                model.DisplayName = "Geliştirici";
            }
            model.Username = Username;
            secret.Password = Password;
            if (model.EnterCommand.CanExecute(null))
                model.EnterCommand.Execute(null);
        };
        panel.Children.Add(button);
    }
}
#endif
