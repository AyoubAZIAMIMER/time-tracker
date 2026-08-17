using System.ComponentModel;
using System.Windows;
using TimeTracker.App.Services;
using TimeTracker.App.ViewModels;
using TimeTracker.Core.Services;

namespace TimeTracker.App;

public partial class MainWindow : Window
{
    private readonly AppSettingsService _settings;
    private readonly ShellViewModel _shell;
    private readonly TimerService _timer;
    private bool _exiting;
    private bool _trayHintShown;

    public MainWindow(ShellViewModel shell, AppSettingsService settings,
        NotificationService notifications, ReminderService reminders, TimerService timer)
    {
        InitializeComponent();
        _shell = shell;
        _settings = settings;
        _timer = timer;
        DataContext = shell;

        notifications.Tray = Tray;
        reminders.Start();
        StateChanged += OnStateChanged;
    }

    private void OnMinimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnMaximizeRestore(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void OnClose(object sender, RoutedEventArgs e) => Close();

    protected override void OnClosing(CancelEventArgs e)
    {
        // Close-to-tray unless the user explicitly quit from the tray menu.
        if (!_exiting && _settings.MinimizeToTray)
        {
            e.Cancel = true;
            Hide();
            if (!_trayHintShown)
            {
                _trayHintShown = true;
                Tray.ShowNotification(title: "Still running",
                    message: "TimeTracker is in the system tray. Right-click its icon to quit.");
            }
        }
        base.OnClosing(e);
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        RootBorder.Padding = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
        MaxBtn.Content = WindowState == WindowState.Maximized ? Icons.Restore : Icons.Maximize;
    }

    // --- Tray actions ----------------------------------------------------
    private void RestoreFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
        Topmost = true;
        Topmost = false;
    }

    private void OnTrayOpen(object sender, RoutedEventArgs e) => RestoreFromTray();

    private void OnTrayOpenClick(object sender, RoutedEventArgs e) => RestoreFromTray();

    private void OnTrayStartTimer(object sender, RoutedEventArgs e)
    {
        RestoreFromTray();
        _shell.CurrentPage = _shell.PageOf<TimerViewModel>();
        if (!_timer.IsActive) _timer.Start();
    }

    private void OnTrayQuit(object sender, RoutedEventArgs e)
    {
        _exiting = true;
        Application.Current.Shutdown();
    }
}
