using AddisEats.Api.Common;

namespace AddisEats.Api.Ai;

// Every AI call goes through here, so one flag disables all of them. The core (ordering, paying, delivery) never calls it.
public class FeatureFlaggedAiClient(HostedAiClient hosted, FakeAiClient fake, AiFlag flag) : IAiClient
{
    public Task<Result<Classification>> ClassifyComplaintAsync(string text, CancellationToken ct)
    {
        if (!flag.Enabled)
            return Task.FromResult(Result<Classification>.Fail(ErrorCatalogue.AiDisabled, "AI features are switched off."));
        return flag.UseFake ? fake.ClassifyComplaintAsync(text, ct) : hosted.ClassifyComplaintAsync(text, ct);
    }
}