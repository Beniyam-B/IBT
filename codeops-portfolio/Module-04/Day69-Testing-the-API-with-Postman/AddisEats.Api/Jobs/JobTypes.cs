using System.Collections.Concurrent;
using System.Threading.Channels;

namespace AddisEats.Api.Jobs;

public interface IJob
{
    string Name { get; }
    Task RunAsync(IServiceProvider services, CancellationToken ct);
}

public interface IJobQueue
{
    ValueTask EnqueueAsync(IJob job, CancellationToken ct);
    int Pending { get; }
}

// Bounded: an unbounded queue is a memory leak waiting for a traffic spike. When it is full, the producer waits (backpressure).
public class JobQueue : IJobQueue
{
    private readonly Channel<IJob> _channel = Channel.CreateBounded<IJob>(
        new BoundedChannelOptions(1000) { FullMode = BoundedChannelFullMode.Wait, SingleReader = false });

    public ChannelReader<IJob> Reader => _channel.Reader;
    public int Pending => _channel.Reader.Count;
    public ValueTask EnqueueAsync(IJob job, CancellationToken ct) => _channel.Writer.WriteAsync(job, ct);
}

public class JobOptions
{
    public const string SectionName = "Jobs";
    public int MaxConcurrent { get; set; } = 4;          // how many jobs run at once
    public double SweepEveryMinutes { get; set; } = 60;
    public double SweepGraceMinutes { get; set; } = 60;  // a file younger than this may be mid-upload
    public int DigestLocalHour { get; set; } = 21;       // Addis Ababa time
}

// Counters for the worker, shared by many threads: Interlocked, never a plain ++.
public class JobStats
{
    private long _started, _ok, _failed, _cancelled;
    private readonly ConcurrentQueue<string> _recent = new();

    public void MarkStarted() => Interlocked.Increment(ref _started);
    public void MarkOk() => Interlocked.Increment(ref _ok);
    public void MarkFailed() => Interlocked.Increment(ref _failed);
    public void MarkCancelled() => Interlocked.Increment(ref _cancelled);

    public long Started => Interlocked.Read(ref _started);
    public long Ok => Interlocked.Read(ref _ok);
    public long Failed => Interlocked.Read(ref _failed);
    public long Cancelled => Interlocked.Read(ref _cancelled);

    public void Note(string line)
    {
        _recent.Enqueue(DateTime.UtcNow.ToString("HH:mm:ss.fff") + " " + line);
        while (_recent.Count > 40 && _recent.TryDequeue(out _)) { }
    }

    public IReadOnlyList<string> Recent() => _recent.ToList();
}