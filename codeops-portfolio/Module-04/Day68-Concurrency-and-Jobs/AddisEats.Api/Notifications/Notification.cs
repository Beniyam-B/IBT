namespace AddisEats.Api.Notifications;

public enum NotificationStatus { Pending, Sent, DeadLettered }

// One row per notification. In memory until Module 5 gives us a database.
public class Notification
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Kind { get; init; } = "";
    public string Channel { get; init; } = "";
    public int OrderId { get; init; }
    public int? RecipientUserId { get; init; }
    public string To { get; init; } = "";       // an address or phone number: held in memory only, never logged
    public string Subject { get; init; } = "";
    public string HtmlBody { get; init; } = "";
    public string TextBody { get; init; } = "";
    public string IdempotencyKey { get; init; } = "";
    public NotificationStatus Status { get; set; } = NotificationStatus.Pending;
    public int Attempts { get; set; }
    public string? ProviderId { get; set; }
    public string? LastError { get; set; }
    public DateTime CreatedUtc { get; } = DateTime.UtcNow;
    public DateTime? SentUtc { get; set; }
}