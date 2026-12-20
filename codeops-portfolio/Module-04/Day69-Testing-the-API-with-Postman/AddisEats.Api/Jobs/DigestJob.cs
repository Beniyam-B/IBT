using System.Globalization;
using AddisEats.Api.Auth;
using AddisEats.Api.Data;
using AddisEats.Api.Models;
using AddisEats.Api.Notifications;

namespace AddisEats.Api.Jobs;

// One restaurant's summary of the orders it delivered. One job per restaurant, so one failing never stops the others.
public record DigestJob(int RestaurantId, int DateKey, DateTime WindowStartUtc, DateTime WindowEndUtc) : IJob
{
    public string Name => $"digest:{RestaurantId}:{DateKey}";

    public async Task RunAsync(IServiceProvider services, CancellationToken ct)
    {
        var owner = services.GetRequiredService<UserStore>().RestaurantOwner(RestaurantId);
        if (owner is null) return;

        List<Order> snapshot;
        for (var attempt = 0; ; attempt++)
        {
            try { snapshot = SeedData.Orders.ToList(); break; }   // the shared list is changed by OrderService under its own private lock
            catch (InvalidOperationException) when (attempt < 3) { await Task.Delay(50, ct); }
        }

        var delivered = snapshot
            .Where(o => o.RestaurantId == RestaurantId && o.Status == OrderStatus.Delivered && o.PlacedOn >= WindowStartUtc && o.PlacedOn < WindowEndUtc)
            .ToList();
        if (delivered.Count == 0) return;   // a digest of nothing is noise

        var values = new Dictionary<string, string>
        {
            ["RecipientName"] = owner.FullName,
            ["Count"] = delivered.Count.ToString(CultureInfo.InvariantCulture),
            ["TotalEtb"] = Formatting.Etb(delivered.Sum(o => o.TotalEtb)),
            ["Date"] = Formatting.ToAddis(WindowEndUtc).ToString("d MMMM yyyy", CultureInfo.InvariantCulture)
        };
        var rendered = services.GetRequiredService<TemplateRenderer>().RenderEmail("restaurant-digest", "en", values);

        // the notification dispatcher is idempotent, and its key includes the date: running a digest twice sends one
        await services.GetRequiredService<NotificationDispatcher>().DispatchAsync(
            "RestaurantDigest", DateKey, "email",
            new Recipient(owner.Id, owner.FullName, owner.Email, owner.Phone, owner.Role),
            new NotificationContent("Your daily Addis Eats summary", rendered.Html, rendered.Text), ct);
    }
}