using Microsoft.EntityFrameworkCore;
using QuickBite.Api.Entities;

namespace QuickBite.Api.Data;

/// <summary>
/// Sample data so the API can be tried straight after a fresh clone.
/// Runs after migrations are applied and only when the database has no restaurants yet.
/// </summary>
public static class SeedData
{
    public static async Task SeedAsync(DbContext context, CancellationToken ct = default)
    {
        var db = (QuickBiteDbContext)context;
        if (await db.Restaurants.AnyAsync(ct))
            return; // already seeded

        var joined = new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);

        var spiceGarden = new Restaurant
        {
            Name = "Spice Garden", City = "Delhi", IsOpen = true, JoinedAt = joined,
            Dishes =
            [
                new() { Name = "Paneer Tikka", Description = "Grilled cottage cheese with spices", Price = 220m, Category = DishCategory.Starter, IsVegetarian = true },
                new() { Name = "Butter Chicken", Description = "Creamy tomato chicken curry", Price = 340m, Category = DishCategory.MainCourse },
                new() { Name = "Dal Makhani", Price = 260m, Category = DishCategory.MainCourse, IsVegetarian = true },
                new() { Name = "Gulab Jamun", Description = "Two pieces", Price = 90m, Category = DishCategory.Dessert, IsVegetarian = true },
                new() { Name = "Masala Chai", Price = 40m, Category = DishCategory.Beverage, IsVegetarian = true },
                new() { Name = "Mango Lassi", Price = 110m, Category = DishCategory.Beverage, IsAvailable = false, IsVegetarian = true }
            ]
        };

        var bombayBites = new Restaurant
        {
            Name = "Bombay Bites", City = "Mumbai", IsOpen = true, JoinedAt = joined.AddDays(10),
            Dishes =
            [
                new() { Name = "Vada Pav", Price = 60m, Category = DishCategory.Starter, IsVegetarian = true },
                new() { Name = "Pav Bhaji", Description = "Spiced vegetable mash with buttered buns", Price = 180m, Category = DishCategory.MainCourse, IsVegetarian = true },
                new() { Name = "Chicken Biryani", Price = 320m, Category = DishCategory.MainCourse },
                new() { Name = "Kulfi", Price = 80m, Category = DishCategory.Dessert, IsVegetarian = true }
            ]
        };

        var chennaiTiffins = new Restaurant
        {
            Name = "Chennai Tiffins", City = "Chennai", IsOpen = false, JoinedAt = joined.AddDays(20),
            Dishes =
            [
                new() { Name = "Masala Dosa", Price = 150m, Category = DishCategory.MainCourse, IsVegetarian = true },
                new() { Name = "Filter Coffee", Price = 50m, Category = DishCategory.Beverage, IsVegetarian = true }
            ]
        };

        var delhiDarbar = new Restaurant
        {
            Name = "Delhi Darbar", City = "Delhi", IsOpen = false, JoinedAt = joined.AddDays(30),
            Dishes =
            [
                new() { Name = "Chole Bhature", Price = 160m, Category = DishCategory.MainCourse, IsVegetarian = true }
            ]
        };

        db.Restaurants.AddRange(spiceGarden, bombayBites, chennaiTiffins, delhiDarbar);

        db.Customers.AddRange(
            new Customer { FullName = "Aarav Sharma", Email = "aarav.sharma@example.com", Phone = "9876543210", JoinedAt = joined },
            new Customer { FullName = "Priya Nair", Email = "priya.nair@example.com", Phone = "9123456780", JoinedAt = joined.AddDays(3) },
            new Customer { FullName = "Rohan Mehta", Email = "rohan.mehta@example.com", Phone = "9988776655", JoinedAt = joined.AddDays(7) });

        await db.SaveChangesAsync(ct);
    }
}
