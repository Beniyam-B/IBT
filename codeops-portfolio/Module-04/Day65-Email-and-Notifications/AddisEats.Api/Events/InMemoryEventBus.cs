using System.Threading.Channels;

namespace AddisEats.Api.Events;

// Raising an event only writes to a queue, so the request that raised it never waits for a handler.
// Day 68 replaces this queue with real background jobs; whatever raises events stays exactly as it is.
public class InMemoryEventBus(IHttpContextAccessor http) : IEventBus
{
    private readonly Channel<DomainEvent> _channel = Channel.CreateUnbounded<DomainEvent>();

    public ChannelReader<DomainEvent> Reader => _channel.Reader;

    public void Raise(DomainEvent e)
    {
        // Best effort: carry the request's correlation id so handler logs can be matched to the request.
        var ctx = http.HttpContext;
        var cid = ctx?.Response.Headers["X-Correlation-Id"].FirstOrDefault() ?? ctx?.Request.Headers["X-Correlation-Id"].FirstOrDefault();
        _channel.Writer.TryWrite(e with { CorrelationId = cid });
    }
}