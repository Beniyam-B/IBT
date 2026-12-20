using AddisEats.Api.Jobs;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

public partial class DebugJobsController
{
    // run one sweep now instead of waiting an hour
    [HttpPost("sweep-now")]
    public async Task<IActionResult> SweepNow([FromServices] OrphanedFileSweeper sweeper, CancellationToken ct)
    {
        if (!Dev) return NotFound();
        var deleted = await sweeper.SweepAsync(ct);
        return Ok(new { deleted });
    }

    // stop the application the way Ctrl+C does, so the test can time the shutdown
    [HttpPost("shutdown")]
    public IActionResult Shutdown([FromServices] IHostApplicationLifetime lifetime)
    {
        if (!Dev) return NotFound();
        lifetime.StopApplication();
        return Accepted();
    }
}