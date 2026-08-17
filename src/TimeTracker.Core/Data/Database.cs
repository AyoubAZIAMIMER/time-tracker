using Dapper;
using Microsoft.Data.Sqlite;

namespace TimeTracker.Core.Data;

/// <summary>
/// Owns the SQLite connection string and applies the schema via simple, ordered
/// migrations tracked by PRAGMA user_version. Hand out short-lived connections
/// through <see cref="CreateConnection"/>; Microsoft.Data.Sqlite pools them.
/// </summary>
public sealed class Database
{
    private readonly string _connectionString;

    public Database(string? databaseFile = null)
    {
        var file = databaseFile ?? AppPaths.DatabaseFile;
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);

        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = file,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Shared,
        }.ToString();
    }

    public SqliteConnection CreateConnection()
    {
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        // WAL + normal sync give fast writes while staying crash-safe for a local app.
        conn.Execute("PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL; PRAGMA foreign_keys=ON;");
        return conn;
    }

    /// <summary>Creates tables and runs pending migrations. Safe to call on every launch.</summary>
    public void Initialize()
    {
        DapperConfig.Initialize();
        using var conn = CreateConnection();

        var version = conn.ExecuteScalar<long>("PRAGMA user_version;");

        if (version < 1)
        {
            conn.Execute(MigrationV1);
            conn.Execute("PRAGMA user_version = 1;");
            version = 1;
        }

        // Future migrations append here as `if (version < 2) { ... }`.
    }

    private const string MigrationV1 = """
        CREATE TABLE IF NOT EXISTS work_session (
            id            INTEGER PRIMARY KEY AUTOINCREMENT,
            start         TEXT    NOT NULL,
            end           TEXT    NOT NULL,
            break_minutes INTEGER NOT NULL DEFAULT 0,
            notes         TEXT    NULL,
            work_date     TEXT    NOT NULL,
            created_utc   TEXT    NOT NULL
        );

        CREATE INDEX IF NOT EXISTS ix_work_session_work_date ON work_session (work_date);
        CREATE INDEX IF NOT EXISTS ix_work_session_start      ON work_session (start);

        CREATE TABLE IF NOT EXISTS daily_checklist (
            date           TEXT PRIMARY KEY,
            fajr_mosque    INTEGER NOT NULL DEFAULT 0,
            dhuhr_mosque   INTEGER NOT NULL DEFAULT 0,
            asr_mosque     INTEGER NOT NULL DEFAULT 0,
            maghrib_mosque INTEGER NOT NULL DEFAULT 0,
            isha_mosque    INTEGER NOT NULL DEFAULT 0,
            gym            INTEGER NOT NULL DEFAULT 0,
            extra_work     INTEGER NOT NULL DEFAULT 0
        );

        CREATE TABLE IF NOT EXISTS setting (
            key   TEXT PRIMARY KEY,
            value TEXT NOT NULL
        );
        """;
}
