using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using TimeTracker.Core;
using TimeTracker.Core.Services;

namespace TimeTracker.App.ViewModels;

public sealed partial class StatisticsViewModel : PageViewModel
{
    private readonly StatisticsService _stats;

    public override string Title => "Statistics";
    public override string Icon => Icons.Chart;

    public StatisticsViewModel(StatisticsService stats, TimeTrackingService tracking)
    {
        _stats = stats;
        tracking.SessionsChanged += (_, _) => Refresh();
    }

    public ObservableCollection<StatBar> WeeklyTrend { get; } = [];
    public ObservableCollection<StatBar> MonthlyTrend { get; } = [];

    [ObservableProperty] private string _totalSessions = "0";
    [ObservableProperty] private string _totalTime = "0m";
    [ObservableProperty] private string _averageSession = "0m";
    [ObservableProperty] private string _longestSession = "0m";
    [ObservableProperty] private string _longestSessionDate = "";
    [ObservableProperty] private string _mostProductiveDay = "—";
    [ObservableProperty] private string _mostProductiveDayValue = "";
    [ObservableProperty] private string _currentStreak = "0 days";
    [ObservableProperty] private string _longestStreak = "0 days";
    [ObservableProperty] private bool _hasData;

    public override void Activate() => Refresh();

    private void Refresh()
    {
        var s = _stats.Compute();
        HasData = s.TotalSessions > 0;

        TotalSessions = s.TotalSessions.ToString();
        TotalTime = DateHelpers.Humanize(s.TotalMinutesAllTime);
        AverageSession = DateHelpers.Humanize(s.AverageSessionMinutes);
        LongestSession = DateHelpers.Humanize(s.LongestSessionMinutes);
        LongestSessionDate = s.LongestSessionDate?.ToString("dd MMM yyyy", CultureInfo.CurrentCulture) ?? "";

        MostProductiveDay = s.MostProductiveWeekday?.ToString() ?? "—";
        MostProductiveDayValue = s.MostProductiveWeekdayMinutes > 0
            ? $"{DateHelpers.Humanize(s.MostProductiveWeekdayMinutes)} total"
            : "";

        CurrentStreak = Plural(s.CurrentStreakDays);
        LongestStreak = Plural(s.LongestStreakDays);

        WeeklyTrend.Clear();
        foreach (var b in StatBar.From(s.WeeklyTrend)) WeeklyTrend.Add(b);
        MonthlyTrend.Clear();
        foreach (var b in StatBar.From(s.MonthlyTrend)) MonthlyTrend.Add(b);
    }

    private static string Plural(int days) => days == 1 ? "1 day" : $"{days} days";
}
