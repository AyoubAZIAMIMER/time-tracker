using TimeTracker.Core;
using TimeTracker.Core.Models;

namespace TimeTracker.App.ViewModels;

/// <summary>Display wrapper for a single session row.</summary>
public sealed class SessionRow(WorkSession model)
{
    public WorkSession Model { get; } = model;
    public long Id => Model.Id;
    public string DateText => Model.WorkDate.ToString("ddd, dd MMM yyyy");
    public string TimeRange => $"{Model.Start:HH:mm} – {Model.End:HH:mm}";
    public string DurationText => DateHelpers.Humanize(Model.Duration);
    public string? Notes => Model.Notes;
    public bool HasNotes => !string.IsNullOrWhiteSpace(Model.Notes);
    public string? BreakText => Model.BreakMinutes > 0 ? $"break {Model.BreakMinutes}m" : null;
}

/// <summary>Display wrapper for one weekday in the weekly-target grid.</summary>
public sealed class WeekdayRow(WeeklyTargetRow row, bool isToday)
{
    public WeeklyTargetRow Source { get; } = row;
    public bool IsToday { get; } = isToday;
    public string DayName => Source.Date.ToString("dddd");
    public string ShortDay => Source.Date.ToString("ddd");
    public int WorkedMinutes => Source.WorkedMinutes;
    public string WorkedText => DateHelpers.Humanize(Source.WorkedMinutes);
    public string TargetText => Source.TargetMinutes > 0 ? DateHelpers.Humanize(Source.TargetMinutes) : "—";
    public string ProgressLabel => $"{WorkedText} / {TargetText}";
    public double Progress => Source.Progress;
    public bool Met => Source.Met;
}
