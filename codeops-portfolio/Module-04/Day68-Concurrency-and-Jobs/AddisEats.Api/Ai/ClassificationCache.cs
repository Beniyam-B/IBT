using System.Collections.Concurrent;

namespace AddisEats.Api.Ai;

// A thread-safe cache. Only a success is ever put in it: caching a failure would multiply one bad answer by every repeat.
public class ClassificationCache
{
    private readonly ConcurrentDictionary<string, (Classification Value, DateTime ExpiresUtc)> _items = new();

    public bool TryGet(string key, out Classification? value)
    {
        if (_items.TryGetValue(key, out var item) && item.ExpiresUtc > DateTime.UtcNow) { value = item.Value; return true; }
        value = null;
        return false;
    }

    public void Set(string key, Classification value, TimeSpan ttl) => _items[key] = (value, DateTime.UtcNow + ttl);
    public void Clear() => _items.Clear();
}