using Microsoft.Extensions.Options;

namespace AddisEats.Api.Notifications;

public class NotificationDispatcher(
    IEnumerable<INotificationChannel> channels,
    NotificationStore store,
    IOptions<NotificationOptions> options,
    ILogger<NotificationDispatcher> log)
{
    public async Task<DispatchOutcome> DispatchAsync(string kind, int orderId, string channelName, Recipient to, NotificationContent content, CancellationToken ct)
    {
        var channel = channels.FirstOrDefault(c => c.Name == channelName);
        if (channel is null || !channel.CanHandle(to))
        {
            log.LogInformation("Notification {Kind} for order {OrderId}: {Channel} skipped, recipient has no address for it", kind, orderId, channelName);
            return DispatchOutcome.NotApplicable;
        }

        // One idempotency key per notification: a retry, or the same event delivered twice, can never send a second message.
        var key = $"{kind}:{orderId}:{to.UserId}:{channelName}";
        var (n, isNew) = store.GetOrAdd(key, () => new Notification
        {
            Kind = kind, Channel = channelName, OrderId = orderId, RecipientUserId = to.UserId,
            To = channelName == "email" ? to.Email : to.Phone,
            Subject = content.Subject, HtmlBody = content.HtmlBody, TextBody = content.TextBody,
            IdempotencyKey = key
        });
        if (!isNew)
        {
            log.LogInformation("Notification {Kind} for order {OrderId} via {Channel} already handled ({Status}); not sending again", kind, orderId, channelName, n.Status);
            return DispatchOutcome.Duplicate;
        }

        var max = options.Value.MaxAttempts;
        for (var attempt = 1; attempt <= max; attempt++)
        {
            n.Attempts = attempt;
            SendResult result;
            try { result = await channel.SendAsync(n, ct); }
            catch (OperationCanceledException) { store.Remove(key); throw; }
            catch (Exception ex) { result = SendResult.Transient(ex.GetType().Name); }

            if (result.Ok)
            {
                n.Status = NotificationStatus.Sent; n.ProviderId = result.ProviderId; n.SentUtc = DateTime.UtcNow;
                log.LogInformation("Notification {Kind} for order {OrderId} via {Channel} sent on attempt {Attempt}", kind, orderId, channelName, attempt);
                return DispatchOutcome.Sent;
            }

            n.LastError = result.Error;
            if (result.Failure == SendFailure.Permanent)   // a bad address or bad credentials fail identically forever: stop now
            {
                n.Status = NotificationStatus.DeadLettered;
                log.LogError("Notification {Kind} for order {OrderId} via {Channel} failed permanently: {Error}", kind, orderId, channelName, result.Error);
                return DispatchOutcome.DeadLettered;
            }

            if (attempt == max) break;
            var wait = TimeSpan.FromSeconds(options.Value.RetryBaseSeconds * Math.Pow(2, attempt - 1));   // 1, 2, 4, 8 seconds
            log.LogWarning("Notification {Kind} for order {OrderId} via {Channel}: attempt {Attempt} failed ({Error}), retrying in {Seconds}s", kind, orderId, channelName, attempt, result.Error, wait.TotalSeconds);
            await Task.Delay(wait, ct);
        }

        n.Status = NotificationStatus.DeadLettered;   // capped: infinite retries hide problems
        log.LogError("Notification {Kind} for order {OrderId} via {Channel} moved to the dead-letter table after {Attempts} attempts", kind, orderId, channelName, max);
        return DispatchOutcome.DeadLettered;
    }
}