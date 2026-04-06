using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using TaskManager.Core.Interfaces;

namespace TaskManager.Core.Cache;

public class RedisCacheService : ICacheService, IDistributedCacheService
{
    private readonly IDistributedCache _cache;

    public RedisCacheService(IDistributedCache cache)
    {
        _cache = cache;
    }

    public T? Get<T>(string key)
    {
        var json = _cache.GetString(key);
        return json is null ? default : JsonSerializer.Deserialize<T>(json);
    }

    public void Set<T>(string key, T value, TimeSpan duration)
    {
        var json = JsonSerializer.Serialize(value);
        _cache.SetString(key, json, new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = duration
        });
    }

    public void Remove(string key)
        => _cache.Remove(key);
}
