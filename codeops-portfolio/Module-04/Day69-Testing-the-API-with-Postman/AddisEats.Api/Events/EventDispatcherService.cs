namespace AddisEats.Api.Events;

// Reads raised events and runs every handler registered for that event type, each in its own try/catch:
// one failing handler never stops the others.
public class EventDispatcherService(InMemoryEventBus bus, IServiceScopeFactory scopes, ILogger<EventDispatcherService> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var e in bus.Reader.ReadAllAsync(stoppingToken))
        {
            using var scope = scopes.CreateScope();
            using var logScope = log.BeginScope(new Dictionary<string, object?> { ["CorrelationId"] = e.CorrelationId });

            var handlerType = typeof(IEventHandler<>).MakeGenericType(e.GetType());

            foreach (var handler in scope.ServiceProvider.GetServices(handlerType).OfType<object>())
            {
                try
                {
                    await ((dynamic)handler).HandleAsync((dynamic)e, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    log.LogError(ex, "A handler for {EventType} failed", e.GetType().Name);
                }
            }
        }
    }
}