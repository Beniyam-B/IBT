using AddisEats.Api.Data;
using AddisEats.Api.Events;
using AddisEats.Api.Services.OrderServices;
using Microsoft.AspNetCore.SignalR;

namespace AddisEats.Api.Hubs;

// The hub is simply another destination for the event raised on Day 65. OrderService does not know it exists.
public class OrderHubNotifier(IHubContext<OrderHub> hub, IOrderService orders) : IEventHandler<OrderStatusChanged>
{
    public async Task HandleAsync(OrderStatusChanged e, CancellationToken ct)
    {
        var result = orders.GetById(e.OrderId);
        if (!result.IsSuccess || result.Value is null) return;
        var order = result.Value;

        var item = SeedData.MenuItems.FirstOrDefault(m => m.Id == order.MenuItemId);
        var area = SeedData.Restaurants.FirstOrDefault(r => r.Id == order.RestaurantId)?.Address ?? "";
        var sequence = e.OccurredUtc.Ticks;   // lets a client discard an update that arrives out of order

        // The customer sees the change. The restaurant also sees what to cook and where it goes, never a phone number.
        await hub.Clients.Group(OrderGroups.Customer(e.OrderId))
            .SendAsync(HubMethods.OrderStatusChanged, new CustomerStatusPush(e.OrderId, e.Status, e.OccurredUtc, sequence), ct);
        await hub.Clients.Group(OrderGroups.Restaurant(e.OrderId))
            .SendAsync(HubMethods.OrderStatusChanged, new RestaurantStatusPush(e.OrderId, e.Status, e.OccurredUtc, sequence, $"{order.Quantity} x {item?.Name ?? "item"}", area), ct);
    }
}