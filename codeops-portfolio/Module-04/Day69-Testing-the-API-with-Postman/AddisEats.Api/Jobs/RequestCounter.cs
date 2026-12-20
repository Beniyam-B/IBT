using System.Runtime.CompilerServices;

namespace AddisEats.Api.Jobs;

// A singleton: every request shares this one instance, on many threads at once.
public class RequestCounter
{
    private long _count;

    [MethodImpl(MethodImplOptions.NoInlining)]
    public void Hit() => Interlocked.Increment(ref _count);   // one atomic step: no other thread can slip in between the read and the write

    public long Value => Interlocked.Read(ref _count);
    public void Reset() => Interlocked.Exchange(ref _count, 0);
}