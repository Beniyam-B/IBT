namespace AddisEats.Api.Ai;

// Counters for cost and for tests. Interlocked, because many requests share this singleton.
public class AiUsage
{
    private long _calls, _promptTokens, _completionTokens, _personalDataSeen;

    public void RecordCall() => Interlocked.Increment(ref _calls);
    public void RecordTokens(int prompt, int completion) { Interlocked.Add(ref _promptTokens, prompt); Interlocked.Add(ref _completionTokens, completion); }
    public void RecordPersonalDataSeen() => Interlocked.Increment(ref _personalDataSeen);

    public long Calls => Interlocked.Read(ref _calls);
    public long PromptTokens => Interlocked.Read(ref _promptTokens);
    public long CompletionTokens => Interlocked.Read(ref _completionTokens);
    public long PersonalDataSeen => Interlocked.Read(ref _personalDataSeen);
}