using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace AddisEats.Api.Ai;

// Redacts, then looks in the cache, then (only then) calls the model through the flagged client.
public class ComplaintClassifier(IAiClient client, ClassificationCache cache, AiFlag flag, IOptionsMonitor<AiOptions> options, ILogger<ComplaintClassifier> log)
{
    public async Task<ClassificationOutcome> ClassifyAsync(string text, CancellationToken ct)
    {
        var sent = text.Length;
        try
        {
            // nothing personal leaves the building: strip it first, and log how much changed (never the text)
            var clean = PersonalDataRedactor.Redact(text);
            sent = clean.Text.Length;
            log.LogInformation("Complaint prepared for the model: {LengthBefore} characters before redaction, {LengthAfter} after ({Redactions} item(s) removed)",
                text.Length, clean.Text.Length, clean.Count);

            // the key is a hash of what would be sent, so two customers writing "food was cold" cost one call
            var key = "ai:complaint:" + Sha256Hex(clean.Text.Trim());
            if (cache.TryGet(key, out var hit) && hit is not null)
                return new ClassificationOutcome(hit.Category, hit.Confidence, Queues.For(hit.Category), "cache", sent);

            var result = await client.ClassifyComplaintAsync(clean.Text, ct);
            if (!result.IsSuccess)
            {
                log.LogWarning("Complaint classification failed ({Code}); using the default queue", result.Error!.Code);
                return Default(result.Error.Code, sent);   // a failure is never cached
            }

            var c = result.Value!;
            cache.Set(key, c, TimeSpan.FromHours(options.CurrentValue.CacheHours));
            return new ClassificationOutcome(c.Category, c.Confidence, Queues.For(c.Category), flag.UseFake ? "fake" : "model", sent);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            log.LogError(ex, "Complaint classification threw {Type}; using the default queue", ex.GetType().Name);
            return Default("exception", sent);
        }
    }

    // Anything unusable becomes "Other" in the default queue, so the feature fails without the customer noticing.
    public static ClassificationOutcome Default(string reason, int sent) =>
        new(ComplaintCategory.Other, 0, Queues.General, "default:" + reason, sent);

    private static string Sha256Hex(string s) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s)));
}