using Microsoft.Extensions.Options;

namespace AddisEats.Api.Jobs;

// A hosted service is a singleton and lives for the whole process. Anything scoped (the DbContext in Module 5,
// the order service today) is created per job from a scope that this worker opens and disposes.
public class NotificationWorker(JobQueue queue, IServiceScopeFactory scopes, IOptions<JobOptions> options, JobStats stats, ILogger<NotificationWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stopping)
    {
        try
        {
            // a bounded number of jobs at once: they are slow, not CPU-heavy, so await is right and Parallel.For would not be
            await Parallel.ForEachAsync(
                queue.Reader.ReadAllAsync(stopping),
                new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, options.Value.MaxConcurrent), CancellationToken = stopping },
                async (job, ct) => await RunOneAsync(job, ct));
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested) { }
    }

    private async Task RunOneAsync(IJob job, CancellationToken ct)
    {
        using var scope = scopes.CreateScope();   // its scoped services live and die with this one job
        stats.MarkStarted();
        try
        {
            await job.RunAsync(scope.ServiceProvider, ct);   // ct is the host's stopping token, not a request's
            stats.MarkOk();
            stats.Note("ok " + job.Name);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            stats.MarkCancelled();
            stats.Note("cancelled " + job.Name);
            throw;
        }
        catch (Exception ex)
        {
            stats.MarkFailed();
            stats.Note("FAILED " + job.Name + ": " + ex.GetType().Name);
            log.LogError(ex, "Job {Job} failed", job.Name);   // one bad job never stops the worker
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        log.LogInformation("Job worker stopping with {Pending} job(s) still queued; they are lost with the process", queue.Pending);
        await base.StopAsync(cancellationToken);
    }
}