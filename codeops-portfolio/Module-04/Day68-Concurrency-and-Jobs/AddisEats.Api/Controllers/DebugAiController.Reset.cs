using AddisEats.Api.Ai;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

public partial class DebugAiController
{
    // forget cached answers and scripted failures, so a test starts clean
    [HttpPost("reset")]
    public IActionResult Reset([FromServices] ClassificationCache cache)
    {
        if (!Dev) return NotFound();
        cache.Clear();
        _standin.SetFault(0, 0, 0, 0);
        return NoContent();
    }
}