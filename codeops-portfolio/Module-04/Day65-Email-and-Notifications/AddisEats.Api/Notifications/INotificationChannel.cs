namespace AddisEats.Api.Notifications;

public record Recipient(int? UserId, string Name, string Email, string Phone, string Role);
public record NotificationContent(string Subject, string HtmlBody, string TextBody);
public enum DispatchOutcome { Sent, Duplicate, DeadLettered, NotApplicable }

public interface INotificationChannel
{
    string Name { get; }                                   // "email", "sms"
    bool CanHandle(Recipient r);                           // does the recipient have an address for this channel?
    Task<SendResult> SendAsync(Notification n, CancellationToken ct);
}