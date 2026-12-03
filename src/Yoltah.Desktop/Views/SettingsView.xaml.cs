using System.Windows;
using System.Windows.Controls;
using Yoltah.Desktop.ViewModels;

namespace Yoltah.Desktop.Views;

public partial class SettingsView : UserControl
{
    public SettingsView() => InitializeComponent();

    private void UserSecretChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsModel model)
            model.UserPassword = ((PasswordBox)sender).Password;
    }

    private void BackupSecretChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsModel model)
            model.BackupPassword = ((PasswordBox)sender).Password;
    }
}
