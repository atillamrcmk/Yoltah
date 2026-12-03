using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Yoltah.Application;
using Yoltah.Infrastructure;

namespace Yoltah.Desktop.ViewModels;

public partial class OverviewModel : ObservableObject, ILoadable
{
    private readonly YoltahApp _app;
    private readonly Action<string> _open;

    public OverviewModel(YoltahApp app, Action<string> open)
    {
        _app = app;
        _open = open;
    }

    [ObservableProperty] private string _month = "—";
    [ObservableProperty] private string _completed = "0";
    [ObservableProperty] private string _pending = "0";
    [ObservableProperty] private string _advances = "0";
    [ObservableProperty] private string _missing = "0";
    [ObservableProperty] private bool _hasRecent;
    public ObservableCollection<string> Recent { get; } = [];

    public async Task LoadAsync()
    {
        var data = await _app.OverviewAsync(CancellationToken.None);
        Month = data.MonthTotal;
        Completed = data.Completed.ToString();
        Pending = data.Pending.ToString();
        Advances = data.OpenAdvances.ToString();
        Missing = data.MissingDocuments.ToString();
        Recent.Clear();
        foreach (var line in data.Recent)
            Recent.Add(line);
        HasRecent = Recent.Count > 0;
    }

    [RelayCommand] private void Go(string key) => _open(key);
}
