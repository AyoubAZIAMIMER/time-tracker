using Dapper;
using TimeTracker.Core.Models;

namespace TimeTracker.Core.Data;

public sealed class ChecklistRepository(Database db) : IChecklistRepository
{
    private const string Columns =
        "date, fajr_mosque, dhuhr_mosque, asr_mosque, maghrib_mosque, isha_mosque, gym, extra_work";

    public DailyChecklist GetOrEmpty(DateOnly date)
    {
        using var conn = db.CreateConnection();
        var row = conn.QuerySingleOrDefault<DailyChecklist>(
            $"SELECT {Columns} FROM daily_checklist WHERE date = @date;", new { date });
        return row ?? DailyChecklist.Empty(date);
    }

    public IReadOnlyList<DailyChecklist> GetRange(DateOnly fromInclusive, DateOnly toInclusive)
    {
        using var conn = db.CreateConnection();
        return conn.Query<DailyChecklist>(
            $"""
             SELECT {Columns} FROM daily_checklist
             WHERE date >= @fromInclusive AND date <= @toInclusive
             ORDER BY date;
             """,
            new { fromInclusive, toInclusive }).ToList();
    }

    public void Upsert(DailyChecklist c)
    {
        using var conn = db.CreateConnection();
        conn.Execute(
            """
            INSERT INTO daily_checklist
                (date, fajr_mosque, dhuhr_mosque, asr_mosque, maghrib_mosque, isha_mosque, gym, extra_work)
            VALUES
                (@Date, @FajrMosque, @DhuhrMosque, @AsrMosque, @MaghribMosque, @IshaMosque, @Gym, @ExtraWork)
            ON CONFLICT(date) DO UPDATE SET
                fajr_mosque    = excluded.fajr_mosque,
                dhuhr_mosque   = excluded.dhuhr_mosque,
                asr_mosque     = excluded.asr_mosque,
                maghrib_mosque = excluded.maghrib_mosque,
                isha_mosque    = excluded.isha_mosque,
                gym            = excluded.gym,
                extra_work     = excluded.extra_work;
            """, c);
    }
}
