using System.ComponentModel.DataAnnotations;
using AddisEats.Api.Validation;

namespace AddisEats.Api.DTOs;

/// <summary>
/// The body of a request to place an order. There is no total: the server works it out from the menu price,
/// the quantity and the restaurant's delivery fee.
/// </summary>
public class CreateOrderDto : IValidatableObject
{
    /// <summary>The restaurant to order from. It must exist and be open.</summary>
    /// <example>1</example>
    [Range(1, int.MaxValue, ErrorMessage = "Choose a restaurant: restaurantId must be 1 or more.")]
    public int RestaurantId { get; set; }

    /// <summary>The menu item to order. It must be on that restaurant's menu.</summary>
    /// <example>1</example>
    [Range(1, int.MaxValue, ErrorMessage = "Choose a menu item: menuItemId must be 1 or more.")]
    public int MenuItemId { get; set; }

    /// <summary>How many portions, from 1 to 50.</summary>
    /// <example>2</example>
    [Range(1, 50, ErrorMessage = "Quantity must be between 1 and 50.")]
    public int Quantity { get; set; }

    // Accepted for compatibility with clients; OrderService deliberately ignores this value.
    public decimal? TotalEtb { get; set; }

    /// <summary>The customer's Ethiopian mobile number: 09 or 07 followed by eight digits, or +251 9 or +251 7 followed by eight digits.</summary>
    /// <example>0911001234</example>
    [Required(ErrorMessage = "A phone number is required.")]
    [MinLength(10, ErrorMessage = "A phone number has at least 10 characters.")]
    [StringLength(13, ErrorMessage = "A phone number has at most 13 characters.")]
    [EthiopianMobile]
    public string Phone { get; set; } = "";

    /// <summary>
    /// True for a delivery at a chosen time (then <c>scheduledFor</c> is required), false for delivery as soon as possible
    /// (then <c>scheduledFor</c> must be left out).
    /// </summary>
    /// <example>true</example>
    public bool IsScheduled { get; set; }

    /// <summary>The delivery time in UTC. It must be in the future, and it is only allowed when <c>isScheduled</c> is true.</summary>
    /// <example>2030-01-01T10:00:00Z</example>
    public DateTime? ScheduledFor { get; set; }

    // A rule across two fields. It runs after the property attributes, and only if they all passed.
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (IsScheduled && ScheduledFor is null)
        {
            yield return new ValidationResult(
                "A delivery time is required when the order is scheduled.",
                new[] { nameof(ScheduledFor) });
        }

        if (IsScheduled && ScheduledFor is { } when && when <= DateTime.UtcNow)
        {
            yield return new ValidationResult(
                "The delivery time must be in the future.",
                new[] { nameof(ScheduledFor) });
        }

        if (!IsScheduled && ScheduledFor is not null)
        {
            yield return new ValidationResult(
                "scheduledFor is only allowed when isScheduled is true.",
                new[] { nameof(ScheduledFor) });
        }
    }
}

