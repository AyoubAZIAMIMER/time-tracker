namespace TimeTracker.Core.Models;

/// <summary>The headline numbers for the dashboard.</summary>
public sealed record DashboardSummary
{
    public int TodayMinutes { get; init; }
    public int WeekMinutes { get; init; }
    public int MonthMinutes { get; init; }

    public int GoalHours { get; init; }
    public int GoalMinutes => GoalHours * 60;

    /// <summary>0.0 – 1.0, clamped.</summary>
    public double Progress => GoalMinutes == 0 ? 0 : Math.Clamp((double)MonthMinutes / GoalMinutes, 0, 1);

    public int RemainingMinutes => Math.Max(0, GoalMinutes - MonthMinutes);
    public int DaysRemainingInMonth { get; init; }

    /// <summary>Average minutes/day still needed across the remaining days of the month.</summary>
    public int AvgMinutesPerDayNeeded =>
        DaysRemainingInMonth <= 0 ? RemainingMinutes : (int)Math.Ceiling((double)RemainingMinutes / DaysRemainingInMonth);

    public bool GoalReached => MonthMinutes >= GoalMinutes && GoalMinutes > 0;
}

/// <summary>Aggregated view of a single day (used by the calendar).</summary>
public sealed record DaySummary
{
    public required DateOnly Date { get; init; }
    public int TotalMinutes { get; init; }
    public int SessionCount { get; init; }
    public IReadOnlyList<string> Notes { get; init; } = [];
}

/// <summary>One row of the weekly-target grid.</summary>
public sealed record WeeklyTargetRow
{
    public required DateOnly Date { get; init; }
    public DayOfWeek DayOfWeek => Date.DayOfWeek;
    public int TargetMinutes { get; init; }
    public int WorkedMinutes { get; init; }
    public bool Met => TargetMinutes > 0 && WorkedMinutes >= TargetMinutes;
    public double Progress => TargetMinutes == 0
        ? (WorkedMinutes > 0 ? 1 : 0)
        : Math.Clamp((double)WorkedMinutes / TargetMinutes, 0, 1);
}

/// <summary>A single point on a trend chart.</summary>
public sealed record TrendPoint(string Label, int Minutes, DateOnly Date);

/// <summary>The statistics panel.</summary>
public sealed record Statistics
{
    public int TotalSessions { get; init; }
    public int AverageSessionMinutes { get; init; }
    public int LongestSessionMinutes { get; init; }
    public DateOnly? LongestSessionDate { get; init; }
    public DayOfWeek? MostProductiveWeekday { get; init; }
    public int MostProductiveWeekdayMinutes { get; init; }
    public int CurrentStreakDays { get; init; }
    public int LongestStreakDays { get; init; }
    public int TotalMinutesAllTime { get; init; }
    public IReadOnlyList<TrendPoint> WeeklyTrend { get; init; } = [];
    public IReadOnlyList<TrendPoint> MonthlyTrend { get; init; } = [];
}
