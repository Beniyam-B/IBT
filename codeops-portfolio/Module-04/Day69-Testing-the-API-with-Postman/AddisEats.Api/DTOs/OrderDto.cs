using AddisEats.Api.Models;

namespace AddisEats.Api.DTOs;

/// <summary>An order, as clients see it.</summary>
public class OrderDto
{
    public OrderDto(int id, int restaurantId, int menuItemId, int quantity, decimal totalEtb,
        OrderStatus status, DateTime placedOn, string customerPhone, DateTime? scheduledFor)
    {
        Id = id;
        RestaurantId = restaurantId;
        MenuItemId = menuItemId;
        Quantity = quantity;
        TotalEtb = totalEtb;
        Status = status;
        PlacedOn = placedOn;
        CustomerPhone = customerPhone;
        ScheduledFor = scheduledFor;
    }

    /// <summary>The order's id.</summary>
    /// <example>3</example>
    public int Id { get; }

    /// <summary>The restaurant the order was placed with.</summary>
    /// <example>1</example>
    public int RestaurantId { get; }

    /// <summary>The menu item that was ordered.</summary>
    /// <example>1</example>
    public int MenuItemId { get; }

    /// <summary>How many portions were ordered.</summary>
    /// <example>2</example>
    public int Quantity { get; }

    /// <summary>The total in ETB, worked out by the server: price times quantity plus the delivery fee.</summary>
    /// <example>370</example>
    public decimal TotalEtb { get; }

    /// <summary>Where the order is now: Placed, Preparing, OnTheWay, Delivered or Cancelled.</summary>
    /// <example>Placed</example>
    public OrderStatus Status { get; }

    /// <summary>When the order was placed, in UTC.</summary>
    /// <example>2026-11-21T06:00:15Z</example>
    public DateTime PlacedOn { get; }

    /// <summary>The customer's phone number.</summary>
    /// <example>0911001234</example>
    public string CustomerPhone { get; }

    /// <summary>The delivery time the customer chose, in UTC. Left out for delivery as soon as possible.</summary>
    /// <example>2030-01-01T10:00:00Z</example>
    public DateTime? ScheduledFor { get; }
}
