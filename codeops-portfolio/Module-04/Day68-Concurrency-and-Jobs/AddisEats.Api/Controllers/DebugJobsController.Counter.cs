using AddisEats.Api.Jobs;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

public partial class DebugJobsController
{
    // one request adds `times` to the shared counter
    [HttpPost("counter/hit")]
    public IActionResult CounterHit(int times, [FromServices] RequestCounter counter)
    {
        if (!Dev) return NotFound();
        for (var i = 0; i < times; i++) counter.Hit();
        return NoContent();
    }

    [HttpGet("counter")]
    public IActionResult CounterValue([FromServices] RequestCounter counter)
    {
        if (!Dev) return NotFound();
        return Ok(new { value = counter.Value });
    }

    [HttpPost("counter/reset")]
    public IActionResult CounterReset([FromServices] RequestCounter counter)
    {
        if (!Dev) return NotFound();
        counter.Reset();
        return NoContent();
    }
}