using AddisEats.Api.Common;

namespace AddisEats.Api.Ai;

// No network, no bill, and the same answer every time: what tests and a switched-off model need (Day 69 uses it).
public class FakeAiClient : IAiClient
{
    public Task<Result<Classification>> ClassifyComplaintAsync(string text, CancellationToken ct) =>
        Task.FromResult(Result<Classification>.Ok(KeywordClassifier.Classify(text)));
}