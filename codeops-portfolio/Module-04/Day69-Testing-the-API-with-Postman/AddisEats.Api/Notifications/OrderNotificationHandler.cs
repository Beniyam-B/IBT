using AddisEats.Api.Events;
using AddisEats.Api.Jobs;

namespace AddisEats.Api.Notifications;

// The handler no longer sends anything. It only puts a job on the queue, which takes microseconds,
// so an event never waits behind an email provider and a slow provider never delays the next event.
public class OrderNotificationHandler(IJobQueue jobs)
    : IEventHandler<OrderPlaced>, IEventHandler<OrderStatusChanged>, IEventHandler<OrderCancelled>
{
    public Task HandleAsync(OrderPlaced e, CancellationToken ct) => Enqueue("OrderPlaced", e.OrderId, ct);

    public Task HandleAsync(OrderCancelled e, CancellationToken ct) => Enqueue("OrderCancelled", e.OrderId, ct);

    public Task HandleAsync(OrderStatusChanged e, CancellationToken ct) => e.Status switch
    {
        "Preparing" => Enqueue("OrderAccepted", e.OrderId, ct),
        "OnTheWay" => Enqueue("OrderOnTheWay", e.OrderId, ct),
        "Delivered" => Enqueue("OrderDelivered", e.OrderId, ct),
        _ => Task.CompletedTask
    };

    private async Task Enqueue(string kind, int orderId, CancellationToken ct) =>
        await jobs.EnqueueAsync(new NotifyJob(kind, orderId), ct);
}