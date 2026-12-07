namespace AddisEats.Api.Events;

// An event states a fact that already happened. It never issues an instruction such as "send an email".
public abstract record DomainEvent
{
    public DateTime OccurredUtc { get; init; } = DateTime.UtcNow;
    public string? CorrelationId { get; init; }
}

public record OrderPlaced(int OrderId) : DomainEvent;
public record OrderStatusChanged(int OrderId, string PreviousStatus, string Status) : DomainEvent;
public record OrderCancelled(int OrderId, string PreviousStatus) : DomainEvent;
public record ComplaintRaised(int ComplaintId) : DomainEvent;

public interface IEventBus
{
    void Raise(DomainEvent e);
}

public interface IEventHandler<in TEvent> where TEvent : DomainEvent
{
    Task HandleAsync(TEvent e, CancellationToken ct);
}