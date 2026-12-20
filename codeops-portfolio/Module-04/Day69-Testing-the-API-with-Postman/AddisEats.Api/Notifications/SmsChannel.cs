namespace AddisEats.Api.Notifications;

public class SmsChannel(ISmsSender sms) : INotificationChannel
{
    public string Name => "sms";
    public bool CanHandle(Recipient r) => PhoneNumbers.ToE164(r.Phone) is not null;

    public Task<SendResult> SendAsync(Notification n, CancellationToken ct)
    {
        var to = PhoneNumbers.ToE164(n.To);
        return to is null
            ? Task.FromResult(SendResult.Permanent("invalid phone number"))
            : sms.SendAsync(to, n.TextBody, ct);
    }
}