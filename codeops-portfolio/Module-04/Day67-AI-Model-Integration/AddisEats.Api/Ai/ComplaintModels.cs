namespace AddisEats.Api.Ai;

// The six things a complaint can be about. "Other" is where anything unusable goes, so a bad answer has somewhere to land.
public enum ComplaintCategory { Late, MissingItem, FoodQuality, Payment, Courier, Other }

public record Classification(ComplaintCategory Category, double Confidence);

public record ClassificationOutcome(ComplaintCategory Category, double Confidence, string Queue, string Source, int SentLength);

public static class Queues
{
    public const string General = "General support";   // where a complaint goes when the model cannot help

    public static string For(ComplaintCategory c) => c switch
    {
        ComplaintCategory.Late => "Delivery",
        ComplaintCategory.MissingItem => "Orders",
        ComplaintCategory.FoodQuality => "Kitchen quality",
        ComplaintCategory.Payment => "Payments",
        ComplaintCategory.Courier => "Couriers",
        _ => General
    };
}

public class Complaint
{
    public int Id { get; init; }
    public int OrderId { get; init; }
    public int? UserId { get; init; }
    public string Text { get; init; } = "";
    public DateTime CreatedUtc { get; init; } = DateTime.UtcNow;
    public string Queue { get; set; } = "Unclassified";
    public ComplaintCategory? Category { get; set; }
    public double? Confidence { get; set; }
    public string Source { get; set; } = "pending";
    public int OriginalLength { get; set; }
    public int SentLength { get; set; }
}

public record ComplaintView(int Id, int OrderId, string Queue, string? Category, double? Confidence, string Source, int OriginalLength, int SentLength);

// In memory until Module 5 gives us a database. Everything is guarded by one lock.
public class ComplaintStore
{
    private readonly object _gate = new();
    private readonly List<Complaint> _all = new();
    private int _next = 1;

    public Complaint Add(int orderId, int? userId, string text)
    {
        lock (_gate)
        {
            var c = new Complaint { Id = _next++, OrderId = orderId, UserId = userId, Text = text, OriginalLength = text.Length };
            _all.Add(c);
            return c;
        }
    }

    public Complaint? Find(int id) { lock (_gate) return _all.FirstOrDefault(c => c.Id == id); }

    public void Apply(int id, ClassificationOutcome o)
    {
        lock (_gate)
        {
            var c = _all.FirstOrDefault(x => x.Id == id);
            if (c is null) return;
            c.Category = o.Category; c.Confidence = o.Confidence; c.Queue = o.Queue; c.Source = o.Source; c.SentLength = o.SentLength;
        }
    }

    // never includes the complaint text
    public IReadOnlyList<ComplaintView> Views()
    {
        lock (_gate)
            return _all.Select(c => new ComplaintView(c.Id, c.OrderId, c.Queue, c.Category?.ToString(), c.Confidence, c.Source, c.OriginalLength, c.SentLength)).ToList();
    }
}