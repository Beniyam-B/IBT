using AddisEats.Api.Ai;
using AddisEats.Api.Notifications;

namespace AddisEats.Api.Jobs;

// What the event handlers enqueue. The work happens in the worker, in its own scope.
public record NotifyJob(string Kind, int OrderId) : IJob
{
    public string Name => $"notify:{Kind}:{OrderId}";

    public Task RunAsync(IServiceProvider services, CancellationToken ct) =>
        services.GetRequiredService<OrderNotificationProcessor>().ProcessAsync(Kind, OrderId, ct);
}

public record ClassifyComplaintJob(int ComplaintId) : IJob
{
    public string Name => $"classify:{ComplaintId}";

    public async Task RunAsync(IServiceProvider services, CancellationToken ct)
    {
        var store = services.GetRequiredService<ComplaintStore>();
        var complaint = store.Find(ComplaintId);
        if (complaint is null) return;

        var outcome = await services.GetRequiredService<ComplaintClassifier>().ClassifyAsync(complaint.Text, ct);
        store.Apply(complaint.Id, outcome);
        services.GetRequiredService<ILoggerFactory>().CreateLogger("ClassifyComplaintJob")
            .LogInformation("Complaint {ComplaintId} routed to {Queue} (source {Source})", complaint.Id, outcome.Queue, outcome.Source);   // never the text
    }
}