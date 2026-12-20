using System.Text.Json;
using AddisEats.Api.Common;

namespace AddisEats.Api.Ai;

public record AiClassification(string? Category, double? Confidence);

// The model's reply is a stranger's text. Four checks, in order, and every one catches something seen in the wild.
public static class ModelOutput
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    public static Result<Classification> Parse(string? raw)
    {
        // 1. it may be wrapped in a code fence, or start with "Sure! Here is the classification:"
        var json = ExtractJsonBlock(raw);
        if (json is null) return Unparseable();

        // 2. it may not be JSON at all, or a field may have the wrong type
        AiClassification? parsed;
        try { parsed = JsonSerializer.Deserialize<AiClassification>(json, Options); }
        catch (JsonException) { return Unparseable(); }
        if (parsed is null) return Unparseable();

        // 3. the category may not be one of ours: an unknown one becomes Other, so the complaint is still routed
        var category = ComplaintCategory.Other;
        var name = parsed.Category?.Trim();
        if (!string.IsNullOrEmpty(name) && !int.TryParse(name, out _)
            && Enum.TryParse<ComplaintCategory>(name, true, out var known) && Enum.IsDefined(known))
            category = known;

        // 4. the confidence may be missing or absurd
        var confidence = parsed.Confidence is { } v && !double.IsNaN(v) ? Math.Clamp(v, 0d, 1d) : 0d;

        return Result<Classification>.Ok(new Classification(category, confidence));
    }

    private static string? ExtractJsonBlock(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var start = raw.IndexOf('{');
        var end = raw.LastIndexOf('}');
        return start >= 0 && end > start ? raw[start..(end + 1)] : null;
    }

    // 502 is the honest status: our upstream dependency misbehaved, which is neither the caller's fault nor our logic failing
    private static Result<Classification> Unparseable() =>
        Result<Classification>.Fail(ErrorCatalogue.AiUnparseable, "Could not read the response.");
}