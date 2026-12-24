namespace QuickBite.Api.Entities;

public enum DishCategory
{
    Starter,
    MainCourse,
    Dessert,
    Beverage
}

public class Dish
{
    public int Id { get; set; }
    public int RestaurantId { get; set; }
    public Restaurant Restaurant { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public DishCategory Category { get; set; }

    // US-05 AC3: a new dish is available by default.
    public bool IsAvailable { get; set; } = true;

    // Sprint 2, US-15. Dishes that existed before this change get false.
    public bool IsVegetarian { get; set; }
}
