using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using TimeTracker.Core.Data;
using TimeTracker.Core.Models;

namespace TimeTracker.Core.Services;

/// <summary>Exports sessions to CSV / Excel.</summary>
public sealed class ExportService(ISessionRepository sessions)
{
    private IReadOnlyList<WorkSession> Load(DateOnly? from, DateOnly? to) =>
        from is not null && to is not null
            ? sessions.GetByWorkDateRange(from.Value, to.Value)
            : sessions.GetAll();

    public void ExportCsv(string path, DateOnly? from = null, DateOnly? to = null)
    {
        var rows = Load(from, to);
        var sb = new StringBuilder();
        sb.AppendLine("Date,Weekday,Start,End,Duration (min),Break (min),Notes");

        foreach (var s in rows)
        {
            sb.Append(s.WorkDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append(',');
            sb.Append(s.WorkDate.DayOfWeek).Append(',');
            sb.Append(s.Start.ToString("HH:mm", CultureInfo.InvariantCulture)).Append(',');
            sb.Append(s.End.ToString("HH:mm", CultureInfo.InvariantCulture)).Append(',');
            sb.Append((int)Math.Round(s.Duration.TotalMinutes)).Append(',');
            sb.Append(s.BreakMinutes).Append(',');
            sb.AppendLine(CsvEscape(s.Notes));
        }

        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
    }

    public void ExportExcel(string path, DateOnly? from = null, DateOnly? to = null)
    {
        var rows = Load(from, to);
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Sessions");

        string[] headers = ["Date", "Weekday", "Start", "End", "Duration (h)", "Break (min)", "Notes"];
        for (int c = 0; c < headers.Length; c++)
            ws.Cell(1, c + 1).Value = headers[c];
        ws.Row(1).Style.Font.Bold = true;

        int r = 2;
        foreach (var s in rows)
        {
            ws.Cell(r, 1).Value = s.WorkDate.ToDateTime(TimeOnly.MinValue);
            ws.Cell(r, 1).Style.DateFormat.Format = "yyyy-mm-dd";
            ws.Cell(r, 2).Value = s.WorkDate.DayOfWeek.ToString();
            ws.Cell(r, 3).Value = s.Start.ToString("HH:mm", CultureInfo.InvariantCulture);
            ws.Cell(r, 4).Value = s.End.ToString("HH:mm", CultureInfo.InvariantCulture);
            ws.Cell(r, 5).Value = Math.Round(s.Duration.TotalHours, 2);
            ws.Cell(r, 6).Value = s.BreakMinutes;
            ws.Cell(r, 7).Value = s.Notes ?? string.Empty;
            r++;
        }

        if (rows.Count > 0)
        {
            ws.Cell(r, 4).Value = "Total";
            ws.Cell(r, 4).Style.Font.Bold = true;
            ws.Cell(r, 5).FormulaA1 = $"SUM(E2:E{r - 1})";
            ws.Cell(r, 5).Style.Font.Bold = true;
        }

        ws.Columns().AdjustToContents();
        wb.SaveAs(path);
    }

    private static string CsvEscape(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }
}
