using System.Net;
using QuickBite.Api.Common;
using QuickBite.Api.Dtos;
using QuickBite.Api.Entities;

namespace QuickBite.Tests.Integration;

[Collection(ApiCollection.Name)]
public class RestaurantAndMenuTests(QuickBiteApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task US01_new_restaurant_starts_closed_and_returns_its_location()
    {
        var response = await _client.PostJsonAsync("/api/restaurants", new { name = "Curry House", city = "Jaipur" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var restaurant = await response.ReadAsync<RestaurantResponse>();
        Assert.False(restaurant.IsOpen);
        Assert.Equal($"/api/restaurants/{restaurant.Id}", response.Headers.Location!.AbsolutePath);
    }

    [Fact]
    public async Task US01_missing_city_or_long_name_is_400()
    {
        var noCity = await _client.PostJsonAsync("/api/restaurants", new { name = "No City" });
        var longName = await _client.PostJsonAsync("/api/restaurants", new { name = new string('x', 101), city = "Pune" });

        Assert.Equal(HttpStatusCode.BadRequest, noCity.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, longName.StatusCode);
    }

    [Fact]
    public async Task US02_filters_by_city_and_open_and_pages_results()
    {
        var city = "City" + Guid.NewGuid().ToString("N")[..6];
        await TestData.CreateRestaurantAsync(_client, open: true, city);
        await TestData.CreateRestaurantAsync(_client, open: true, city);
        await TestData.CreateRestaurantAsync(_client, open: false, city);

        var response = await _client.GetAsync($"/api/restaurants?city={city}&isOpen=true&pageSize=1&page=1");
        var page = await response.ReadAsync<PagedResult<RestaurantResponse>>();

        Assert.Equal(2, page.TotalCount);
        Assert.Equal(2, page.TotalPages);
        Assert.Single(page.Items);
        Assert.All(page.Items, r => Assert.True(r.IsOpen));
    }

    [Fact]
    public async Task US02_unknown_sort_field_is_400()
    {
        var response = await _client.GetAsync("/api/restaurants?sortBy=city");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task US03_details_count_only_available_dishes()
    {
        var restaurant = await TestData.CreateRestaurantAsync(_client);
        await TestData.AddDishAsync(_client, restaurant.Id, 100m);
        var offSale = await TestData.AddDishAsync(_client, restaurant.Id, 120m);
        await _client.PatchJsonAsync($"/api/restaurants/{restaurant.Id}/dishes/{offSale.Id}/availability", new { isAvailable = false });

        var details = await (await _client.GetAsync($"/api/restaurants/{restaurant.Id}")).ReadAsync<RestaurantDetailsResponse>();

        Assert.Equal(1, details.AvailableDishCount);
    }

    [Fact]
    public async Task US03_unknown_restaurant_is_404()
    {
        var response = await _client.GetAsync("/api/restaurants/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task US05_dish_price_out_of_range_is_400_and_unknown_restaurant_is_404()
    {
        var restaurant = await TestData.CreateRestaurantAsync(_client);

        var zeroPrice = await _client.PostJsonAsync($"/api/restaurants/{restaurant.Id}/dishes",
            new { name = "Free", price = 0, category = "Starter" });
        var tooExpensive = await _client.PostJsonAsync($"/api/restaurants/{restaurant.Id}/dishes",
            new { name = "Gold", price = 10000.01, category = "Starter" });
        var noRestaurant = await _client.PostJsonAsync("/api/restaurants/999999/dishes",
            new { name = "Soup", price = 50, category = "Starter" });

        Assert.Equal(HttpStatusCode.BadRequest, zeroPrice.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tooExpensive.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, noRestaurant.StatusCode);
    }

    [Fact]
    public async Task US05_new_dish_is_available_by_default()
    {
        var restaurant = await TestData.CreateRestaurantAsync(_client);

        var dish = await TestData.AddDishAsync(_client, restaurant.Id, 150m);

        Assert.True(dish.IsAvailable);
    }

    [Fact]
    public async Task US08_menu_filters_sorts_and_pages()
    {
        var restaurant = await TestData.CreateRestaurantAsync(_client);
        await TestData.AddDishAsync(_client, restaurant.Id, 300m, "Biryani");
        await TestData.AddDishAsync(_client, restaurant.Id, 150m, "Curry");
        await TestData.AddDishAsync(_client, restaurant.Id, 90m, "Kheer", DishCategory.Dessert);

        var response = await _client.GetAsync(
            $"/api/restaurants/{restaurant.Id}/dishes?category=MainCourse&maxPrice=400&sortBy=price&sortDirection=desc");
        var menu = await response.ReadAsync<PagedResult<DishResponse>>();

        Assert.Equal(2, menu.TotalCount);
        Assert.Equal(["Biryani", "Curry"], menu.Items.Select(d => d.Name));
    }

    [Fact]
    public async Task US15_dishes_can_be_marked_vegetarian_and_filtered()
    {
        var restaurant = await TestData.CreateRestaurantAsync(_client);
        var veg = await _client.PostJsonAsync($"/api/restaurants/{restaurant.Id}/dishes",
            new { name = "Palak Paneer", price = 240, category = "MainCourse", isVegetarian = true });
        var nonVeg = await TestData.AddDishAsync(_client, restaurant.Id, 300m, "Mutton Curry"); // isVegetarian left out

        // Edit: mark a dish vegetarian afterwards
        var edited = await _client.PutAsync($"/api/restaurants/{restaurant.Id}/dishes/{nonVeg.Id}",
            System.Net.Http.Json.JsonContent.Create(new { name = "Veg Curry", price = 200, category = "MainCourse", isVegetarian = true }));
        var plain = await TestData.AddDishAsync(_client, restaurant.Id, 150m, "Chicken Tikka");

        var menu = await (await _client.GetAsync($"/api/restaurants/{restaurant.Id}/dishes?vegetarianOnly=true&sortBy=name"))
            .ReadAsync<PagedResult<DishResponse>>();

        Assert.True((await veg.ReadAsync<DishResponse>()).IsVegetarian);
        Assert.True((await edited.ReadAsync<DishResponse>()).IsVegetarian);
        Assert.False(plain.IsVegetarian);
        Assert.Equal(["Palak Paneer", "Veg Curry"], menu.Items.Select(d => d.Name));
    }

    [Fact]
    public async Task US08_bad_sort_is_400_and_unknown_restaurant_is_404()
    {
        var restaurant = await TestData.CreateRestaurantAsync(_client);

        var badSort = await _client.GetAsync($"/api/restaurants/{restaurant.Id}/dishes?sortBy=category");
        var unknown = await _client.GetAsync("/api/restaurants/999999/dishes");

        Assert.Equal(HttpStatusCode.BadRequest, badSort.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
    }
}
