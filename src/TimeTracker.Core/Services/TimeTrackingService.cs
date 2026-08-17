using TimeTracker.Core.Data;
using TimeTracker.Core.Models;

namespace TimeTracker.Core.Services;

/// <summary>
/// The application's single source of truth for work sessions and the derived
/// totals/summaries the UI shows. Raises <see cref="SessionsChanged"/> after any
/// mutation so every open view can refresh from one place.
/// </summary>
public sealed class TimeTrackingService(ISessionRepository sessions, AppSettingsService settings)
{
    public event EventHandler? SessionsChanged;

    // --- Mutations --------------------------------------------------------
    public WorkSession AddQuickSession(DateOnly date, TimeOnly start, TimeOnly end,
        int breakMinutes = 0, string? notes = null)
    {
        var session = WorkSession.FromClockTimes(date, start, end, breakMinutes, notes);
        sessions.Add(session);
        RaiseChanged();
        return session;
    }

    public void AddSession(WorkSession session)
    {
        sessions.Add(session);
        RaiseChanged();
    }

    public void UpdateSession(WorkSession session)
    {
        sessions.Update(session);
        RaiseChanged();
    }

    public void DeleteSession(long id)
    {
        sessions.Delete(id);
        RaiseChanged();
    }

    /// <summary>
    /// Adds many sessions at once (bulk import). Never deletes existing data; when
    /// <paramref name="skipDuplicates"/> is set, a session whose date + start + end
    /// exactly matches an existing one is skipped. Returns (added, skipped).
    /// </summary>
    public (int Added, int Skipped) ImportSessions(IEnumerable<WorkSession> incoming, bool skipDuplicates = true)
    {
        int added = 0, skipped = 0;
        foreach (var group in incoming.GroupBy(s => s.WorkDate))
        {
            var existing = sessions.GetByWorkDate(group.Key);
            foreach (var s in group)
            {
                if (skipDuplicates && existing.Any(e => e.Start == s.Start && e.End == s.End))
                {
                    skipped++;
                    continue;
                }
                sessions.Add(s);
                added++;
            }
        }
        if (added > 0) RaiseChanged();
        return (added, skipped);
    }

    private void RaiseChanged() => SessionsChanged?.Invoke(this, EventArgs.Empty);

    // --- Queries ----------------------------------------------------------
    public IReadOnlyList<WorkSession> GetSessionsForDay(DateOnly date) => sessions.GetByWorkDate(date);

    public IReadOnlyList<WorkSession> GetSessionsInRange(DateOnly from, DateOnly to) =>
        sessions.GetByWorkDateRange(from, to);

    public IReadOnlyList<WorkSession> Search(string text) =>
        string.IsNullOrWhiteSpace(text) ? [] : sessions.Search(text);

    public int MinutesForDay(DateOnly date) => SumMinutes(sessions.GetByWorkDate(date));

    public int MinutesInRange(DateOnly from, DateOnly to) =>
        SumMinutes(sessions.GetByWorkDateRange(from, to));

    private static int SumMinutes(IEnumerable<WorkSession> items) =>
        (int)Math.Round(items.Sum(s => s.Duration.TotalMinutes));

    // --- Dashboard --------------------------------------------------------
    public DashboardSummary GetDashboardSummary(DateOnly? asOf = null)
    {
        var today = asOf ?? DateHelpers.Today;
        var weekStart = DateHelpers.StartOfWeek(today);
        var monthStart = DateHelpers.StartOfMonth(today);
        var monthEnd = DateHelpers.EndOfMonth(today);

        return new DashboardSummary
        {
            TodayMinutes = MinutesForDay(today),
            WeekMinutes = MinutesInRange(weekStart, DateHelpers.EndOfWeek(today)),
            MonthMinutes = MinutesInRange(monthStart, monthEnd),
            GoalHours = settings.MonthlyGoalHours,
            DaysRemainingInMonth = monthEnd.DayNumber - today.DayNumber + 1,
        };
    }

    // --- Weekly target grid ----------------------------------------------
    public IReadOnlyList<WeeklyTargetRow> GetWeeklyTargetRows(DateOnly anchor)
    {
        var start = DateHelpers.StartOfWeek(anchor);
        var weekSessions = sessions.GetByWorkDateRange(start, start.AddDays(6));
        var byDay = weekSessions.GroupBy(s => s.WorkDate)
            .ToDictionary(g => g.Key, g => SumMinutes(g));

        var rows = new List<WeeklyTargetRow>(7);
        for (int i = 0; i < 7; i++)
        {
            var date = start.AddDays(i);
            rows.Add(new WeeklyTargetRow
            {
                Date = date,
                TargetMinutes = settings.WeeklyTargetFor(date.DayOfWeek),
                WorkedMinutes = byDay.GetValueOrDefault(date, 0),
            });
        }
        return rows;
    }

    // --- Calendar ---------------------------------------------------------
    public IReadOnlyList<DaySummary> GetMonthDaySummaries(int year, int month)
    {
        var from = new DateOnly(year, month, 1);
        var to = new DateOnly(year, month, DateTime.DaysInMonth(year, month));
        var monthSessions = sessions.GetByWorkDateRange(from, to);

        return monthSessions
            .GroupBy(s => s.WorkDate)
            .Select(g => new DaySummary
            {
                Date = g.Key,
                TotalMinutes = SumMinutes(g),
                SessionCount = g.Count(),
                Notes = g.Where(s => !string.IsNullOrWhiteSpace(s.Notes))
                         .Select(s => s.Notes!)
                         .ToList(),
            })
            .ToList();
    }

    public DaySummary GetDaySummary(DateOnly date)
    {
        var day = sessions.GetByWorkDate(date);
        return new DaySummary
        {
            Date = date,
            TotalMinutes = SumMinutes(day),
            SessionCount = day.Count,
            Notes = day.Where(s => !string.IsNullOrWhiteSpace(s.Notes)).Select(s => s.Notes!).ToList(),
        };
    }
}
