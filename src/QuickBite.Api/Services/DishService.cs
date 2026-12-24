using Microsoft.EntityFrameworkCore;
using QuickBite.Api.Common;
using QuickBite.Api.Data;
using QuickBite.Api.Dtos;
using QuickBite.Api.Entities;

namespace QuickBite.Api.Services;

/// <summary>A restaurant's menu (US-05 to US-08).</summary>
public class DishService(QuickBiteDbContext db)
{
    public async Task<DishResponse> AddAsync(int restaurantId, DishRequest request, CancellationToken ct)
    {
        await EnsureRestaurantExistsAsync(restaurantId, ct);   // US-05 AC4

        var dish = new Dish { RestaurantId = restaurantId, IsAvailable = true };
        Apply(dish, request);

        db.Dishes.Add(dish);
        await db.SaveChangesAsync(ct);
        return ToResponse(dish);
    }

    public async Task<DishResponse> GetAsync(int restaurantId, int dishId, CancellationToken ct) =>
        ToResponse(await FindDishAsync(restaurantId, dishId, ct));

    /// <summary>US-06. Orders keep their own copy of name and price, so they are not affected.</summary>
    public async Task<DishResponse> UpdateAsync(int restaurantId, int dishId, DishRequest request, CancellationToken ct)
    {
        var dish = await FindDishAsync(restaurantId, dishId, ct);
        Apply(dish, request);
        await db.SaveChangesAsync(ct);
        return ToResponse(dish);
    }

    /// <summary>US-07. Dishes are never deleted, only switched on or off.</summary>
    public async Task<DishResponse> SetAvailabilityAsync(int restaurantId, int dishId, bool isAvailable, CancellationToken ct)
    {
        var dish = await FindDishAsync(restaurantId, dishId, ct);
        dish.IsAvailable = isAvailable;
        await db.SaveChangesAsync(ct);
        return ToResponse(dish);
    }

    /// <summary>US-08: filter, sort and page a restaurant's menu.</summary>
    public async Task<PagedResult<DishResponse>> GetMenuAsync(int restaurantId, MenuQuery query, CancellationToken ct)
    {
        await EnsureRestaurantExistsAsync(restaurantId, ct);   // US-08 AC4

        var dishes = db.Dishes.AsNoTracking().Where(d => d.RestaurantId == restaurantId);

        if (query.Category is not null)
            dishes = dishes.Where(d => d.Category == query.Category);
        if (query.MaxPrice is not null)
            dishes = dishes.Where(d => d.Price <= query.MaxPrice);
        if (query.AvailableOnly)
            dishes = dishes.Where(d => d.IsAvailable);
        if (query.VegetarianOnly)
            dishes = dishes.Where(d => d.IsVegetarian);

        var descending = query.SortDirection.Equals("desc", StringComparison.OrdinalIgnoreCase);
        dishes = query.SortBy.ToLower() switch
        {
            "price" => descending
                ? dishes.OrderByDescending(d => d.Price).ThenBy(d => d.Id)
                : dishes.OrderBy(d => d.Price).ThenBy(d => d.Id),
            _ => descending
                ? dishes.OrderByDescending(d => d.Name).ThenBy(d => d.Id)
                : dishes.OrderBy(d => d.Name).ThenBy(d => d.Id)
        };

        return await dishes
            .Select(d => new DishResponse(d.Id, d.RestaurantId, d.Name, d.Description, d.Price, d.Category, d.IsAvailable, d.IsVegetarian))
            .ToPagedResultAsync(query.Page, query.PageSize, ct);
    }

    private async Task EnsureRestaurantExistsAsync(int restaurantId, CancellationToken ct)
    {
        if (!await db.Restaurants.AnyAsync(r => r.Id == restaurantId, ct))
            throw new NotFoundException($"Restaurant {restaurantId} was not found.");
    }

    private async Task<Dish> FindDishAsync(int restaurantId, int dishId, CancellationToken ct)
    {
        await EnsureRestaurantExistsAsync(restaurantId, ct);
        return await db.Dishes.FirstOrDefaultAsync(d => d.Id == dishId && d.RestaurantId == restaurantId, ct)
               ?? throw new NotFoundException($"Dish {dishId} was not found in restaurant {restaurantId}.");
    }

    private static void Apply(Dish dish, DishRequest request)
    {
        dish.Name = request.Name.Trim();
        dish.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        dish.Price = request.Price;
        dish.Category = request.Category!.Value;
        dish.IsVegetarian = request.IsVegetarian;
    }

    private static DishResponse ToResponse(Dish d) =>
        new(d.Id, d.RestaurantId, d.Name, d.Description, d.Price, d.Category, d.IsAvailable, d.IsVegetarian);
}
