using System.ComponentModel.DataAnnotations;

namespace AddisEats.Api.DTOs;

/// <summary>Everything a client can ask of the restaurant list.</summary>
public class RestaurantQuery
{
    /// <summary>Only restaurants in this area.</summary>
    /// <example>Bole</example>
    [StringLength(50, ErrorMessage = "Area can be at most 50 characters.")]
    public string? Area { get; set; }

    /// <summary>Several areas at once: repeat the parameter, as in areas=Bole&amp;areas=Ayat. An empty list means no filter.</summary>
    public List<string> Areas { get; set; } = new();

    /// <summary>The highest delivery fee in ETB. Leave it out for no limit. 0 means free delivery only.</summary>
    /// <example>55</example>
    [Range(0, 10000, ErrorMessage = "maxFeeEtb must be between 0 and 10,000.")]
    public decimal? MaxFeeEtb { get; set; }

    /// <summary>The page number, starting at 1.</summary>
    /// <example>1</example>
    public int Page { get; set; } = 1;

    /// <summary>How many restaurants per page, from 1 to 50.</summary>
    /// <example>20</example>
    public int Limit { get; set; } = 20;
}
