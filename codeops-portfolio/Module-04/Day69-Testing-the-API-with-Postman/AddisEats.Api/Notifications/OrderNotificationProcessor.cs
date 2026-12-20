using AddisEats.Api.Auth;
using AddisEats.Api.Data;
using AddisEats.Api.Models;

namespace AddisEats.Api.Notifications;

// Turns "this happened to an order" into messages, following the matrix in the README. It runs inside a job,
// in the worker's own scope, never inside a request.
public class OrderNotificationProcessor(
    NotificationDispatcher dispatcher,
    TemplateRenderer renderer,
    UserStore users,
    PreferenceStore preferences,
    ILogger<OrderNotificationProcessor> log)
{
    // kind -> who is told, and on which channels. This is the README matrix.
    private static readonly Dictionary<string, (string Role, string[] Channels)[]> Matrix = new()
    {
        ["OrderPlaced"] = new[] { ("Customer", new[] { "email", "sms" }), ("Restaurant", new[] { "email" }) },
        ["OrderAccepted"] = new[] { ("Customer", new[] { "sms" }) },
        ["OrderOnTheWay"] = new[] { ("Customer", new[] { "sms" }) },
        ["OrderDelivered"] = new[] { ("Customer", new[] { "email" }) },
        ["OrderCancelled"] = new[] { ("Customer", new[] { "email" }), ("Restaurant", new[] { "email" }) }
    };

    public async Task ProcessAsync(string kind, int orderId, CancellationToken ct)
    {
        var order = SeedData.Orders.FirstOrDefault(o => o.Id == orderId);
        var customer = order is null ? null : users.FindByPhone(order.CustomerPhone);
        if (order is null || customer is null)
        {
            log.LogWarning("Notification {Kind}: order {OrderId} or its customer was not found", kind, orderId);
            return;
        }
        var owner = users.RestaurantOwner(order.RestaurantId);

        foreach (var (role, channels) in Matrix[kind])
        {
            var user = role == "Customer" ? customer : owner;
            if (user is null)
            {
                log.LogInformation("Notification {Kind} for order {OrderId}: no {Role} to tell", kind, orderId, role);
                continue;
            }

            var recipient = new Recipient(user.Id, user.FullName, user.Email, user.Phone, user.Role);
            var values = OrderMessageData.BuildFor(order, customer, user);

            foreach (var channel in channels)
            {
                if (!preferences.Allows(user.Id, kind, channel))
                {
                    log.LogInformation("Notification {Kind} for order {OrderId} via {Channel}: skipped, the recipient switched it off", kind, orderId, channel);
                    continue;
                }
                await dispatcher.DispatchAsync(kind, orderId, channel, recipient, ContentFor(kind, role, channel, values), ct);
            }
        }
    }

    private NotificationContent ContentFor(string kind, string role, string channel, Dictionary<string, string> values)
    {
        var template = (kind, role) switch
        {
            ("OrderPlaced", "Customer") => "order-confirmed",
            ("OrderPlaced", "Restaurant") => "order-new-restaurant",
            ("OrderAccepted", _) => "order-accepted",
            ("OrderOnTheWay", _) => "order-on-the-way",
            ("OrderDelivered", _) => "order-delivered",
            ("OrderCancelled", "Customer") => "order-cancelled",
            ("OrderCancelled", "Restaurant") => "order-cancelled-restaurant",
            _ => throw new InvalidOperationException($"No template for {kind} / {role}")
        };

        if (channel == "sms") return new NotificationContent("", "", renderer.RenderSms(template, "en", values));

        // Subject lines are generic on purpose: no name, amount or area. A subject shows on a lock screen.
        var subject = (kind, role) switch
        {
            ("OrderPlaced", "Customer") => "Your Addis Eats order is confirmed",
            ("OrderPlaced", "Restaurant") => "New order received",
            ("OrderDelivered", _) => "Your order was delivered",
            ("OrderCancelled", "Customer") => "Your order was cancelled",
            ("OrderCancelled", "Restaurant") => "An order was cancelled",
            _ => "Addis Eats order update"
        };
        var rendered = renderer.RenderEmail(template, "en", values);
        return new NotificationContent(subject, rendered.Html, rendered.Text);
    }
}