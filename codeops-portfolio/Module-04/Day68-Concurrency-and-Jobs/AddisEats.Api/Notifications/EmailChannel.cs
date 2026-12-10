namespace AddisEats.Api.Notifications;

public class EmailChannel(IEmailSender email) : INotificationChannel
{
    public string Name => "email";
    public bool CanHandle(Recipient r) => !string.IsNullOrWhiteSpace(r.Email);

    public Task<SendResult> SendAsync(Notification n, CancellationToken ct) =>
        email.SendAsync(new EmailMessage(n.To, n.Subject, n.HtmlBody, n.TextBody), ct);
}