using System.IO;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using TimeTracker.App.Services;
using TimeTracker.App.ViewModels;
using TimeTracker.Core;
using TimeTracker.Core.Data;
using TimeTracker.Core.Services;

namespace TimeTracker.App;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, args) =>
        {
            LogCrash(args.Exception);
            args.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) => LogCrash(args.ExceptionObject as Exception);

        AppPaths.EnsureCreated();
        Services = BuildServices();

        // Create schema / run migrations before anything queries.
        Services.GetRequiredService<Database>().Initialize();

        // Apply the saved theme before the first window renders.
        Services.GetRequiredService<ThemeManager>().ApplyFromSettings();

        var window = Services.GetRequiredService<MainWindow>();
        MainWindow = window;
        window.Show();
    }

    private static void LogCrash(Exception? ex)
    {
        try
        {
            AppPaths.EnsureCreated();
            File.AppendAllText(
                Path.Combine(AppPaths.DataDirectory, "crash.log"),
                $"[{DateTime.Now:o}] {ex}\n\n");
        }
        catch { /* nothing we can do */ }
    }

    private static IServiceProvider BuildServices()
    {
        var s = new ServiceCollection();

        // Data
        s.AddSingleton(new Database());
        s.AddSingleton<ISessionRepository, SessionRepository>();
        s.AddSingleton<IChecklistRepository, ChecklistRepository>();
        s.AddSingleton<ISettingsRepository, SettingsRepository>();

        // Core services
        s.AddSingleton<AppSettingsService>();
        s.AddSingleton<TimeTrackingService>();
        s.AddSingleton<StatisticsService>();
        s.AddSingleton<ExportService>();
        s.AddSingleton<BackupService>();
        s.AddSingleton<TimerService>();

        // App services
        s.AddSingleton<ThemeManager>();
        s.AddSingleton<NotificationService>();
        s.AddSingleton<ReminderService>();

        // ViewModels (singletons so page state survives navigation)
        s.AddSingleton<ShellViewModel>();
        s.AddSingleton<DashboardViewModel>();
        s.AddSingleton<TimerViewModel>();
        s.AddSingleton<CalendarViewModel>();
        s.AddSingleton<StatisticsViewModel>();
        s.AddSingleton<SettingsViewModel>();

        // Shell
        s.AddSingleton<MainWindow>();

        return s.BuildServiceProvider();
    }
}
