using H.NotifyIcon;

namespace TimeTracker.App.Services;

/// <summary>Thin wrapper around the tray icon for showing desktop (balloon) notifications.</summary>
public sealed class NotificationService
{
    public TaskbarIcon? Tray { get; set; }

    public void Show(string title, string message)
    {
        try { Tray?.ShowNotification(title: title, message: message); }
        catch { /* tray not ready / unsupported — ignore */ }
    }
}
