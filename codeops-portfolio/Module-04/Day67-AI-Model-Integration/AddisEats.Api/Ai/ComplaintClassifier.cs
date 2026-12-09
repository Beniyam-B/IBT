using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace AddisEats.Api.Ai;

// Version 3: adds the feature flag (through the client). The redaction comes next.
public class ComplaintClassifier(IAiClient client, ClassificationCache cache, AiFlag flag, IOptionsMonitor<AiOptions> options, ILogger<ComplaintClassifier> log)
{
    public async Task<ClassificationOutcome> ClassifyAsync(string text, CancellationToken ct)
    {
        try
        {
            var key = "ai:complaint:" + Sha256Hex(text.Trim());
            if (cache.TryGet(key, out var hit) && hit is not null)
                return new ClassificationOutcome(hit.Category, hit.Confidence, Queues.For(hit.Category), "cache", text.Length);

            var result = await client.ClassifyComplaintAsync(text, ct);
            if (!result.IsSuccess)
            {
                log.LogWarning("Complaint classification failed ({Code}); using the default queue", result.Error!.Code);
                return Default(result.Error.Code, text.Length);
            }

            var c = result.Value!;
            cache.Set(key, c, TimeSpan.FromHours(options.CurrentValue.CacheHours));
            return new ClassificationOutcome(c.Category, c.Confidence, Queues.For(c.Category), flag.UseFake ? "fake" : "model", text.Length);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            log.LogError(ex, "Complaint classification threw {Type}; using the default queue", ex.GetType().Name);
            return Default("exception", text.Length);
        }
    }

    public static ClassificationOutcome Default(string reason, int sent) =>
        new(ComplaintCategory.Other, 0, Queues.General, "default:" + reason, sent);

    private static string Sha256Hex(string s) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s)));
}