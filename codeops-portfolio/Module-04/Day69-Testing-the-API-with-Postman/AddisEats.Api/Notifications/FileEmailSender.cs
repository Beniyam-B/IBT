using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace AddisEats.Api.Notifications;

// Development sender: writes each message as an .eml file that opens in a mail client.
// A real provider (Module 7) replaces this registration and nothing else.
public class FileEmailSender(IOptions<NotificationOptions> options, SendFaults faults) : IEmailSender
{
    private static readonly Regex Address = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);
    private readonly NotificationOptions _o = options.Value;

    public async Task<SendResult> SendAsync(EmailMessage m, CancellationToken ct)
    {
        if (faults.TryConsume()) return SendResult.Transient("simulated timeout");
        if (faults.LatencyMs > 0) await Task.Delay(faults.LatencyMs, ct);
        if (!Address.IsMatch(m.To ?? "")) return SendResult.Permanent("invalid address");
        if (string.IsNullOrWhiteSpace(m.HtmlBody) || string.IsNullOrWhiteSpace(m.TextBody))
            return SendResult.Permanent("both an HTML and a text body are required");

        const string nl = "\r\n";
        var messageId = $"<{Guid.NewGuid():N}@addiseats.example>";
        var boundary = "=_ae_" + Guid.NewGuid().ToString("N");

        var sb = new StringBuilder();
        sb.Append("From: ").Append(Clean.Header(_o.From)).Append(nl);
        sb.Append("Reply-To: ").Append(Clean.Header(_o.ReplyTo)).Append(nl);
        sb.Append("To: ").Append(Clean.Header(m.To)).Append(nl);
        sb.Append("Subject: ").Append(Clean.Header(m.Subject)).Append(nl);
        sb.Append("Date: ").Append(DateTimeOffset.UtcNow.ToString("R")).Append(nl);
        sb.Append("Message-ID: ").Append(messageId).Append(nl);
        sb.Append("MIME-Version: 1.0").Append(nl);
        sb.Append("Content-Type: multipart/alternative; boundary=\"").Append(boundary).Append('"').Append(nl).Append(nl);
        sb.Append("--").Append(boundary).Append(nl);
        sb.Append("Content-Type: text/plain; charset=utf-8").Append(nl).Append("Content-Transfer-Encoding: 8bit").Append(nl).Append(nl);
        sb.Append(m.TextBody).Append(nl);
        sb.Append("--").Append(boundary).Append(nl);
        sb.Append("Content-Type: text/html; charset=utf-8").Append(nl).Append("Content-Transfer-Encoding: 8bit").Append(nl).Append(nl);
        sb.Append(m.HtmlBody).Append(nl);
        sb.Append("--").Append(boundary).Append("--").Append(nl);

        var file = Path.Combine(_o.EnsureOutbox(), $"{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}-{Guid.NewGuid():N}.eml");
        await File.WriteAllTextAsync(file, sb.ToString(), new UTF8Encoding(false), ct);
        return SendResult.Success(messageId);
    }
}