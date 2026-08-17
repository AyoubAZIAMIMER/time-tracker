using CommunityToolkit.Mvvm.ComponentModel;
using TimeTracker.Core;

namespace TimeTracker.App.ViewModels;

/// <summary>One cell in the month grid.</summary>
public sealed partial class CalendarDay : ObservableObject
{
    public required DateOnly Date { get; init; }
    public required bool InMonth { get; init; }
    public int TotalMinutes { get; init; }
    public int SessionCount { get; init; }
    public bool HasNotes { get; init; }

    [ObservableProperty] private bool _isSelected;

    public bool IsToday => Date == DateHelpers.Today;
    public string DayNumber => Date.Day.ToString();
    public bool HasWork => TotalMinutes > 0;
    public string HoursText => DateHelpers.Humanize(TotalMinutes);
    public string SessionCountText => SessionCount == 1 ? "1 session" : $"{SessionCount} sessions";
}
