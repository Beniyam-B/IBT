namespace AddisEats.Api.DTOs;

/// <summary>A restaurant as clients see it. The owner's private details are never included.</summary>
public class RestaurantDto
{
    public RestaurantDto(int id, string name, string address, string phone, bool isActive, decimal deliveryFeeEtb)
    {
        Id = id;
        Name = name;
        Address = address;
        Phone = phone;
        IsActive = isActive;
        DeliveryFeeEtb = deliveryFeeEtb;
    }

    /// <summary>The restaurant's id.</summary>
    /// <example>13</example>
    public int Id { get; }

    /// <summary>The restaurant's name.</summary>
    /// <example>Habesha Kitfo House</example>
    public string Name { get; }

    /// <summary>The area of Addis Ababa where the restaurant is.</summary>
    /// <example>Bole</example>
    public string Address { get; }

    /// <summary>The restaurant's phone number.</summary>
    /// <example>0911001301</example>
    public string Phone { get; }

    /// <summary>False when the restaurant is closed and cannot take orders.</summary>
    /// <example>true</example>
    public bool IsActive { get; }

    /// <summary>The delivery fee, in Ethiopian birr (ETB).</summary>
    /// <example>50</example>
    public decimal DeliveryFeeEtb { get; }
}
