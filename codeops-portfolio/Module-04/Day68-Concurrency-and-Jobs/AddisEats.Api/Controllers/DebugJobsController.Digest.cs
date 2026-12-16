using System.Globalization;
using AddisEats.Api.Jobs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace AddisEats.Api.Controllers;

public partial class DebugJobsController
{
    // enqueue today's digests now instead of waiting for 21:00
    [HttpPost("digest-now")]
    public async Task<IActionResult> DigestNow([FromServices] RestaurantDigestService digests, CancellationToken ct)
    {
        if (!Dev) return NotFound();
        return Ok(new { enqueued = await digests.EnqueueDigestsAsync(DateTime.UtcNow, ct) });
    }

    // when would the digest run next, if it were this moment (UTC, ISO 8601)?
    [HttpGet("next-digest")]
    public IActionResult NextDigest(string nowUtc, [FromServices] IOptions<JobOptions> options)
    {
        if (!Dev) return NotFound();
        var now = DateTime.Parse(nowUtc, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);
        var next = DigestSchedule.NextRunUtc(now, options.Value.DigestLocalHour);
        return Ok(new
        {
            nowUtc = now.ToString("u"),
            nowAddis = AddisEats.Api.Notifications.Formatting.ToAddis(now).ToString("yyyy-MM-dd HH:mm"),
            nextUtc = next.ToString("u"),
            nextAddis = AddisEats.Api.Notifications.Formatting.ToAddis(next).ToString("yyyy-MM-dd HH:mm")
        });
    }
}