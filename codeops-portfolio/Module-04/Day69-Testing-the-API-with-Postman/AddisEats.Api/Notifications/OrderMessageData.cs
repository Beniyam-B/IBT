using System.Globalization;
using AddisEats.Api.Data;
using AddisEats.Api.Models;

namespace AddisEats.Api.Notifications;

// The values a template receives, already formatted for Addis Ababa.
public static class OrderMessageData
{
    public static Dictionary<string, string> Build(Order order, User customer) => BuildFor(order, customer, customer);

    // `recipient` is who the message is addressed to (the customer, or the restaurant's owner).
    public static Dictionary<string, string> BuildFor(Order order, User customer, User recipient)
    {
        var restaurant = SeedData.Restaurants.FirstOrDefault(r => r.Id == order.RestaurantId);
        var item = SeedData.MenuItems.FirstOrDefault(m => m.Id == order.MenuItemId);
        return new Dictionary<string, string>
        {
            ["CustomerName"] = customer.FullName,
            ["RecipientName"] = recipient.FullName,
            ["OrderRef"] = Formatting.Reference(order.Id, order.PlacedOn),
            ["RestaurantName"] = restaurant?.Name ?? "Addis Eats restaurant",
            ["Area"] = restaurant?.Address ?? "",
            ["ItemName"] = item?.Name ?? "item",
            ["Quantity"] = order.Quantity.ToString(CultureInfo.InvariantCulture),
            ["TotalEtb"] = Formatting.Etb(order.TotalEtb),
            ["PlacedAt"] = Formatting.When(order.PlacedOn)
        };
    }
}