using AddisEats.Api.Common;

namespace AddisEats.Api.Ai;

// A domain method, never "SendPrompt": the prompt is an implementation detail.
// The interface promises one of six enum values, and everything in ModelOutput exists to keep that promise.
public interface IAiClient
{
    Task<Result<Classification>> ClassifyComplaintAsync(string text, CancellationToken ct);
}