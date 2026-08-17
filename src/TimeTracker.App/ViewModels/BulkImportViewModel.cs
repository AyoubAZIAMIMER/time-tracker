using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TimeTracker.Core;
using TimeTracker.Core.Models;
using TimeTracker.Core.Services;

namespace TimeTracker.App.ViewModels;

/// <summary>One day's preview in the bulk-import dialog.</summary>
public sealed class BulkDayPreview
{
    public required string DateLabel { get; init; }
    public required string Summary { get; init; }
    public required IReadOnlyList<string> Lines { get; init; }
}

public sealed partial class BulkImportViewModel : ObservableObject
{
    private readonly TimeTrackingService _tracking;
    private List<WorkSession> _parsed = [];
    private bool _userEditedDate;
    private bool _settingDate;

    public BulkImportViewModel(TimeTrackingService tracking) => _tracking = tracking;

    public ObservableCollection<BulkDayPreview> Preview { get; } = [];
    public ObservableCollection<string> Warnings { get; } = [];

    [ObservableProperty] private string _rawText = "";
    [ObservableProperty] private string _startDateText = "";
    [ObservableProperty] private string _summaryText = "Paste your sessions to see a preview.";
    [ObservableProperty] private string _statusText = "";
    [ObservableProperty] private bool _canImport;
    [ObservableProperty] private bool _hasWarnings;

    partial void OnRawTextChanged(string value)
    {
        if (!_userEditedDate)
        {
            _settingDate = true;
            StartDateText = BulkImportParser.GuessStartDate(value, DateHelpers.Today).ToString("yyyy-MM-dd");
            _settingDate = false;
        }
        UpdatePreview();
    }

    partial void OnStartDateTextChanged(string value)
    {
        if (!_settingDate) _userEditedDate = true;
        UpdatePreview();
    }

    private void UpdatePreview()
    {
        Preview.Clear();
        Warnings.Clear();
        _parsed = [];
        CanImport = false;
        StatusText = "";

        if (string.IsNullOrWhiteSpace(RawText))
        {
            SummaryText = "Paste your sessions to see a preview.";
            HasWarnings = false;
            return;
        }

        if (!DateOnly.TryParseExact(StartDateText, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var start))
        {
            SummaryText = "Enter the date of the first day as yyyy-MM-dd.";
            HasWarnings = false;
            return;
        }

        var result = BulkImportParser.Parse(RawText, start);
        _parsed = result.Sessions.ToList();
        foreach (var w in result.Warnings) Warnings.Add(w);
        HasWarnings = Warnings.Count > 0;

        int newCount = 0, dup = 0, totalMinutes = 0;
        foreach (var g in _parsed.GroupBy(s => s.WorkDate).OrderBy(g => g.Key))
        {
            var existing = _tracking.GetSessionsForDay(g.Key);
            var lines = new List<string>();
            int dayMinutes = 0;
            foreach (var s in g)
            {
                bool exists = existing.Any(e => e.Start == s.Start && e.End == s.End);
                if (exists) dup++; else newCount++;
                dayMinutes += (int)Math.Round(s.Duration.TotalMinutes);

                var line = $"{s.Start:HH:mm} – {s.End:HH:mm}   {DateHelpers.Humanize(s.Duration)}";
                if (s.BreakMinutes > 0) line += $"  (break {s.BreakMinutes}m)";
                if (!string.IsNullOrWhiteSpace(s.Notes)) line += $"   “{s.Notes}”";
                if (exists) line += "   • already added";
                lines.Add(line);
            }
            totalMinutes += dayMinutes;
            Preview.Add(new BulkDayPreview
            {
                DateLabel = g.Key.ToString("dddd, dd MMM yyyy", CultureInfo.CurrentCulture),
                Summary = $"{g.Count()} session(s) · {DateHelpers.Humanize(dayMinutes)}",
                Lines = lines,
            });
        }

        CanImport = newCount > 0;
        SummaryText = _parsed.Count == 0
            ? "No sessions found yet."
            : $"{_parsed.Count} sessions · {DateHelpers.Humanize(totalMinutes)} · {newCount} new, {dup} already added";
    }

    [RelayCommand]
    private void Import()
    {
        if (_parsed.Count == 0) return;
        var (added, skipped) = _tracking.ImportSessions(_parsed, skipDuplicates: true);
        StatusText = skipped > 0
            ? $"Added {added} session(s); skipped {skipped} already-existing."
            : $"Added {added} session(s).";
        UpdatePreview(); // refresh: imported rows now show as "already added"
    }
}
