namespace AddisEats.Api.Ai;

public class AiOptions
{
    public const string SectionName = "Ai";

    public bool Enabled { get; set; } = true;        // the feature flag: false switches every AI call off
    public bool UseFake { get; set; } = false;       // true swaps in the fake client (no network, no bill)
    public string BaseUrl { get; set; } = "";        // an OpenAI-compatible endpoint, ending with a slash, e.g. https://api.groq.com/openai/v1/
    public string ApiKey { get; set; } = "";         // from user secrets only: dotnet user-secrets set "Ai:ApiKey" "..."
    public string Model { get; set; } = "small-fast-model";
    public int TimeoutSeconds { get; set; } = 10;    // never the 100-second default
    public int MaxAttempts { get; set; } = 3;        // three ten-second attempts is already thirty seconds and three bills
    public double RetryBaseSeconds { get; set; } = 1;
    public int MaxTokens { get; set; } = 60;         // a classification needs a word; this caps what a runaway reply can charge
    public int CacheHours { get; set; } = 24;
}