using AddisEats.Api.Events;

namespace AddisEats.Api.Ai;

// Runs after the response: the complaint is already stored and the customer has their 201.
public class ComplaintClassificationHandler(ComplaintStore store, ComplaintClassifier classifier, ILogger<ComplaintClassificationHandler> log) : IEventHandler<ComplaintRaised>
{
    public async Task HandleAsync(ComplaintRaised e, CancellationToken ct)
    {
        var complaint = store.Find(e.ComplaintId);
        if (complaint is null) return;

        var outcome = await classifier.ClassifyAsync(complaint.Text, ct);
        store.Apply(complaint.Id, outcome);
        log.LogInformation("Complaint {ComplaintId} routed to {Queue} (source {Source})", complaint.Id, outcome.Queue, outcome.Source);   // never the text
    }
}