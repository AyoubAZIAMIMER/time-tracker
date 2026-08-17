using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TimeTracker.Core;
using TimeTracker.Core.Models;
using TimeTracker.Core.Services;

namespace TimeTracker.App.ViewModels;

/// <summary>Month grid + per-day detail with add/delete for the selected day.</summary>
public sealed partial class CalendarViewModel : PageViewModel
{
    private readonly TimeTrackingService _tracking;
    private int _year;
    private int _month;
    private CalendarDay? _selected;

    public override string Title => "Calendar";
    public override string Icon => Icons.Calendar;

    public CalendarViewModel(TimeTrackingService tracking)
    {
        _tracking = tracking;
        _tracking.SessionsChanged += (_, _) => { BuildMonth(); ReloadSelectedDay(); };
        var today = DateHelpers.Today;
        _year = today.Year;
        _month = today.Month;
    }

    public ObservableCollection<CalendarDay> Days { get; } = [];
    public ObservableCollection<SessionRow> SelectedSessions { get; } = [];
    public string[] WeekdayHeaders { get; } =
        ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];

    [ObservableProperty] private string _monthLabel = "";
    [ObservableProperty] private string _selectedDayLabel = "Select a day";
    [ObservableProperty] private string _selectedDayTotal = "";
    [ObservableProperty] private bool _hasSelection;
    [ObservableProperty] private string _quickEntry = "";
    [ObservableProperty] private string _quickError = "";

    public override void Activate()
    {
        BuildMonth();
        if (_selected is null)
            SelectDay(Days.FirstOrDefault(d => d.IsToday) ?? Days.FirstOrDefault(d => d.InMonth));
    }

    private void BuildMonth()
    {
        MonthLabel = new DateOnly(_year, _month, 1).ToString("MMMM yyyy", CultureInfo.CurrentCulture);

        var summaries = _tracking.GetMonthDaySummaries(_year, _month)
            .ToDictionary(s => s.Date);

        var first = new DateOnly(_year, _month, 1);
        var gridStart = DateHelpers.StartOfWeek(first);

        Days.Clear();
        for (int i = 0; i < 42; i++)
        {
            var date = gridStart.AddDays(i);
            summaries.TryGetValue(date, out var sum);
            Days.Add(new CalendarDay
            {
                Date = date,
                InMonth = date.Month == _month && date.Year == _year,
                TotalMinutes = sum?.TotalMinutes ?? 0,
                SessionCount = sum?.SessionCount ?? 0,
                HasNotes = sum?.Notes.Count > 0,
                IsSelected = _selected is not null && date == _selected.Date,
            });
        }
    }

    [RelayCommand]
    private void PrevMonth() => ShiftMonth(-1);

    [RelayCommand]
    private void NextMonth() => ShiftMonth(1);

    [RelayCommand]
    private void GoToday()
    {
        var t = DateHelpers.Today;
        _year = t.Year; _month = t.Month;
        BuildMonth();
        SelectDay(Days.First(d => d.Date == t));
    }

    private void ShiftMonth(int delta)
    {
        var anchor = new DateOnly(_year, _month, 1).AddMonths(delta);
        _year = anchor.Year; _month = anchor.Month;
        BuildMonth();
    }

    [RelayCommand]
    private void SelectDay(CalendarDay? day)
    {
        if (day is null) return;
        if (_selected is not null) _selected.IsSelected = false;
        _selected = day;
        day.IsSelected = true;
        HasSelection = true;
        QuickError = "";
        SelectedDayLabel = day.Date.ToString("dddd, dd MMMM yyyy", CultureInfo.CurrentCulture);
        ReloadSelectedDay();
    }

    private void ReloadSelectedDay()
    {
        if (_selected is null) return;
        SelectedSessions.Clear();
        foreach (var s in _tracking.GetSessionsForDay(_selected.Date))
            SelectedSessions.Add(new SessionRow(s));
        SelectedDayTotal = DateHelpers.Humanize(_tracking.MinutesForDay(_selected.Date));
    }

    [RelayCommand]
    private void AddQuick()
    {
        if (_selected is null) return;
        QuickError = "";
        var result = QuickEntryParser.Parse(QuickEntry, _selected.Date);
        if (!result.Success) { QuickError = result.Error!; return; }
        _tracking.AddSession(result.Session!); // triggers rebuild + reload
        QuickEntry = "";
    }

    [RelayCommand]
    private void DeleteSession(SessionRow? row)
    {
        if (row is not null) _tracking.DeleteSession(row.Id);
    }
}
