namespace AddisEats.Api.Ai;

// Version 1: sends the text as it is and uses the client's answer. Later exercises add caching, a flag and redaction.
public class ComplaintClassifier(IAiClient client, ILogger<ComplaintClassifier> log)
{
    public async Task<ClassificationOutcome> ClassifyAsync(string text, CancellationToken ct)
    {
        try
        {
            var result = await client.ClassifyComplaintAsync(text, ct);
            if (!result.IsSuccess)
            {
                log.LogWarning("Complaint classification failed ({Code}); using the default queue", result.Error!.Code);
                return Default(result.Error.Code, text.Length);
            }
            var c = result.Value!;
            return new ClassificationOutcome(c.Category, c.Confidence, Queues.For(c.Category), "model", text.Length);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            log.LogError(ex, "Complaint classification threw {Type}; using the default queue", ex.GetType().Name);
            return Default("exception", text.Length);
        }
    }

    // Anything unusable becomes "Other" in the default queue, so the feature fails without the customer noticing.
    public static ClassificationOutcome Default(string reason, int sent) =>
        new(ComplaintCategory.Other, 0, Queues.General, "default:" + reason, sent);
}