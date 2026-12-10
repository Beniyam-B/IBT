using AddisEats.Api.Data;
using AddisEats.Api.Notifications;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

public partial class DebugNotificationsController
{
    // Sends the order-confirmed email through the dispatcher; the next `failures` attempts fail like a timeout.
    [HttpPost("send")]
    public async Task<IActionResult> Send(int orderId, int failures,
        [FromServices] NotificationDispatcher dispatcher, [FromServices] SendFaults faults, [FromServices] NotificationStore store, CancellationToken ct)
    {
        if (!Dev) return NotFound();
        var order = SeedData.Orders.FirstOrDefault(o => o.Id == orderId);
        var customer = order is null ? null : _users.FindByPhone(order.CustomerPhone);
        if (order is null || customer is null) return NotFound();

        var rendered = _renderer.RenderEmail("order-confirmed", "en", OrderMessageData.Build(order, customer));
        var content = new NotificationContent("Your Addis Eats order is confirmed", rendered.Html, rendered.Text);
        var recipient = new Recipient(customer.Id, customer.FullName, customer.Email, customer.Phone, customer.Role);

        faults.Set(failures);
        var outcome = await dispatcher.DispatchAsync("OrderPlaced", order.Id, "email", recipient, content, ct);
        faults.Set(0);

        var n = store.All().FirstOrDefault(x => x.IdempotencyKey == $"OrderPlaced:{order.Id}:{customer.Id}:email");
        return Ok(new { outcome = outcome.ToString(), attempts = n?.Attempts, status = n?.Status.ToString() });
    }

    [HttpGet("status")]
    public IActionResult Status([FromServices] NotificationStore store)
    {
        if (!Dev) return NotFound();
        var all = store.All();
        return Ok(new
        {
            total = all.Count,
            sent = all.Count(n => n.Status == NotificationStatus.Sent),
            deadLettered = store.DeadLetters().Count,
            items = all.Select(n => new { n.Kind, n.Channel, n.OrderId, status = n.Status.ToString(), n.Attempts, n.IdempotencyKey })
        });
    }

    [HttpPost("reset")]
    public IActionResult Reset([FromServices] NotificationStore store, [FromServices] SendFaults faults)
    {
        if (!Dev) return NotFound();
        store.Clear(); faults.Set(0);
        return NoContent();
    }
}