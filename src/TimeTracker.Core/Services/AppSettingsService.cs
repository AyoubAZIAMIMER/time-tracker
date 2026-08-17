using System.Globalization;
using System.Text.Json;
using TimeTracker.Core.Data;

namespace TimeTracker.Core.Services;

public enum AppTheme { Dark, Light, System }

/// <summary>
/// Strongly-typed, cached view over the key/value <c>setting</c> table.
/// Raises <see cref="Changed"/> whenever a value is written so the UI can react.
/// </summary>
public sealed class AppSettingsService(ISettingsRepository repo)
{
    public event EventHandler? Changed;

    // --- Keys -------------------------------------------------------------
    private const string KeyMonthlyGoalHours = "monthly_goal_hours";
    private const string KeyTheme = "theme";
    private const string KeyGymDays = "gym_days";
    private const string KeyWeeklyTargets = "weekly_target_minutes";
    private const string KeyReminderEnabled = "reminder_enabled";
    private const string KeyReminderTime = "reminder_time";
    private const string KeyMinimizeToTray = "minimize_to_tray";
    private const string KeyPalette = "palette";

    // --- Defaults ---------------------------------------------------------
    public const int DefaultMonthlyGoalHours = 100;

    // Matches the example week: Mon2 Tue2 Wed3 Thu2 Fri3 Sat7 Sun7 = 26h.
    private static readonly Dictionary<DayOfWeek, int> DefaultWeeklyTargets = new()
    {
        [DayOfWeek.Monday] = 120,
        [DayOfWeek.Tuesday] = 120,
        [DayOfWeek.Wednesday] = 180,
        [DayOfWeek.Thursday] = 120,
        [DayOfWeek.Friday] = 180,
        [DayOfWeek.Saturday] = 420,
        [DayOfWeek.Sunday] = 420,
    };

    private static readonly DayOfWeek[] DefaultGymDays =
        [DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday];

    // --- Monthly goal -----------------------------------------------------
    public int MonthlyGoalHours
    {
        get => GetInt(KeyMonthlyGoalHours, DefaultMonthlyGoalHours);
        set => SetInt(KeyMonthlyGoalHours, value);
    }

    // --- Theme ------------------------------------------------------------
    public AppTheme Theme
    {
        get => Enum.TryParse<AppTheme>(repo.Get(KeyTheme), out var t) ? t : AppTheme.Dark;
        set => SetRaw(KeyTheme, value.ToString());
    }

    // --- Accent palette ---------------------------------------------------
    public static readonly string[] Palettes = ["Indigo", "Coral", "Emerald", "Violet"];

    public string Palette
    {
        get
        {
            var v = repo.Get(KeyPalette);
            return v is not null && Palettes.Contains(v) ? v : "Indigo";
        }
        set => SetRaw(KeyPalette, value);
    }

    // --- Tray -------------------------------------------------------------
    public bool MinimizeToTray
    {
        get => GetBool(KeyMinimizeToTray, true);
        set => SetBool(KeyMinimizeToTray, value);
    }

    // --- Reminder ---------------------------------------------------------
    public bool ReminderEnabled
    {
        get => GetBool(KeyReminderEnabled, false);
        set => SetBool(KeyReminderEnabled, value);
    }

    public TimeOnly ReminderTime
    {
        get => TimeOnly.TryParseExact(repo.Get(KeyReminderTime), "HH:mm", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var t) ? t : new TimeOnly(19, 0);
        set => SetRaw(KeyReminderTime, value.ToString("HH:mm", CultureInfo.InvariantCulture));
    }

    // --- Gym days ---------------------------------------------------------
    public IReadOnlyList<DayOfWeek> GymDays
    {
        get
        {
            var raw = repo.Get(KeyGymDays);
            if (raw is null) return DefaultGymDays;
            try { return JsonSerializer.Deserialize<DayOfWeek[]>(raw) ?? DefaultGymDays; }
            catch { return DefaultGymDays; }
        }
        set => SetRaw(KeyGymDays, JsonSerializer.Serialize(value.ToArray()));
    }

    public bool IsGymDay(DayOfWeek day) => GymDays.Contains(day);

    // --- Weekly targets ---------------------------------------------------
    public IReadOnlyDictionary<DayOfWeek, int> WeeklyTargets
    {
        get
        {
            var raw = repo.Get(KeyWeeklyTargets);
            if (raw is null) return DefaultWeeklyTargets;
            try
            {
                var parsed = JsonSerializer.Deserialize<Dictionary<DayOfWeek, int>>(raw);
                return parsed is { Count: > 0 } ? parsed : DefaultWeeklyTargets;
            }
            catch { return DefaultWeeklyTargets; }
        }
        set => SetRaw(KeyWeeklyTargets, JsonSerializer.Serialize(value.ToDictionary(k => k.Key, v => v.Value)));
    }

    public int WeeklyTargetFor(DayOfWeek day) =>
        WeeklyTargets.TryGetValue(day, out var m) ? m : 0;

    public int WeeklyTargetTotalMinutes => WeeklyTargets.Values.Sum();

    // --- Primitives -------------------------------------------------------
    private int GetInt(string key, int fallback) =>
        int.TryParse(repo.Get(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : fallback;

    private void SetInt(string key, int value) =>
        SetRaw(key, value.ToString(CultureInfo.InvariantCulture));

    private bool GetBool(string key, bool fallback) =>
        repo.Get(key) is { } s ? s == "1" || string.Equals(s, "true", StringComparison.OrdinalIgnoreCase) : fallback;

    private void SetBool(string key, bool value) => SetRaw(key, value ? "1" : "0");

    private void SetRaw(string key, string value)
    {
        repo.Set(key, value);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
