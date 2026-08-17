using System.Globalization;
using TimeTracker.Core.Data;
using TimeTracker.Core.Models;

namespace TimeTracker.Core.Services;

public sealed class StatisticsService(ISessionRepository sessions)
{
    public Statistics Compute(DateOnly? asOf = null)
    {
        var today = asOf ?? DateHelpers.Today;
        var all = sessions.GetAll();

        if (all.Count == 0)
            return new Statistics();

        var durations = all.Select(s => s.Duration.TotalMinutes).ToList();
        var longest = all.OrderByDescending(s => s.Duration).First();

        // Minutes per work day.
        var byDay = all.GroupBy(s => s.WorkDate)
            .ToDictionary(g => g.Key, g => (int)Math.Round(g.Sum(x => x.Duration.TotalMinutes)));

        // Most productive weekday (by total minutes across history).
        var byWeekday = all.GroupBy(s => s.WorkDate.DayOfWeek)
            .Select(g => (Day: g.Key, Minutes: (int)Math.Round(g.Sum(x => x.Duration.TotalMinutes))))
            .OrderByDescending(x => x.Minutes)
            .First();

        var workedDays = byDay.Where(kv => kv.Value > 0).Select(kv => kv.Key).ToHashSet();

        return new Statistics
        {
            TotalSessions = all.Count,
            TotalMinutesAllTime = (int)Math.Round(durations.Sum()),
            AverageSessionMinutes = (int)Math.Round(durations.Average()),
            LongestSessionMinutes = (int)Math.Round(longest.Duration.TotalMinutes),
            LongestSessionDate = longest.WorkDate,
            MostProductiveWeekday = byWeekday.Day,
            MostProductiveWeekdayMinutes = byWeekday.Minutes,
            CurrentStreakDays = CurrentStreak(workedDays, today),
            LongestStreakDays = LongestStreak(workedDays),
            WeeklyTrend = WeeklyTrend(byDay, today, weeks: 8),
            MonthlyTrend = MonthlyTrend(byDay, today, months: 6),
        };
    }

    private static int CurrentStreak(HashSet<DateOnly> workedDays, DateOnly today)
    {
        if (workedDays.Count == 0) return 0;

        // Anchor on today if worked, otherwise yesterday (a not-yet-worked today
        // should not zero out a streak that was alive yesterday).
        var cursor = workedDays.Contains(today) ? today : today.AddDays(-1);
        if (!workedDays.Contains(cursor)) return 0;

        int streak = 0;
        while (workedDays.Contains(cursor))
        {
            streak++;
            cursor = cursor.AddDays(-1);
        }
        return streak;
    }

    private static int LongestStreak(HashSet<DateOnly> workedDays)
    {
        if (workedDays.Count == 0) return 0;
        var ordered = workedDays.OrderBy(d => d).ToList();

        int longest = 1, current = 1;
        for (int i = 1; i < ordered.Count; i++)
        {
            if (ordered[i].DayNumber == ordered[i - 1].DayNumber + 1)
                current++;
            else
                current = 1;
            longest = Math.Max(longest, current);
        }
        return longest;
    }

    private static List<TrendPoint> WeeklyTrend(Dictionary<DateOnly, int> byDay, DateOnly today, int weeks)
    {
        var points = new List<TrendPoint>(weeks);
        var thisWeekStart = DateHelpers.StartOfWeek(today);
        for (int i = weeks - 1; i >= 0; i--)
        {
            var start = thisWeekStart.AddDays(-7 * i);
            int minutes = 0;
            for (int d = 0; d < 7; d++)
                minutes += byDay.GetValueOrDefault(start.AddDays(d), 0);
            points.Add(new TrendPoint(start.ToString("dd MMM", CultureInfo.CurrentCulture), minutes, start));
        }
        return points;
    }

    private static List<TrendPoint> MonthlyTrend(Dictionary<DateOnly, int> byDay, DateOnly today, int months)
    {
        var points = new List<TrendPoint>(months);
        for (int i = months - 1; i >= 0; i--)
        {
            var anchor = today.AddMonths(-i);
            var start = DateHelpers.StartOfMonth(anchor);
            var end = DateHelpers.EndOfMonth(anchor);
            int minutes = byDay.Where(kv => kv.Key >= start && kv.Key <= end).Sum(kv => kv.Value);
            points.Add(new TrendPoint(start.ToString("MMM yy", CultureInfo.CurrentCulture), minutes, start));
        }
        return points;
    }
}
