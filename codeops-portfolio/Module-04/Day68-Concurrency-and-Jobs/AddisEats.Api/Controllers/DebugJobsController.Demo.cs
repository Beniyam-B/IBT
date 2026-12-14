using AddisEats.Api.Jobs;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

public partial class DebugJobsController
{
    [HttpPost("demo-token")]
    public async Task<IActionResult> DemoToken([FromServices] IJobQueue jobs)
    {
        if (!Dev) return NotFound();
        await jobs.EnqueueAsync(new DemoJob(HttpContext.RequestAborted), CancellationToken.None);   // BUG-V1: hands the request's token to a job that outlives it
        return Accepted(new { queued = true });
    }
}