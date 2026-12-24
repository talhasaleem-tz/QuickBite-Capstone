using Microsoft.EntityFrameworkCore;
using QuickBite.Api.Common;
using QuickBite.Api.Data;
using QuickBite.Api.Dtos;
using QuickBite.Api.Entities;

namespace QuickBite.Api.Services;

/// <summary>Restaurants (US-01 to US-04).</summary>
public class RestaurantService(QuickBiteDbContext db, TimeProvider clock)
{
    public async Task<RestaurantResponse> CreateAsync(CreateRestaurantRequest request, CancellationToken ct)
    {
        var restaurant = new Restaurant
        {
            Name = request.Name.Trim(),
            City = request.City.Trim(),
            IsOpen = false,                      // US-01 AC2
            JoinedAt = clock.GetUtcNow()
        };

        db.Restaurants.Add(restaurant);
        await db.SaveChangesAsync(ct);
        return ToResponse(restaurant);
    }

    public Task<PagedResult<RestaurantResponse>> ListAsync(RestaurantListQuery query, CancellationToken ct)
    {
        var restaurants = db.Restaurants.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.City))
        {
            var city = query.City.Trim().ToLower();
            restaurants = restaurants.Where(r => r.City.ToLower() == city);
        }

        if (query.IsOpen is not null)
            restaurants = restaurants.Where(r => r.IsOpen == query.IsOpen);

        var descending = query.SortDirection.Equals("desc", StringComparison.OrdinalIgnoreCase);
        restaurants = query.SortBy.ToLower() switch
        {
            "joinedat" => descending
                ? restaurants.OrderByDescending(r => r.JoinedAt).ThenBy(r => r.Id)
                : restaurants.OrderBy(r => r.JoinedAt).ThenBy(r => r.Id),
            _ => descending
                ? restaurants.OrderByDescending(r => r.Name).ThenBy(r => r.Id)
                : restaurants.OrderBy(r => r.Name).ThenBy(r => r.Id)
        };

        return restaurants
            .Select(r => new RestaurantResponse(r.Id, r.Name, r.City, r.IsOpen, r.JoinedAt))
            .ToPagedResultAsync(query.Page, query.PageSize, ct);
    }

    public async Task<RestaurantDetailsResponse> GetAsync(int id, CancellationToken ct)
    {
        return await db.Restaurants
                   .Where(r => r.Id == id)
                   .Select(r => new RestaurantDetailsResponse(
                       r.Id, r.Name, r.City, r.IsOpen, r.JoinedAt,
                       r.Dishes.Count(d => d.IsAvailable)))   // US-03 AC1
                   .FirstOrDefaultAsync(ct)
               ?? throw new NotFoundException($"Restaurant {id} was not found.");
    }

    public async Task<RestaurantResponse> SetOpenAsync(int id, bool isOpen, CancellationToken ct)
    {
        var restaurant = await db.Restaurants.FindAsync([id], ct)
                         ?? throw new NotFoundException($"Restaurant {id} was not found.");

        restaurant.IsOpen = isOpen;
        await db.SaveChangesAsync(ct);
        return ToResponse(restaurant);
    }

    private static RestaurantResponse ToResponse(Restaurant r) => new(r.Id, r.Name, r.City, r.IsOpen, r.JoinedAt);
}
