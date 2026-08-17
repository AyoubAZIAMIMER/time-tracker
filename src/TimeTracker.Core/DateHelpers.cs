namespace TimeTracker.Core;

/// <summary>Week/month boundary helpers. The app treats Monday as the first day of the week.</summary>
public static class DateHelpers
{
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    public static DateOnly StartOfWeek(DateOnly date)
    {
        // Monday = 0 ... Sunday = 6
        int offset = ((int)date.DayOfWeek + 6) % 7;
        return date.AddDays(-offset);
    }

    public static DateOnly EndOfWeek(DateOnly date) => StartOfWeek(date).AddDays(6);

    public static DateOnly StartOfMonth(DateOnly date) => new(date.Year, date.Month, 1);

    public static DateOnly EndOfMonth(DateOnly date) =>
        new(date.Year, date.Month, DateTime.DaysInMonth(date.Year, date.Month));

    /// <summary>Formats a duration compactly: "1h 40m", "45m", "2h", "0m".</summary>
    public static string Humanize(TimeSpan span)
    {
        int totalMinutes = (int)Math.Round(span.TotalMinutes);
        int h = totalMinutes / 60;
        int m = totalMinutes % 60;
        if (h > 0 && m > 0) return $"{h}h {m}m";
        if (h > 0) return $"{h}h";
        return $"{m}m";
    }

    public static string Humanize(int minutes) => Humanize(TimeSpan.FromMinutes(minutes));
}
