using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using TimeTracker.App.Services;
using TimeTracker.Core;
using TimeTracker.Core.Services;

namespace TimeTracker.App.ViewModels;

public sealed partial class SettingsViewModel : PageViewModel
{
    private readonly AppSettingsService _settings;
    private readonly ThemeManager _theme;
    private readonly ExportService _export;
    private readonly BackupService _backup;
    private readonly TimeTrackingService _tracking;
    private bool _loading;

    public override string Title => "Settings";
    public override string Icon => Icons.Settings;

    public SettingsViewModel(AppSettingsService settings, ThemeManager theme,
        ExportService export, BackupService backup, TimeTrackingService tracking)
    {
        _settings = settings;
        _theme = theme;
        _export = export;
        _backup = backup;
        _tracking = tracking;

        var days = Enumerable.Range(0, 7).Select(i => (DayOfWeek)(((int)DayOfWeek.Monday + i) % 7)).ToArray();
        foreach (var d in days)
        {
            GymDays.Add(new DayToggle { Day = d, Changed = SaveGymDays });
            WeeklyTargets.Add(new WeekTargetInput { Day = d, Changed = SaveWeeklyTargets });
        }
        LoadFromSettings();
    }

    public ObservableCollection<DayToggle> GymDays { get; } = [];
    public ObservableCollection<WeekTargetInput> WeeklyTargets { get; } = [];
    public ObservableCollection<SessionRow> SearchResults { get; } = [];
    public string[] ThemeOptions { get; } = ["Dark", "Light", "System"];
    public string[] PaletteOptions => AppSettingsService.Palettes;

    [ObservableProperty] private int _monthlyGoalHours;
    [ObservableProperty] private string _selectedTheme = "Dark";
    [ObservableProperty] private string _selectedPalette = "Indigo";
    [ObservableProperty] private bool _minimizeToTray;
    [ObservableProperty] private bool _reminderEnabled;
    [ObservableProperty] private string _reminderTime = "19:00";
    [ObservableProperty] private string _statusMessage = "";
    [ObservableProperty] private string _searchText = "";
    [ObservableProperty] private bool _hasSearched;

    private void LoadFromSettings()
    {
        _loading = true;
        MonthlyGoalHours = _settings.MonthlyGoalHours;
        SelectedTheme = _settings.Theme.ToString();
        SelectedPalette = _settings.Palette;
        MinimizeToTray = _settings.MinimizeToTray;
        ReminderEnabled = _settings.ReminderEnabled;
        ReminderTime = _settings.ReminderTime.ToString("HH:mm", CultureInfo.InvariantCulture);

        var gym = _settings.GymDays;
        foreach (var t in GymDays) t.IsOn = gym.Contains(t.Day);
        foreach (var w in WeeklyTargets) w.Hours = Math.Round(_settings.WeeklyTargetFor(w.Day) / 60.0, 2);
        _loading = false;
    }

    // --- Persisted settings ----------------------------------------------
    partial void OnMonthlyGoalHoursChanged(int value)
    {
        if (_loading) return;
        if (value < 1) return;
        _settings.MonthlyGoalHours = value;
        Flash("Monthly goal updated");
    }

    partial void OnSelectedThemeChanged(string value)
    {
        if (_loading) return;
        if (Enum.TryParse<AppTheme>(value, out var t))
        {
            _settings.Theme = t;
            _theme.Apply(t);
        }
    }

    partial void OnMinimizeToTrayChanged(bool value)
    {
        if (_loading) return;
        _settings.MinimizeToTray = value;
    }

    partial void OnReminderEnabledChanged(bool value)
    {
        if (_loading) return;
        _settings.ReminderEnabled = value;
    }

    partial void OnReminderTimeChanged(string value)
    {
        if (_loading) return;
        if (TimeOnly.TryParseExact(value, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t))
            _settings.ReminderTime = t;
    }

    private void SaveGymDays()
    {
        if (_loading) return;
        _settings.GymDays = GymDays.Where(d => d.IsOn).Select(d => d.Day).ToArray();
    }

    private void SaveWeeklyTargets()
    {
        if (_loading) return;
        _settings.WeeklyTargets = WeeklyTargets.ToDictionary(w => w.Day, w => (int)Math.Round(w.Hours * 60));
    }

    // --- Export / backup -------------------------------------------------
    [RelayCommand]
    private void ExportCsv()
    {
        var dlg = new SaveFileDialog
        {
            Filter = "CSV file (*.csv)|*.csv",
            FileName = $"timetracker-{DateTime.Now:yyyyMMdd}.csv",
            InitialDirectory = AppPaths.ExportsDirectory,
        };
        if (dlg.ShowDialog() == true)
        {
            _export.ExportCsv(dlg.FileName);
            Flash($"Exported to {Path.GetFileName(dlg.FileName)}");
        }
    }

    [RelayCommand]
    private void ExportExcel()
    {
        var dlg = new SaveFileDialog
        {
            Filter = "Excel workbook (*.xlsx)|*.xlsx",
            FileName = $"timetracker-{DateTime.Now:yyyyMMdd}.xlsx",
            InitialDirectory = AppPaths.ExportsDirectory,
        };
        if (dlg.ShowDialog() == true)
        {
            _export.ExportExcel(dlg.FileName);
            Flash($"Exported to {Path.GetFileName(dlg.FileName)}");
        }
    }

    [RelayCommand]
    private void BackupNow()
    {
        var path = _backup.CreateBackup();
        Flash($"Backup saved: {Path.GetFileName(path)}");
    }

    [RelayCommand]
    private void OpenDataFolder() =>
        Process.Start(new ProcessStartInfo { FileName = AppPaths.DataDirectory, UseShellExecute = true });

    // --- Search ----------------------------------------------------------
    [RelayCommand]
    private void Search()
    {
        HasSearched = true;
        SearchResults.Clear();
        foreach (var s in _tracking.Search(SearchText))
            SearchResults.Add(new SessionRow(s));
    }

    [RelayCommand]
    private void SetTheme(string themeName) => SelectedTheme = themeName;

    [RelayCommand]
    private void SetPalette(string paletteName)
    {
        SelectedPalette = paletteName;
        _theme.SetPalette(paletteName);
    }

    private void Flash(string message) => StatusMessage = message;
}
