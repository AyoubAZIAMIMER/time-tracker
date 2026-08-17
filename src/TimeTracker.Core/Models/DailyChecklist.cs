namespace TimeTracker.Core.Models;

/// <summary>
/// The per-day checklist: five prayers in the mosque, optional gym, and the
/// "extra work completed" flag. One row per calendar day (created lazily).
/// </summary>
public sealed class DailyChecklist
{
    /// <summary>The day this checklist belongs to (primary key).</summary>
    public DateOnly Date { get; set; }

    public bool FajrMosque { get; set; }
    public bool DhuhrMosque { get; set; }
    public bool AsrMosque { get; set; }
    public bool MaghribMosque { get; set; }
    public bool IshaMosque { get; set; }

    public bool Gym { get; set; }
    public bool ExtraWork { get; set; }

    public int PrayersInMosque =>
        (FajrMosque ? 1 : 0) + (DhuhrMosque ? 1 : 0) + (AsrMosque ? 1 : 0) +
        (MaghribMosque ? 1 : 0) + (IshaMosque ? 1 : 0);

    public static DailyChecklist Empty(DateOnly date) => new() { Date = date };
}
