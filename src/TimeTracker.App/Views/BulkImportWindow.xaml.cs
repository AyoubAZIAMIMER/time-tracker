using System.Windows;
using TimeTracker.App.ViewModels;
using TimeTracker.Core.Services;

namespace TimeTracker.App.Views;

public partial class BulkImportWindow : Window
{
    public BulkImportWindow(TimeTrackingService tracking)
    {
        InitializeComponent();
        DataContext = new BulkImportViewModel(tracking);
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();
}
