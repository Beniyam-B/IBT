using System.Globalization;
using AddisEats.Api.Data;
using AddisEats.Api.Notifications;
using Microsoft.Extensions.Options;

namespace AddisEats.Api.Jobs;

// A scheduled job: sleeps until 21:00 in Addis Ababa, then puts one digest job per restaurant on the queue.
public class RestaurantDigestService(JobQueue queue, IOptions<JobOptions> options, ILogger<RestaurantDigestService> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stopping)
    {
        while (!stopping.IsCancellationRequested)
        {
            var next = DigestSchedule.NextRunUtc(DateTime.UtcNow, options.Value.DigestLocalHour);
            var wait = next - DateTime.UtcNow;
            log.LogInformation("Next restaurant digest at {NextUtc:u} (in {Hours:F1} hours)", next, wait.TotalHours);

            try { await Task.Delay(wait, stopping); }
            catch (OperationCanceledException) { break; }

            try { await EnqueueDigestsAsync(DateTime.UtcNow, stopping); }
            catch (OperationCanceledException) { break; }
            catch (Exception ex) { log.LogError(ex, "Enqueuing the digests failed; trying again tomorrow"); }
        }
    }

    public async Task<int> EnqueueDigestsAsync(DateTime nowUtc, CancellationToken ct)
    {
        var dateKey = int.Parse(Formatting.ToAddis(nowUtc).ToString("yyyyMMdd", CultureInfo.InvariantCulture));
        var start = nowUtc.AddHours(-24);
        var count = 0;
        foreach (var restaurant in SeedData.Restaurants.ToList())
        {
            await queue.EnqueueAsync(new DigestJob(restaurant.Id, dateKey, start, nowUtc), ct);
            count++;
        }
        return count;
    }
}