using AddisEats.Api.Events;
using AddisEats.Api.Jobs;

namespace AddisEats.Api.Ai;

// Only enqueues. Classifying a complaint can take seconds (retries, timeouts), so it runs in the worker,
// not in the single loop that delivers every event in the system.
public class ComplaintClassificationHandler(IJobQueue jobs) : IEventHandler<ComplaintRaised>
{
    public async Task HandleAsync(ComplaintRaised e, CancellationToken ct) =>
        await jobs.EnqueueAsync(new ClassifyComplaintJob(e.ComplaintId), ct);
}