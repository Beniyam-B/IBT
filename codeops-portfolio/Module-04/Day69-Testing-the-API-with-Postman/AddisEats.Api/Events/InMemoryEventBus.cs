using System.Threading.Channels;

namespace AddisEats.Api.Events;

// Raising an event only writes to a queue, so the request that raised it never waits for a handler.
// The queue is bounded: when it is full the event is dropped and logged, because a request must never block on it.
public class InMemoryEventBus(IHttpContextAccessor http, ILogger<InMemoryEventBus> log) : IEventBus
{
    private readonly Channel<DomainEvent> _channel = Channel.CreateBounded<DomainEvent>(
        new BoundedChannelOptions(1000) { FullMode = BoundedChannelFullMode.Wait });

    public ChannelReader<DomainEvent> Reader => _channel.Reader;

    public void Raise(DomainEvent e)
    {
        // Best effort: carry the request's correlation id so handler logs can be matched to the request.
        var ctx = http.HttpContext;
        var cid = ctx?.Response.Headers["X-Correlation-Id"].FirstOrDefault() ?? ctx?.Request.Headers["X-Correlation-Id"].FirstOrDefault();
        if (!_channel.Writer.TryWrite(e with { CorrelationId = cid }))
            log.LogError("The event queue is full: {EventType} was dropped", e.GetType().Name);
    }
}