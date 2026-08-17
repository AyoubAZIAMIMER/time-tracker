using System.Windows.Threading;
using TimeTracker.Core;
using TimeTracker.Core.Services;

namespace TimeTracker.App.Services;

/// <summary>
/// Fires a once-per-day desktop notification at the configured reminder time,
/// nudging the user to start a work session. Checks on a coarse interval.
/// </summary>
public sealed class ReminderService
{
    private readonly AppSettingsService _settings;
    private readonly NotificationService _notifications;
    private readonly DispatcherTimer _timer;
    private DateOnly _lastFired;

    public ReminderService(AppSettingsService settings, NotificationService notifications)
    {
        _settings = settings;
        _notifications = notifications;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        _timer.Tick += (_, _) => Check();
    }

    public void Start() => _timer.Start();

    private void Check()
    {
        if (!_settings.ReminderEnabled) return;

        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(now);
        if (_lastFired == today) return;

        if (TimeOnly.FromDateTime(now) >= _settings.ReminderTime)
        {
            _lastFired = today;
            _notifications.Show("TimeTracker", "Time to start your work session and hit today's target.");
        }
    }
}
