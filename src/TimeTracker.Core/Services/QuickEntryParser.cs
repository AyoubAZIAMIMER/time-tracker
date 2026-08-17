using System.Globalization;
using System.Text.RegularExpressions;
using TimeTracker.Core.Models;

namespace TimeTracker.Core.Services;

public readonly record struct QuickEntryResult(bool Success, WorkSession? Session, string? Error)
{
    public static QuickEntryResult Ok(WorkSession s) => new(true, s, null);
    public static QuickEntryResult Fail(string error) => new(false, null, error);
}

/// <summary>
/// Parses a one-line quick entry such as "18:04-18:37 South Korea DL" into a session.
/// Accepts ':' or '.' time separators, an optional dash/"to" between times, and
/// free-text notes after the times. Times that wrap past midnight are normalized.
/// </summary>
public static partial class QuickEntryParser
{
    [GeneratedRegex(@"^\s*(?<h1>\d{1,2})[:.](?<m1>\d{2})\s*(?:-|–|—|to|\s)\s*(?<h2>\d{1,2})[:.](?<m2>\d{2})\s*(?<notes>.*)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex EntryRegex();

    public static QuickEntryResult Parse(string input, DateOnly date)
    {
        if (string.IsNullOrWhiteSpace(input))
            return QuickEntryResult.Fail("Type a time range, e.g. 18:04-18:37");

        var m = EntryRegex().Match(input.Trim());
        if (!m.Success)
            return QuickEntryResult.Fail("Use HH:mm-HH:mm, e.g. 9:15-10:45 notes");

        if (!TryTime(m, "h1", "m1", out var start))
            return QuickEntryResult.Fail("Start time is out of range");
        if (!TryTime(m, "h2", "m2", out var end))
            return QuickEntryResult.Fail("End time is out of range");

        var notes = m.Groups["notes"].Value.Trim();
        var session = WorkSession.FromClockTimes(date, start, end, 0, notes);

        if (session.Duration == TimeSpan.Zero)
            return QuickEntryResult.Fail("Session has zero length");

        return QuickEntryResult.Ok(session);
    }

    private static bool TryTime(Match m, string hg, string mg, out TimeOnly time)
    {
        time = default;
        int h = int.Parse(m.Groups[hg].Value, CultureInfo.InvariantCulture);
        int min = int.Parse(m.Groups[mg].Value, CultureInfo.InvariantCulture);
        if (h > 23 || min > 59) return false;
        time = new TimeOnly(h, min);
        return true;
    }
}
