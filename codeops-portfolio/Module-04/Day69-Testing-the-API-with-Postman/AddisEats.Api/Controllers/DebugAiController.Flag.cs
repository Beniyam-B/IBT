using AddisEats.Api.Ai;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

public partial class DebugAiController
{
    // flip the feature flag and the fake-client switch at runtime
    [HttpPost("flag")]
    public IActionResult Flag(bool enabled, bool fake, [FromServices] AiFlag flag)
    {
        if (!Dev) return NotFound();
        flag.SetEnabled(enabled);
        flag.SetFake(fake);
        return Ok(new { enabled = flag.Enabled, useFake = flag.UseFake });
    }
}