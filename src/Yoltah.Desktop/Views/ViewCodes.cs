using System.Windows;
using System.Windows.Controls;

namespace Yoltah.Desktop.Views;

public partial class OverviewView : UserControl { public OverviewView() => InitializeComponent(); }
public partial class PersonnelView : UserControl { public PersonnelView() => InitializeComponent(); }
public partial class TemporaryView : UserControl
{
    public TemporaryView()
    {
        InitializeComponent();
        SizeChanged += (_, _) => Place(FormPanel, ResultPanel);
    }

    private void Place(FrameworkElement form, FrameworkElement result)
    {
        var narrow = ActualWidth < 900;
        WorkGrid.ColumnDefinitions[1].Width = narrow ? new GridLength(0) : new GridLength(300);
        result.MaxHeight = narrow ? 280 : double.PositiveInfinity;
        Grid.SetColumn(result, narrow ? 0 : 1);
        Grid.SetRow(result, narrow ? 1 : 0);
        Grid.SetColumnSpan(form, narrow ? 2 : 1);
        Grid.SetColumn(form, 0);
        Grid.SetRow(form, 0);
    }
}
public partial class PermanentView : UserControl
{
    public PermanentView()
    {
        InitializeComponent();
        SizeChanged += (_, _) =>
        {
            var narrow = ActualWidth < 900;
            WorkGrid.ColumnDefinitions[1].Width = narrow ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
            ResultPanel.MaxHeight = narrow ? 320 : double.PositiveInfinity;
            Grid.SetColumn(ResultPanel, narrow ? 0 : 1);
            Grid.SetRow(ResultPanel, narrow ? 1 : 0);
            Grid.SetColumnSpan(FormPanel, narrow ? 2 : 1);
            Grid.SetColumn(FormPanel, 0);
            Grid.SetRow(FormPanel, 0);
        };
    }
}
public partial class EscortView : UserControl { public EscortView() => InitializeComponent(); }
public partial class HistoryView : UserControl { public HistoryView() => InitializeComponent(); }
public partial class CollectiveTravelView : UserControl { public CollectiveTravelView() => InitializeComponent(); }
public partial class AdvanceView : UserControl { public AdvanceView() => InitializeComponent(); }
public partial class ReportView : UserControl { public ReportView() => InitializeComponent(); }
public partial class LegalView : UserControl { public LegalView() => InitializeComponent(); }
