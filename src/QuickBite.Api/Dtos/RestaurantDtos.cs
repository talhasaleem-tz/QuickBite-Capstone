using System.ComponentModel.DataAnnotations;
using QuickBite.Api.Common;

namespace QuickBite.Api.Dtos;

// ---------- Requests ----------

public class CreateRestaurantRequest
{
    [Required, MaxLength(100)]
    public string Name { get; init; } = string.Empty;

    [Required, MaxLength(100)]
    public string City { get; init; } = string.Empty;
}

public class SetRestaurantOpenRequest
{
    [Required]
    public bool? IsOpen { get; init; }
}

/// <summary>GET /api/restaurants?city=Delhi&amp;isOpen=true&amp;sortBy=name&amp;sortDirection=asc&amp;page=1&amp;pageSize=10</summary>
public class RestaurantListQuery : PagingQuery
{
    public string? City { get; init; }
    public bool? IsOpen { get; init; }

    [RegularExpression("(?i)^(name|joinedAt)$", ErrorMessage = "sortBy must be 'name' or 'joinedAt'.")]
    public string SortBy { get; init; } = "name";

    [RegularExpression("(?i)^(asc|desc)$", ErrorMessage = "sortDirection must be 'asc' or 'desc'.")]
    public string SortDirection { get; init; } = "asc";
}

// ---------- Responses ----------

public record RestaurantResponse(int Id, string Name, string City, bool IsOpen, DateTimeOffset JoinedAt);

public record RestaurantDetailsResponse(
    int Id, string Name, string City, bool IsOpen, DateTimeOffset JoinedAt, int AvailableDishCount);
