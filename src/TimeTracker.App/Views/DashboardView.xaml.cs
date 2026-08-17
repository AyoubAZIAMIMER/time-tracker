using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using TimeTracker.Core.Services;

namespace TimeTracker.App.Views;

public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();
        Loaded += (_, _) => QuickBox.Focus();
    }

    private void OnOpenBulkImport(object sender, RoutedEventArgs e)
    {
        var tracking = App.Services.GetRequiredService<TimeTrackingService>();
        var window = new BulkImportWindow(tracking) { Owner = Window.GetWindow(this) };
        window.ShowDialog();
    }

    // Ctrl+N focuses the quick-add box from anywhere on the dashboard.
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.N && Keyboard.Modifiers == ModifierKeys.Control)
        {
            QuickBox.Focus();
            QuickBox.SelectAll();
            e.Handled = true;
        }
        base.OnPreviewKeyDown(e);
    }
}
