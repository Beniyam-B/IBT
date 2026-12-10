using System.Collections.Concurrent;

namespace AddisEats.Api.Notifications;

public class PreferenceStore
{
    // Transactional messages are not optional: a customer cannot decline the receipt for an order they just placed.
    public static readonly string[] Transactional = { "OrderPlaced", "OrderCancelled", "PaymentFailed" };
    public static readonly string[] Optional = { "OrderAccepted", "OrderOnTheWay", "OrderDelivered" };

    private readonly ConcurrentDictionary<(int UserId, string Kind), (bool Email, bool Sms)> _rows = new();

    public (bool Email, bool Sms) Get(int userId, string kind) =>
        _rows.TryGetValue((userId, kind), out var p) ? p : (true, true);

    public void Set(int userId, string kind, bool email, bool sms) => _rows[(userId, kind)] = (email, sms);

    public bool Allows(int userId, string kind, string channel)
    {
        if (Transactional.Contains(kind)) return true;
        var p = Get(userId, kind);
        return channel switch { "email" => p.Email, "sms" => p.Sms, _ => true };
    }
}