using System.Windows;
using TimeTracker.Core.Services;

namespace TimeTracker.App.Services;

/// <summary>
/// Swaps the active color dictionary at runtime. The palette dictionary is always
/// kept at index 0 of the application's merged dictionaries; control styles bind to
/// it via DynamicResource so a swap re-themes the whole app instantly.
/// </summary>
public sealed class ThemeManager(AppSettingsService settings)
{
    private ResourceDictionary? _current;

    public AppTheme CurrentTheme { get; private set; }

    public void ApplyFromSettings() => Apply(settings.Theme);

    public void Apply(AppTheme theme)
    {
        var effective = theme == AppTheme.System ? DetectSystemTheme() : theme;
        CurrentTheme = theme;

        // TIMETRACKER_PALETTE env var overrides the saved palette (used for previews).
        var palette = Environment.GetEnvironmentVariable("TIMETRACKER_PALETTE") is { Length: > 0 } p
            ? p
            : settings.Palette;

        var uri = new Uri(
            effective == AppTheme.Light
                ? "pack://application:,,,/Themes/Light.xaml"
                : $"pack://application:,,,/Themes/Palettes/{palette}.xaml");

        var dict = new ResourceDictionary { Source = uri };
        var merged = Application.Current.Resources.MergedDictionaries;

        if (_current is not null && merged.Contains(_current))
            merged.Remove(_current);

        merged.Insert(0, dict);
        _current = dict;
    }

    public void Toggle()
    {
        var next = CurrentTheme == AppTheme.Light ? AppTheme.Dark : AppTheme.Light;
        settings.Theme = next;
        Apply(next);
    }

    public string CurrentPalette => settings.Palette;

    public void SetPalette(string name)
    {
        settings.Palette = name;
        Apply(CurrentTheme);
    }

    private static AppTheme DetectSystemTheme()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var value = key?.GetValue("AppsUseLightTheme");
            if (value is int i) return i == 0 ? AppTheme.Dark : AppTheme.Light;
        }
        catch { /* fall through */ }
        return AppTheme.Dark;
    }
}
