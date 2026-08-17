using Dapper;
using TimeTracker.Core.Models;

namespace TimeTracker.Core.Data;

public sealed class SessionRepository(Database db) : ISessionRepository
{
    // "end" is a SQLite keyword, so it is always quoted.
    private const string Columns = "id, start, \"end\", break_minutes, notes, work_date, created_utc";

    public long Add(WorkSession session)
    {
        if (session.CreatedUtc == default) session.CreatedUtc = DateTime.UtcNow;
        using var conn = db.CreateConnection();
        var id = conn.ExecuteScalar<long>(
            """
            INSERT INTO work_session (start, "end", break_minutes, notes, work_date, created_utc)
            VALUES (@Start, @End, @BreakMinutes, @Notes, @WorkDate, @CreatedUtc);
            SELECT last_insert_rowid();
            """, session);
        session.Id = id;
        return id;
    }

    public void Update(WorkSession session)
    {
        using var conn = db.CreateConnection();
        conn.Execute(
            """
            UPDATE work_session
            SET start = @Start, "end" = @End, break_minutes = @BreakMinutes,
                notes = @Notes, work_date = @WorkDate
            WHERE id = @Id;
            """, session);
    }

    public void Delete(long id)
    {
        using var conn = db.CreateConnection();
        conn.Execute("DELETE FROM work_session WHERE id = @id;", new { id });
    }

    public WorkSession? GetById(long id)
    {
        using var conn = db.CreateConnection();
        return conn.QuerySingleOrDefault<WorkSession>(
            $"SELECT {Columns} FROM work_session WHERE id = @id;", new { id });
    }

    public IReadOnlyList<WorkSession> GetByWorkDate(DateOnly date)
    {
        using var conn = db.CreateConnection();
        return conn.Query<WorkSession>(
            $"SELECT {Columns} FROM work_session WHERE work_date = @date ORDER BY start;",
            new { date }).ToList();
    }

    public IReadOnlyList<WorkSession> GetByWorkDateRange(DateOnly fromInclusive, DateOnly toInclusive)
    {
        using var conn = db.CreateConnection();
        return conn.Query<WorkSession>(
            $"""
             SELECT {Columns} FROM work_session
             WHERE work_date >= @fromInclusive AND work_date <= @toInclusive
             ORDER BY start;
             """,
            new { fromInclusive, toInclusive }).ToList();
    }

    public IReadOnlyList<WorkSession> GetAll()
    {
        using var conn = db.CreateConnection();
        return conn.Query<WorkSession>(
            $"SELECT {Columns} FROM work_session ORDER BY start;").ToList();
    }

    public IReadOnlyList<WorkSession> Search(string text)
    {
        using var conn = db.CreateConnection();
        return conn.Query<WorkSession>(
            $"""
             SELECT {Columns} FROM work_session
             WHERE notes IS NOT NULL AND notes LIKE @pattern COLLATE NOCASE
             ORDER BY start DESC;
             """,
            new { pattern = $"%{text}%" }).ToList();
    }

    public int Count()
    {
        using var conn = db.CreateConnection();
        return conn.ExecuteScalar<int>("SELECT COUNT(*) FROM work_session;");
    }
}
