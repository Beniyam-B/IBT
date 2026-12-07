using AddisEats.Api.Notifications;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

public partial class DebugNotificationsController
{
    // Development only: makes the next `count` sends time out, to show that a slow provider never slows a request.
    [HttpPost("faults")]
    public IActionResult Faults(int count, [FromServices] SendFaults faults)
    {
        if (!Dev) return NotFound();
        faults.Set(count);
        return NoContent();
    }
}