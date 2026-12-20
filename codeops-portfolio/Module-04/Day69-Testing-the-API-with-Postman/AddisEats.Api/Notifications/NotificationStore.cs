namespace AddisEats.Api.Notifications;

public class NotificationStore
{
    private readonly object _gate = new();
    private readonly Dictionary<string, Notification> _byKey = new();

    // The idempotency check: the key either creates the row or finds the one that already exists.
    public (Notification Notification, bool IsNew) GetOrAdd(string key, Func<Notification> create)
    {
        lock (_gate)
        {
            if (_byKey.TryGetValue(key, out var existing)) return (existing, false);
            var created = create();
            _byKey[key] = created;
            return (created, true);
        }
    }

    public void Remove(string key) { lock (_gate) _byKey.Remove(key); }
    public void Clear() { lock (_gate) _byKey.Clear(); }

    public IReadOnlyList<Notification> All()
    {
        lock (_gate) return _byKey.Values.OrderBy(n => n.CreatedUtc).ToList();
    }

    // The dead-letter table: what a human needs to look at.
    public IReadOnlyList<Notification> DeadLetters() => All().Where(n => n.Status == NotificationStatus.DeadLettered).ToList();
}