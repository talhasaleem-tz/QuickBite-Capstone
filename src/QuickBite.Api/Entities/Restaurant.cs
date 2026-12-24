namespace QuickBite.Api.Entities;

public class Restaurant
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;

    // US-01 AC2: a new restaurant starts closed.
    public bool IsOpen { get; set; }
    public DateTimeOffset JoinedAt { get; set; }

    public List<Dish> Dishes { get; set; } = [];
}
