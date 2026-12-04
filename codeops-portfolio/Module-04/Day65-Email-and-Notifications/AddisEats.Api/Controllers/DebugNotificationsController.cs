using AddisEats.Api.Auth;
using AddisEats.Api.Data;
using AddisEats.Api.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

// Development only. Used to produce test evidence; returns 404 everywhere else and is not in Swagger.
[ApiController]
[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = true)]
[Route("api/v1/debug/notifications")]
public partial class DebugNotificationsController : ControllerBase
{
    private readonly IWebHostEnvironment _env;
    private readonly UserStore _users;
    private readonly TemplateRenderer _renderer;

    public DebugNotificationsController(IWebHostEnvironment env, UserStore users, TemplateRenderer renderer)
    {
        _env = env; _users = users; _renderer = renderer;
    }

    private bool Dev => _env.IsDevelopment();

    // Renders the order-confirmed email for an order's customer and writes it to the outbox.
    [HttpPost("preview")]
    public async Task<IActionResult> Preview(int orderId, [FromServices] IEmailSender email, CancellationToken ct)
    {
        if (!Dev) return NotFound();
        var order = SeedData.Orders.FirstOrDefault(o => o.Id == orderId);
        var customer = order is null ? null : _users.FindByPhone(order.CustomerPhone);
        if (order is null || customer is null) return NotFound();

        var rendered = _renderer.RenderEmail("order-confirmed", "en", OrderMessageData.Build(order, customer));
        var result = await email.SendAsync(new EmailMessage(customer.Email, "Your Addis Eats order is confirmed", rendered.Html, rendered.Text), ct);
        return Ok(new { sent = result.Ok, html = rendered.Html, text = rendered.Text });
    }
}