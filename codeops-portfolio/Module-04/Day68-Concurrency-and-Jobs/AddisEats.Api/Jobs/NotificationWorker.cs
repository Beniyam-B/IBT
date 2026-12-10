using AddisEats.Api.Services.OrderServices;

namespace AddisEats.Api.Jobs;

// FIRST ATTEMPT: a scoped service is asked for in the constructor of a singleton (exercise 3 fixes this).
public class NotificationWorker(JobQueue queue, IOrderService orders, ILogger<NotificationWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in queue.Reader.ReadAllAsync(stoppingToken))
        {
            _ = orders;
            await job.RunAsync(null!, stoppingToken);
        }
    }
}