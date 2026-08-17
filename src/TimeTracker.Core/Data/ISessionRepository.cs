using TimeTracker.Core.Models;

namespace TimeTracker.Core.Data;

public interface ISessionRepository
{
    long Add(WorkSession session);
    void Update(WorkSession session);
    void Delete(long id);
    WorkSession? GetById(long id);
    IReadOnlyList<WorkSession> GetByWorkDate(DateOnly date);
    IReadOnlyList<WorkSession> GetByWorkDateRange(DateOnly fromInclusive, DateOnly toInclusive);
    IReadOnlyList<WorkSession> GetAll();
    IReadOnlyList<WorkSession> Search(string text);
    int Count();
}
