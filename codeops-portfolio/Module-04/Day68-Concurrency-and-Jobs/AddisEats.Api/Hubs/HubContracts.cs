namespace AddisEats.Api.Hubs;

// Method names are strings on both sides and nothing checks that they match, so they live in one place.
public static class HubMethods
{
    public const string Watch = "Watch";                                   // client -> server
    public const string OrderStatusChanged = "OrderStatusChanged";         // server -> client
}

// Three roles need different data, so they are different groups: never one broadcast with fields to ignore.
public static class OrderGroups
{
    public static string Customer(int orderId) => $"order-{orderId}-customer";
    public static string Restaurant(int orderId) => $"order-{orderId}-restaurant";
}

// What is pushed is a change, not a record: the new status and the id. Detail is fetched over HTTP, where it is authorized.
public record CustomerStatusPush(int OrderId, string Status, DateTime ChangedAtUtc, long Sequence);
public record RestaurantStatusPush(int OrderId, string Status, DateTime ChangedAtUtc, long Sequence, string Items, string Area);