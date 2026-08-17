namespace TimeTracker.Core.Models;

/// <summary>
/// A single focused work session. Times are stored as local <see cref="DateTime"/>.
/// A session may cross midnight (e.g. 23:19 → 00:00); in that case <see cref="End"/>
/// carries the next calendar day, but the session always counts toward the
/// <see cref="WorkDate"/> on which it started.
/// </summary>
public sealed class WorkSession
{
    public long Id { get; set; }

    /// <summary>Local start timestamp.</summary>
    public DateTime Start { get; set; }

    /// <summary>Local end timestamp (already normalized to be &gt;= Start).</summary>
    public DateTime End { get; set; }

    /// <summary>Minutes of break to subtract from the raw span.</summary>
    public int BreakMinutes { get; set; }

    public string? Notes { get; set; }

    /// <summary>When the row was created (used only for auditing).</summary>
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    /// <summary>The calendar day this session is attributed to (the day it started).</summary>
    public DateOnly WorkDate => DateOnly.FromDateTime(Start);

    /// <summary>Net worked duration, breaks removed, never negative.</summary>
    public TimeSpan Duration
    {
        get
        {
            var end = End;
            if (end < Start) end = end.AddDays(1); // safety net for un-normalized rows
            var span = end - Start - TimeSpan.FromMinutes(BreakMinutes);
            return span < TimeSpan.Zero ? TimeSpan.Zero : span;
        }
    }

    /// <summary>
    /// Builds a session from a work date plus two "HH:mm" clock times, normalizing
    /// midnight crossings so a 23:19 → 00:00 entry becomes a real 41-minute span.
    /// </summary>
    public static WorkSession FromClockTimes(DateOnly date, TimeOnly start, TimeOnly end,
        int breakMinutes = 0, string? notes = null)
    {
        var startDt = date.ToDateTime(start);
        var endDt = date.ToDateTime(end);
        if (endDt <= startDt) endDt = endDt.AddDays(1);
        return new WorkSession
        {
            Start = startDt,
            End = endDt,
            BreakMinutes = breakMinutes,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
        };
    }
}
