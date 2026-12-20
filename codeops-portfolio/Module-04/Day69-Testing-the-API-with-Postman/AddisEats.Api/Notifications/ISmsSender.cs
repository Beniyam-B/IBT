using System.Text;
using Microsoft.Extensions.Options;

namespace AddisEats.Api.Notifications;

public interface ISmsSender
{
    Task<SendResult> SendAsync(string toE164, string body, CancellationToken ct);
}

// Development sender: writes each SMS as a text file in the outbox. Never sends a real message.
public class FileSmsSender(IOptions<NotificationOptions> options, SendFaults faults) : ISmsSender
{
    public async Task<SendResult> SendAsync(string toE164, string body, CancellationToken ct)
    {
        if (faults.TryConsume()) return SendResult.Transient("simulated timeout");
        if (faults.LatencyMs > 0) await Task.Delay(faults.LatencyMs, ct);
        if (string.IsNullOrWhiteSpace(body)) return SendResult.Permanent("empty message");

        var m = SmsMath.Measure(body);
        var id = "sms-" + Guid.NewGuid().ToString("N");
        var text = $"To: {toE164}\r\nCharacters: {m.Characters} ({m.Encoding}, {m.Segments} message(s))\r\n\r\n{body}\r\n";
        var file = Path.Combine(options.Value.EnsureOutbox(), $"{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}-{id}.sms.txt");
        await File.WriteAllTextAsync(file, text, new UTF8Encoding(false), ct);
        return SendResult.Success(id);
    }
}