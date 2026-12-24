using System.ComponentModel.DataAnnotations;
using QuickBite.Api.Common;
using QuickBite.Api.Entities;

namespace QuickBite.Api.Dtos;

// ---------- Requests ----------

/// <summary>Used for both adding (US-05) and editing (US-06) a dish - the same rules apply.</summary>
public class DishRequest
{
    [Required, MaxLength(100)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; init; }

    // Greater than 0 and at most 10,000 rupees.
    [Range(typeof(decimal), "0", "10000", MinimumIsExclusive = true, ParseLimitsInInvariantCulture = true,
        ErrorMessage = "Price must be greater than 0 and at most 10000.")]
    public decimal Price { get; init; }

    [Required]
    public DishCategory? Category { get; init; }

    /// <summary>US-15. Optional; leaving it out means not vegetarian.</summary>
    public bool IsVegetarian { get; init; }
}

public class SetDishAvailabilityRequest
{
    [Required]
    public bool? IsAvailable { get; init; }
}

/// <summary>GET /api/restaurants/{id}/dishes?category=MainCourse&amp;maxPrice=300&amp;availableOnly=true&amp;sortBy=price</summary>
public class MenuQuery : PagingQuery
{
    public DishCategory? Category { get; init; }

    [Range(typeof(decimal), "0", "10000", ParseLimitsInInvariantCulture = true)]
    public decimal? MaxPrice { get; init; }

    public bool AvailableOnly { get; init; }

    /// <summary>US-15 AC3.</summary>
    public bool VegetarianOnly { get; init; }

    [RegularExpression("(?i)^(price|name)$", ErrorMessage = "sortBy must be 'price' or 'name'.")]
    public string SortBy { get; init; } = "name";

    [RegularExpression("(?i)^(asc|desc)$", ErrorMessage = "sortDirection must be 'asc' or 'desc'.")]
    public string SortDirection { get; init; } = "asc";
}

// ---------- Responses ----------

public record DishResponse(
    int Id, int RestaurantId, string Name, string? Description, decimal Price, DishCategory Category, bool IsAvailable,
    bool IsVegetarian);
