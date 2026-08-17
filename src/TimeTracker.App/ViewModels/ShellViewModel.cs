using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TimeTracker.App.Services;

namespace TimeTracker.App.ViewModels;

/// <summary>Root VM: owns the page list, the active page, and global chrome commands.</summary>
public sealed partial class ShellViewModel : ObservableObject
{
    private readonly ThemeManager _theme;

    public ObservableCollection<PageViewModel> Pages { get; }

    [ObservableProperty]
    private PageViewModel _currentPage;

    public ShellViewModel(
        DashboardViewModel dashboard,
        TimerViewModel timer,
        CalendarViewModel calendar,
        StatisticsViewModel statistics,
        SettingsViewModel settings,
        ThemeManager theme)
    {
        _theme = theme;
        Pages = [dashboard, timer, calendar, statistics, settings];
        _currentPage = dashboard;
        _currentPage.Activate();
    }

    partial void OnCurrentPageChanged(PageViewModel value) => value.Activate();

    [RelayCommand]
    private void Navigate(PageViewModel page)
    {
        if (page is not null) CurrentPage = page;
    }

    [RelayCommand]
    private void NavigateByIndex(string indexText)
    {
        if (int.TryParse(indexText, out var i) && i >= 1 && i <= Pages.Count)
            CurrentPage = Pages[i - 1];
    }

    [RelayCommand]
    private void ToggleTheme() => _theme.Toggle();

    public T PageOf<T>() where T : PageViewModel => Pages.OfType<T>().First();
}
