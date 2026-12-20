using AddisEats.Api.Data;
using AddisEats.Api.Notifications;
using Microsoft.AspNetCore.Mvc;

namespace AddisEats.Api.Controllers;

public partial class DebugNotificationsController
{
    [HttpGet("sms-preview")]
    public IActionResult SmsPreview(int orderId, string culture)
    {
        if (!Dev) return NotFound();
        var order = SeedData.Orders.FirstOrDefault(o => o.Id == orderId);
        var customer = order is null ? null : _users.FindByPhone(order.CustomerPhone);
        if (order is null || customer is null) return NotFound();

        var text = _renderer.RenderSms("order-confirmed", culture, OrderMessageData.Build(order, customer));
        var m = SmsMath.Measure(text);
        return Ok(new { text, characters = m.Characters, encoding = m.Encoding, segments = m.Segments });
    }
}