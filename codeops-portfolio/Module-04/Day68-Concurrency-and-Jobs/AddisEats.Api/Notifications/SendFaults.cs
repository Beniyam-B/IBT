namespace AddisEats.Api.Notifications;

// Development only: lets a test make the next N sends fail like a timeout. Nothing in production sets it.
public class SendFaults
{
    private int _failNext;
    public void Set(int count) => Interlocked.Exchange(ref _failNext, count);

    // Development only: makes every send take this long, like a slow provider.
    private int _latencyMs;
    public int LatencyMs => Volatile.Read(ref _latencyMs);
    public void SetLatency(int ms) => Volatile.Write(ref _latencyMs, ms);

    public bool TryConsume()
    {
        while (true)
        {
            var current = Volatile.Read(ref _failNext);
            if (current <= 0) return false;
            if (Interlocked.CompareExchange(ref _failNext, current - 1, current) == current) return true;
        }
    }
}