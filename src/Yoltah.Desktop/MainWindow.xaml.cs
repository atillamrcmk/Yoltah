using System.Windows;
using System.Windows.Controls;
using Yoltah.Desktop.ViewModels;

namespace Yoltah.Desktop;

public partial class MainWindow : Window
{
    public MainWindow(ShellModel model)
    {
        InitializeComponent();
        DataContext = model;
    }

    private void SecretChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is ShellModel model)
            model.Password = ((PasswordBox)sender).Password;
    }
}
