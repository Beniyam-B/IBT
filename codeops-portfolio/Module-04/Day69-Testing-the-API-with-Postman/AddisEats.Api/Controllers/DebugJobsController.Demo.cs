using AddisEats.Api.Jobs;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

public partial class DebugJobsController
{
    [HttpPost("demo-token")]
    public async Task<IActionResult> DemoToken([FromServices] IJobQueue jobs)
    {
        if (!Dev) return NotFound();
        await jobs.EnqueueAsync(new DemoJob(), CancellationToken.None);   // nothing from the request travels with the job
        return Accepted(new { queued = true });
    }
}