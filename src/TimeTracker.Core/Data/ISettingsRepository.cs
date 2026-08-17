namespace TimeTracker.Core.Data;

public interface ISettingsRepository
{
    string? Get(string key);
    void Set(string key, string value);
    IReadOnlyDictionary<string, string> GetAll();
}
