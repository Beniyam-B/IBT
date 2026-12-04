using AddisEats.Api.Data;
using AddisEats.Api.Models;

namespace AddisEats.Api.Notifications;

// The values a template receives. Version 1: raw values (exercise 5 formats them).
public static class OrderMessageData
{
    public static Dictionary<string, string> Build(Order order, User customer)
    {
        var restaurant = SeedData.Restaurants.FirstOrDefault(r => r.Id == order.RestaurantId)?.Name ?? "Addis Eats restaurant";
        return new Dictionary<string, string>
        {
            ["CustomerName"] = customer.FullName,
            ["OrderRef"] = "AE-" + order.Id,
            ["RestaurantName"] = restaurant,
            ["TotalEtb"] = order.TotalEtb.ToString(),
            ["PlacedAt"] = order.PlacedOn.ToString("o")
        };
    }
}