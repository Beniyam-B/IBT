using System.ComponentModel.DataAnnotations;
using AddisEats.Api.Validation;

namespace AddisEats.Api.DTOs;

/// <summary>The body of a request to add a dish to the menu. There is no id: the server chooses it.</summary>
public class CreateMenuItemDto
{
    /// <summary>The dish name, 2 to 100 characters.</summary>
    /// <example>Doro Wat</example>
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Name must be 2 to 100 characters.")]
    public string Name { get; set; } = "";

    /// <summary>The menu category, up to 50 characters.</summary>
    /// <example>Mains</example>
    [Required(ErrorMessage = "Category is required.")]
    [StringLength(50, ErrorMessage = "Category can be at most 50 characters.")]
    public string Category { get; set; } = "";

    /// <summary>The price in Ethiopian birr (ETB): above zero, with at most two decimal places.</summary>
    /// <example>320.50</example>
    [EtbAmount]
    public decimal PriceEtb { get; set; }
}
