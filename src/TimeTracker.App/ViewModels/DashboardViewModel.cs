using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TimeTracker.Core;
using TimeTracker.Core.Data;
using TimeTracker.Core.Models;
using TimeTracker.Core.Services;

namespace TimeTracker.App.ViewModels;

/// <summary>
/// The main hub: monthly-goal overview, quick session logging, today's sessions,
/// the daily checklist, and the weekly-target grid — everything for the daily flow.
/// </summary>
public sealed partial class DashboardViewModel : PageViewModel
{
    private readonly TimeTrackingService _tracking;
    private readonly AppSettingsService _settings;
    private readonly IChecklistRepository _checklists;

    private bool _suppressChecklistSave;
    private DateOnly _today;

    public override string Title => "Dashboard";
    public override string Icon => Icons.Home;

    public DashboardViewModel(TimeTrackingService tracking, AppSettingsService settings, IChecklistRepository checklists)
    {
        _tracking = tracking;
        _settings = settings;
        _checklists = checklists;

        _tracking.SessionsChanged += (_, _) => Refresh();
        _settings.Changed += (_, _) => Refresh();
    }

    // --- Header ----------------------------------------------------------
    [ObservableProperty] private string _todayLabel = "";
    [ObservableProperty] private string _todayText = "0m";
    [ObservableProperty] private string _weekText = "0m";
    [ObservableProperty] private string _monthText = "0m";

    // --- Monthly goal ----------------------------------------------------
    [ObservableProperty] private string _goalText = "";
    [ObservableProperty] private double _progress;
    [ObservableProperty] private string _progressPercentText = "0%";
    [ObservableProperty] private string _remainingText = "";
    [ObservableProperty] private string _avgPerDayText = "";
    [ObservableProperty] private bool _goalReached;

    // --- Weekly ----------------------------------------------------------
    public ObservableCollection<WeekdayRow> Weekdays { get; } = [];
    [ObservableProperty] private string _weekProgressLabel = "";
    [ObservableProperty] private double _weekProgress;

    // --- Today's sessions ------------------------------------------------
    public ObservableCollection<SessionRow> TodaySessions { get; } = [];

    // --- Quick add -------------------------------------------------------
    [ObservableProperty] private string _quickEntry = "";
    [ObservableProperty] private string _quickError = "";

    // --- Checklist -------------------------------------------------------
    [ObservableProperty] private bool _fajrMosque;
    [ObservableProperty] private bool _dhuhrMosque;
    [ObservableProperty] private bool _asrMosque;
    [ObservableProperty] private bool _maghribMosque;
    [ObservableProperty] private bool _ishaMosque;
    [ObservableProperty] private bool _gym;
    [ObservableProperty] private bool _extraWork;
    [ObservableProperty] private bool _gymVisible;

    public override void Activate() => Refresh();

    private void Refresh()
    {
        _today = DateHelpers.Today;
        TodayLabel = _today.ToString("dddd, dd MMMM");

        var s = _tracking.GetDashboardSummary(_today);
        TodayText = DateHelpers.Humanize(s.TodayMinutes);
        WeekText = DateHelpers.Humanize(s.WeekMinutes);
        MonthText = DateHelpers.Humanize(s.MonthMinutes);

        GoalText = $"{DateHelpers.Humanize(s.MonthMinutes)} / {s.GoalHours}h";
        Progress = s.Progress;
        ProgressPercentText = $"{s.Progress * 100:0}%";
        GoalReached = s.GoalReached;
        RemainingText = s.GoalReached ? "Goal reached" : DateHelpers.Humanize(s.RemainingMinutes);
        AvgPerDayText = s.GoalReached
            ? $"{s.DaysRemainingInMonth} days left"
            : $"{DateHelpers.Humanize(s.AvgMinutesPerDayNeeded)} / day for {s.DaysRemainingInMonth} days";

        RefreshWeek();
        RefreshTodaySessions();
        LoadChecklist();
    }

    private void RefreshWeek()
    {
        Weekdays.Clear();
        var rows = _tracking.GetWeeklyTargetRows(_today);
        foreach (var r in rows)
            Weekdays.Add(new WeekdayRow(r, r.Date == _today));

        int worked = rows.Sum(r => r.WorkedMinutes);
        int target = _settings.WeeklyTargetTotalMinutes;
        WeekProgress = target == 0 ? 0 : Math.Clamp((double)worked / target, 0, 1);
        WeekProgressLabel = $"{DateHelpers.Humanize(worked)} / {DateHelpers.Humanize(target)}";
    }

    private void RefreshTodaySessions()
    {
        TodaySessions.Clear();
        foreach (var session in _tracking.GetSessionsForDay(_today))
            TodaySessions.Add(new SessionRow(session));
    }

    // --- Quick add -------------------------------------------------------
    [RelayCommand]
    private void AddQuick()
    {
        QuickError = "";
        var result = QuickEntryParser.Parse(QuickEntry, _today);
        if (!result.Success)
        {
            QuickError = result.Error!;
            return;
        }

        _tracking.AddSession(result.Session!); // triggers Refresh via event
        QuickEntry = "";
    }

    [RelayCommand]
    private void DeleteSession(SessionRow? row)
    {
        if (row is null) return;
        _tracking.DeleteSession(row.Id); // triggers Refresh via event
    }

    // --- Checklist -------------------------------------------------------
    private void LoadChecklist()
    {
        _suppressChecklistSave = true;
        var c = _checklists.GetOrEmpty(_today);
        FajrMosque = c.FajrMosque;
        DhuhrMosque = c.DhuhrMosque;
        AsrMosque = c.AsrMosque;
        MaghribMosque = c.MaghribMosque;
        IshaMosque = c.IshaMosque;
        Gym = c.Gym;
        ExtraWork = c.ExtraWork;
        GymVisible = _settings.IsGymDay(_today.DayOfWeek);
        _suppressChecklistSave = false;
    }

    private void SaveChecklist()
    {
        if (_suppressChecklistSave) return;
        _checklists.Upsert(new DailyChecklist
        {
            Date = _today,
            FajrMosque = FajrMosque,
            DhuhrMosque = DhuhrMosque,
            AsrMosque = AsrMosque,
            MaghribMosque = MaghribMosque,
            IshaMosque = IshaMosque,
            Gym = Gym,
            ExtraWork = ExtraWork,
        });
    }

    partial void OnFajrMosqueChanged(bool value) => SaveChecklist();
    partial void OnDhuhrMosqueChanged(bool value) => SaveChecklist();
    partial void OnAsrMosqueChanged(bool value) => SaveChecklist();
    partial void OnMaghribMosqueChanged(bool value) => SaveChecklist();
    partial void OnIshaMosqueChanged(bool value) => SaveChecklist();
    partial void OnGymChanged(bool value) => SaveChecklist();
    partial void OnExtraWorkChanged(bool value) => SaveChecklist();
}
