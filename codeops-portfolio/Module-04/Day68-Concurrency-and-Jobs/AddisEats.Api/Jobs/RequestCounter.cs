using System.Runtime.CompilerServices;

namespace AddisEats.Api.Jobs;

// A singleton: every request shares this one instance, on many threads at once.
public class RequestCounter
{
    private long _count;

    [MethodImpl(MethodImplOptions.NoInlining)]
    public void Hit() => _count++;   // BROKEN-V1: read, add, write are three steps and two threads can interleave (exercise 6 fixes this)

    public long Value => Interlocked.Read(ref _count);
    public void Reset() => Interlocked.Exchange(ref _count, 0);
}