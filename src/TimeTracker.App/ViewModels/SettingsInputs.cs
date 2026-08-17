using CommunityToolkit.Mvvm.ComponentModel;

namespace TimeTracker.App.ViewModels;

/// <summary>A day-of-week on/off toggle (used for gym days).</summary>
public sealed partial class DayToggle : ObservableObject
{
    public required DayOfWeek Day { get; init; }
    public string Name => Day.ToString();
    public Action? Changed { get; set; }

    [ObservableProperty] private bool _isOn;
    partial void OnIsOnChanged(bool value) => Changed?.Invoke();
}

/// <summary>Editable per-weekday target, expressed in hours.</summary>
public sealed partial class WeekTargetInput : ObservableObject
{
    public required DayOfWeek Day { get; init; }
    public string Name => Day.ToString();
    public Action? Changed { get; set; }

    [ObservableProperty] private double _hours;
    partial void OnHoursChanged(double value) => Changed?.Invoke();
}
