using AddisEats.Api.Data;
using AddisEats.Api.Models;

namespace AddisEats.Api.Notifications;

// The values a template receives, already formatted for Addis Ababa.
public static class OrderMessageData
{
    public static Dictionary<string, string> Build(Order order, User customer)
    {
        var restaurant = SeedData.Restaurants.FirstOrDefault(r => r.Id == order.RestaurantId)?.Name ?? "Addis Eats restaurant";
        return new Dictionary<string, string>
        {
            ["CustomerName"] = customer.FullName,
            ["OrderRef"] = Formatting.Reference(order.Id, order.PlacedOn),
            ["RestaurantName"] = restaurant,
            ["TotalEtb"] = Formatting.Etb(order.TotalEtb),
            ["PlacedAt"] = Formatting.When(order.PlacedOn)
        };
    }
}