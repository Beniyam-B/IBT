using System.Diagnostics;
using AddisEats.Api.Jobs;
using AddisEats.Api.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

// Development only: tools to produce test evidence. Returns 404 everywhere else and is not in Swagger.
[ApiController]
[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = true)]
[Route("api/v1/debug/jobs")]
public partial class DebugJobsController : ControllerBase
{
    private readonly IWebHostEnvironment _env;
    private readonly JobQueue _queue;
    private readonly JobStats _stats;

    public DebugJobsController(IWebHostEnvironment env, JobQueue queue, JobStats stats)
    {
        _env = env; _queue = queue; _stats = stats;
    }

    private bool Dev => _env.IsDevelopment();

    // make every email and SMS send take this long, like a slow provider
    [HttpPost("latency")]
    public IActionResult Latency(int ms, [FromServices] SendFaults faults)
    {
        if (!Dev) return NotFound();
        faults.SetLatency(ms);
        return NoContent();
    }

    // The BEFORE: the notification work done inside the request, as a design with no queue would do it.
    [HttpPost("notify-inline")]
    public async Task<IActionResult> NotifyInline(int orderId, [FromServices] OrderNotificationProcessor processor, CancellationToken ct)
    {
        if (!Dev) return NotFound();
        var sw = Stopwatch.StartNew();
        await processor.ProcessAsync("OrderPlaced", orderId, ct);
        return Ok(new { elapsedMs = sw.ElapsedMilliseconds });
    }

    [HttpGet("status")]
    public IActionResult Status()
    {
        if (!Dev) return NotFound();
        return Ok(new { pending = _queue.Pending, started = _stats.Started, ok = _stats.Ok, failed = _stats.Failed, cancelled = _stats.Cancelled, recent = _stats.Recent() });
    }
}