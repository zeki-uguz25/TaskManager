using Microsoft.Extensions.Caching.Memory;
using TaskManager.Core.Interfaces;

namespace TaskManager.Core.Cache;

public class InMemoryCacheService : ICacheService, IMemoryCacheService
{
    private readonly IMemoryCache _cache;

    public InMemoryCacheService(IMemoryCache cache)
    {
        _cache = cache;
    }

    public T? Get<T>(string key)
    {
        _cache.TryGetValue(key, out T? value);
        return value;
    }

    public void Set<T>(string key, T value, TimeSpan duration)
        => _cache.Set(key, value, duration);

    public void Remove(string key)
        => _cache.Remove(key);
}
