using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using TimeTracker.Core.Models;

namespace TimeTracker.Core.Services;

public sealed record BulkImportResult(
    IReadOnlyList<WorkSession> Sessions,
    IReadOnlyList<string> Warnings);

/// <summary>
/// Parses a pasted multi-day block like:
///   Mercredi
///   18.04 18.37
///   ...
///   Dimanche
///   19.00 20.49 -10min
///   Lundi
///   17.30 18.12
///   Integrating south korea DL
///
/// Day headers (French or English) are mapped to real dates by walking forward
/// from a chosen start date. Times accept '.', ':' or 'h' separators. A trailing
/// "-10min" records a break. A non-time, non-header line is a note for that day
/// (attached to the day's last session).
/// </summary>
public static partial class BulkImportParser
{
    [GeneratedRegex(@"^\s*(?<h1>\d{1,2})[.:h](?<m1>\d{2})(?:\s*-\s*|\s+)(?<h2>\d{1,2})[.:h](?<m2>\d{2})(?:\s+[-–]?\s*(?<brk>\d+)\s*min\w*)?\s*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TimeLine();

    private static readonly Dictionary<string, DayOfWeek> DayNames = new(StringComparer.Ordinal)
    {
        ["lundi"] = DayOfWeek.Monday, ["monday"] = DayOfWeek.Monday,
        ["mardi"] = DayOfWeek.Tuesday, ["tuesday"] = DayOfWeek.Tuesday,
        ["mercredi"] = DayOfWeek.Wednesday, ["wednesday"] = DayOfWeek.Wednesday,
        ["jeudi"] = DayOfWeek.Thursday, ["thursday"] = DayOfWeek.Thursday,
        ["vendredi"] = DayOfWeek.Friday, ["friday"] = DayOfWeek.Friday,
        ["samedi"] = DayOfWeek.Saturday, ["saturday"] = DayOfWeek.Saturday,
        ["dimanche"] = DayOfWeek.Sunday, ["sunday"] = DayOfWeek.Sunday,
    };

    /// <summary>
    /// Best-guess start date for a "past" block: the most recent matching first-day
    /// weekday such that the whole sequence still ends on/before today.
    /// </summary>
    public static DateOnly GuessStartDate(string text, DateOnly today)
    {
        var headers = CollectHeaders(text);
        if (headers.Count == 0) return today;

        int back = (((int)today.DayOfWeek - (int)headers[0]) + 7) % 7;
        var start = today.AddDays(-back);

        // Step back a week at a time until the last mapped day is not in the future.
        for (int i = 0; i < 12; i++)
        {
            if (MapLastDate(start, headers) <= today) break;
            start = start.AddDays(-7);
        }
        return start;
    }

    private static List<DayOfWeek> CollectHeaders(string text)
    {
        var list = new List<DayOfWeek>();
        foreach (var raw in SplitLines(text))
            if (TryDay(raw.Trim(), out var dow))
                list.Add(dow);
        return list;
    }

    private static DateOnly MapLastDate(DateOnly start, List<DayOfWeek> headers)
    {
        var cursor = FirstOnOrAfter(start, headers[0]);
        for (int i = 1; i < headers.Count; i++)
            cursor = NextAfter(cursor, headers[i]);
        return cursor;
    }

    public static BulkImportResult Parse(string text, DateOnly startDate)
    {
        var sessions = new List<WorkSession>();
        var warnings = new List<string>();
        if (string.IsNullOrWhiteSpace(text))
            return new BulkImportResult(sessions, warnings);

        DateOnly? current = null;
        bool firstDay = true;
        var dayStart = 0;               // index in `sessions` where the current day began
        var pendingNotes = new List<string>();

        void FlushNotes()
        {
            if (current is null || pendingNotes.Count == 0) return;
            var note = string.Join("; ", pendingNotes);
            // Attach to the day's last session (or leave for the whole day if none yet).
            if (sessions.Count > dayStart)
                sessions[^1].Notes = note;
            pendingNotes.Clear();
        }

        int lineNo = 0;
        foreach (var line in SplitLines(text))
        {
            lineNo++;
            var trimmed = line.Trim();
            if (trimmed.Length == 0) continue;

            if (TryDay(trimmed, out var dow))
            {
                FlushNotes();
                current = firstDay
                    ? FirstOnOrAfter(startDate, dow)
                    : NextAfter(current!.Value, dow);
                firstDay = false;
                dayStart = sessions.Count;
                continue;
            }

            var m = TimeLine().Match(trimmed);
            if (m.Success)
            {
                if (current is null)
                {
                    warnings.Add($"Line {lineNo}: \"{trimmed}\" has no day header above it — skipped.");
                    continue;
                }

                if (!TryTime(m, "h1", "m1", out var start) || !TryTime(m, "h2", "m2", out var end))
                {
                    warnings.Add($"Line {lineNo}: \"{trimmed}\" has an out-of-range time — skipped.");
                    continue;
                }

                int brk = m.Groups["brk"].Success
                    ? int.Parse(m.Groups["brk"].Value, CultureInfo.InvariantCulture) : 0;

                var session = WorkSession.FromClockTimes(current.Value, start, end, brk);
                if (session.Duration == TimeSpan.Zero)
                {
                    warnings.Add($"Line {lineNo}: \"{trimmed}\" is zero-length — skipped.");
                    continue;
                }
                sessions.Add(session);
                continue;
            }

            // Anything else is a note for the current day.
            if (current is null)
                warnings.Add($"Line {lineNo}: \"{trimmed}\" wasn't understood — skipped.");
            else
                pendingNotes.Add(trimmed);
        }

        FlushNotes();
        return new BulkImportResult(sessions, warnings);
    }

    private static bool TryDay(string line, out DayOfWeek dow)
    {
        var key = Normalize(line);
        return DayNames.TryGetValue(key, out dow);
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

    private static DateOnly FirstOnOrAfter(DateOnly from, DayOfWeek dow)
    {
        int diff = (((int)dow - (int)from.DayOfWeek) + 7) % 7;
        return from.AddDays(diff);
    }

    private static DateOnly NextAfter(DateOnly from, DayOfWeek dow)
    {
        int diff = (((int)dow - (int)from.DayOfWeek + 6) % 7) + 1; // 1..7, always forward
        return from.AddDays(diff);
    }

    private static IEnumerable<string> SplitLines(string text) =>
        text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

    private static string Normalize(string s)
    {
        var lower = s.Trim().ToLowerInvariant();
        var decomposed = lower.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var ch in decomposed)
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                sb.Append(ch);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
