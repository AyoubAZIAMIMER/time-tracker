namespace TimeTracker.Core;

/// <summary>
/// Central place for all on-disk locations. Everything lives under
/// %APPDATA%\TimeTracker so the app is fully local and needs no login.
/// </summary>
public static class AppPaths
{
    public static string DataDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "TimeTracker");

    /// <summary>
    /// Live database file. Honors the TIMETRACKER_DB environment variable so the app
    /// can be pointed at an alternate/test database without touching the default one.
    /// </summary>
    public static string DatabaseFile =>
        Environment.GetEnvironmentVariable("TIMETRACKER_DB") is { Length: > 0 } overridePath
            ? overridePath
            : Path.Combine(DataDirectory, "timetracker.db");

    public static string BackupsDirectory => Path.Combine(DataDirectory, "backups");

    public static string ExportsDirectory => Path.Combine(DataDirectory, "exports");

    /// <summary>Ensures the base data directory exists. Called once at startup.</summary>
    public static void EnsureCreated()
    {
        Directory.CreateDirectory(DataDirectory);
        Directory.CreateDirectory(BackupsDirectory);
        Directory.CreateDirectory(ExportsDirectory);
    }
}
