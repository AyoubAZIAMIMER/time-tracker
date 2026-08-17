using TimeTracker.Core.Models;

namespace TimeTracker.Core.Data;

public interface IChecklistRepository
{
    /// <summary>Returns the checklist for a day, or an empty (unsaved) one if none exists.</summary>
    DailyChecklist GetOrEmpty(DateOnly date);
    IReadOnlyList<DailyChecklist> GetRange(DateOnly fromInclusive, DateOnly toInclusive);
    void Upsert(DailyChecklist checklist);
}
