using System.Collections.Concurrent;

namespace SkyWeave.Core.Services;

public class WeatherCache
{
    private const int MaxEntries = 512;
    private readonly ConcurrentDictionary<string, CacheEntry> _cache = new();
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();
    private readonly TimeSpan _defaultTtl = TimeSpan.FromMinutes(15);

    private class CacheEntry
    {
        public object? Value { get; set; }
        public DateTime ExpiresAt { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public async Task<T?> GetOrFetchAsync<T>(string key, Func<Task<T?>> fetcher, TimeSpan? ttl = null)
    {
        if (_cache.TryGetValue(key, out var entry) && DateTime.UtcNow < entry.ExpiresAt)
        {
            return (T?)entry.Value;
        }

        var keyLock = _locks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
        await keyLock.WaitAsync();
        try
        {
            if (_cache.TryGetValue(key, out entry) && DateTime.UtcNow < entry.ExpiresAt)
            {
                return (T?)entry.Value;
            }

            var value = await fetcher();
            if (value != null)
            {
                PruneIfNeeded();
                var now = DateTime.UtcNow;
                _cache[key] = new CacheEntry
                {
                    Value = value,
                    CreatedAt = now,
                    ExpiresAt = now.Add(ttl ?? _defaultTtl)
                };
            }
            return value;
        }
        finally
        {
            keyLock.Release();
        }
    }

    public bool TryGet<T>(string key, out T? value)
    {
        if (_cache.TryGetValue(key, out var entry) && DateTime.UtcNow < entry.ExpiresAt)
        {
            value = (T?)entry.Value;
            return true;
        }
        value = default;
        return false;
    }

    public T? Get<T>(string key)
    {
        if (_cache.TryGetValue(key, out var entry) && DateTime.UtcNow < entry.ExpiresAt)
        {
            return (T?)entry.Value;
        }
        return default;
    }

    public void Set<T>(string key, T value, TimeSpan? ttl = null)
    {
        PruneIfNeeded();
        var now = DateTime.UtcNow;
        _cache[key] = new CacheEntry
        {
            Value = value,
            CreatedAt = now,
            ExpiresAt = now.Add(ttl ?? _defaultTtl)
        };
    }

    public void Invalidate(string key)
    {
        _cache.TryRemove(key, out _);
    }

    public void Clear()
    {
        _cache.Clear();
        foreach (var kvp in _locks)
        {
            if (kvp.Value.CurrentCount == 1)
                _locks.TryRemove(kvp.Key, out _);
        }
    }

    private void PruneIfNeeded()
    {
        var now = DateTime.UtcNow;
        if (_cache.Count < MaxEntries)
            return;

        foreach (var kvp in _cache)
        {
            if (now >= kvp.Value.ExpiresAt)
            {
                _cache.TryRemove(kvp.Key, out _);
                if (_locks.TryGetValue(kvp.Key, out var sem) && sem.CurrentCount == 1)
                    _locks.TryRemove(kvp.Key, out _);
            }
        }

        if (_cache.Count >= MaxEntries)
        {
            var excess = _cache.Count - MaxEntries + 64;
            foreach (var oldest in _cache.OrderBy(k => k.Value.CreatedAt).Take(excess).Select(k => k.Key).ToList())
            {
                _cache.TryRemove(oldest, out _);
                if (_locks.TryGetValue(oldest, out var sem) && sem.CurrentCount == 1)
                    _locks.TryRemove(oldest, out _);
            }
        }
    }
}
