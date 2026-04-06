namespace TaskManager.Core.Interfaces;

public interface IMemoryCacheService
{
    T? Get<T>(string key);
    void Set<T>(string key, T value, TimeSpan duration);
    void Remove(string key);
}
