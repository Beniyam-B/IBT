using System.Text.Json;
using AddisEats.Api.Common;

namespace AddisEats.Api.Ai;

public record AiClassification(string? Category, double? Confidence);

public static class ModelOutput
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNameCaseInsensitive = true };

    public static Result<Classification> Parse(string raw)
    {
        // NAIVE-V1: trusts the model completely (exercise 4 replaces this)
        var parsed = JsonSerializer.Deserialize<AiClassification>(raw, Options)!;
        var category = Enum.Parse<ComplaintCategory>(parsed.Category!, true);
        return Result<Classification>.Ok(new Classification(category, parsed.Confidence ?? 0));
    }
}