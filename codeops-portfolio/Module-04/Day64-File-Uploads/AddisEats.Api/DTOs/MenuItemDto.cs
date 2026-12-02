namespace AddisEats.Api.DTOs;

/// <summary>A dish on a restaurant's menu.</summary>
public class MenuItemDto
{
    public MenuItemDto(int id, int restaurantId, string name, string category, decimal priceEtb)
    {
        Id = id;
        RestaurantId = restaurantId;
        Name = name;
        Category = category;
        PriceEtb = priceEtb;
    }

    /// <summary>The menu item's id.</summary>
    /// <example>1</example>
    public int Id { get; }

    /// <summary>The restaurant that sells it. 0 means it is not attached to a restaurant yet.</summary>
    /// <example>1</example>
    public int RestaurantId { get; }

    /// <summary>The dish name.</summary>
    /// <example>Firfir</example>
    public string Name { get; }

    /// <summary>The menu category.</summary>
    /// <example>Breakfast</example>
    public string Category { get; }

    /// <summary>The price in Ethiopian birr (ETB).</summary>
    /// <example>160</example>
    public decimal PriceEtb { get; }
}
