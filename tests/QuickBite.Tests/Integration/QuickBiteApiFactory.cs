using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using QuickBite.Api.Dtos;
using QuickBite.Api.Entities;
using Testcontainers.PostgreSql;

namespace QuickBite.Tests.Integration;

/// <summary>
/// Starts a real PostgreSQL in Docker (Testcontainers) and the real API in memory.
/// The API applies its migrations to that database on startup, exactly as in production.
/// Docker must be running.
/// </summary>
public class QuickBiteApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:QuickBite", _postgres.GetConnectionString());
    }

    public Task InitializeAsync() => _postgres.StartAsync();

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}

/// <summary>All integration test classes share one database container (it is slow to start).</summary>
[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<QuickBiteApiFactory>
{
    public const string Name = "QuickBite API";
}

/// <summary>Small helpers so every test creates its own fresh data and does not depend on other tests.</summary>
public static class TestData
{
    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(QuickBiteApiFactory.Json))!;

    public static Task<HttpResponseMessage> PostJsonAsync(this HttpClient client, string url, object body) =>
        client.PostAsJsonAsync(url, body, QuickBiteApiFactory.Json);

    public static Task<HttpResponseMessage> PatchJsonAsync(this HttpClient client, string url, object body) =>
        client.PatchAsJsonAsync(url, body, QuickBiteApiFactory.Json);

    public static async Task<RestaurantResponse> CreateRestaurantAsync(HttpClient client, bool open = true, string? city = null)
    {
        var response = await client.PostJsonAsync("/api/restaurants",
            new { name = "Test Kitchen " + Guid.NewGuid().ToString("N")[..6], city = city ?? "Pune" });
        response.EnsureSuccessStatusCode();
        var restaurant = await response.ReadAsync<RestaurantResponse>();

        if (open)
            (await client.PatchJsonAsync($"/api/restaurants/{restaurant.Id}/open-status", new { isOpen = true }))
                .EnsureSuccessStatusCode();

        return restaurant;
    }

    public static async Task<DishResponse> AddDishAsync(
        HttpClient client, int restaurantId, decimal price, string name = "Test Dish",
        DishCategory category = DishCategory.MainCourse)
    {
        var response = await client.PostJsonAsync($"/api/restaurants/{restaurantId}/dishes",
            new { name, price, category });
        response.EnsureSuccessStatusCode();
        return await response.ReadAsync<DishResponse>();
    }

    public static async Task<CustomerResponse> CreateCustomerAsync(HttpClient client)
    {
        var response = await client.PostJsonAsync("/api/customers", new
        {
            fullName = "Test Customer",
            email = $"test.{Guid.NewGuid():N}@example.com",
            phone = "9000000000"
        });
        response.EnsureSuccessStatusCode();
        return await response.ReadAsync<CustomerResponse>();
    }

    public static async Task<OrderResponse> PlaceOrderAsync(HttpClient client, int customerId, int restaurantId,
        params (int dishId, int quantity)[] items)
    {
        var response = await client.PostJsonAsync("/api/orders", new
        {
            customerId,
            restaurantId,
            items = items.Select(i => new { i.dishId, i.quantity })
        });
        response.EnsureSuccessStatusCode();
        return await response.ReadAsync<OrderResponse>();
    }
}
