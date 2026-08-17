using System.Globalization;
using Microsoft.Data.Sqlite;
using TimeTracker.Core.Data;

namespace TimeTracker.Core.Services;

/// <summary>Creates and lists safe, hot copies of the live SQLite database.</summary>
public sealed class BackupService(Database db)
{
    /// <summary>
    /// Backs up the live database into the backups folder using SQLite's online
    /// backup API (safe while the app is running). Returns the created file path.
    /// </summary>
    public string CreateBackup()
    {
        AppPaths.EnsureCreated();
        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var destPath = Path.Combine(AppPaths.BackupsDirectory, $"timetracker-{stamp}.db");

        using var source = db.CreateConnection();
        using var dest = new SqliteConnection(
            new SqliteConnectionStringBuilder { DataSource = destPath }.ToString());
        dest.Open();
        source.BackupDatabase(dest);

        return destPath;
    }

    public IReadOnlyList<FileInfo> ListBackups()
    {
        AppPaths.EnsureCreated();
        return new DirectoryInfo(AppPaths.BackupsDirectory)
            .GetFiles("timetracker-*.db")
            .OrderByDescending(f => f.LastWriteTime)
            .ToList();
    }
}
