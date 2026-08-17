using Dapper;

namespace TimeTracker.Core.Data;

public sealed class SettingsRepository(Database db) : ISettingsRepository
{
    public string? Get(string key)
    {
        using var conn = db.CreateConnection();
        return conn.ExecuteScalar<string?>(
            "SELECT value FROM setting WHERE key = @key;", new { key });
    }

    public void Set(string key, string value)
    {
        using var conn = db.CreateConnection();
        conn.Execute(
            """
            INSERT INTO setting (key, value) VALUES (@key, @value)
            ON CONFLICT(key) DO UPDATE SET value = excluded.value;
            """, new { key, value });
    }

    public IReadOnlyDictionary<string, string> GetAll()
    {
        using var conn = db.CreateConnection();
        return conn.Query<(string Key, string Value)>("SELECT key, value FROM setting;")
            .ToDictionary(r => r.Key, r => r.Value);
    }
}
