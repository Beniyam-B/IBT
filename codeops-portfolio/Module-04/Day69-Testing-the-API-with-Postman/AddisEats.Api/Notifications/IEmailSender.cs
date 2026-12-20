namespace AddisEats.Api.Notifications;

// Both bodies are required by the type itself, so a plain-text part cannot be forgotten.
public record EmailMessage(string To, string Subject, string HtmlBody, string TextBody);

public interface IEmailSender
{
    // On success the result carries the provider's message id, so a bounce can be matched to the notification later.
    Task<SendResult> SendAsync(EmailMessage message, CancellationToken ct);
}