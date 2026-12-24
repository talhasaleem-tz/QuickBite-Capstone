using System.Net;
using Microsoft.AspNetCore.Mvc;
using QuickBite.Api.Common;
using QuickBite.Api.Dtos;
using QuickBite.Api.Entities;

namespace QuickBite.Tests.Integration;

[Collection(ApiCollection.Name)]
public class CustomerAndOrderTests(QuickBiteApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task US09_same_email_in_different_case_is_409()
    {
        var email = $"Dup.{Guid.NewGuid():N}@Example.com";
        var first = await _client.PostJsonAsync("/api/customers", new { fullName = "A", email, phone = "9000000001" });
        var second = await _client.PostJsonAsync("/api/customers",
            new { fullName = "B", email = email.ToUpperInvariant(), phone = "9000000002" });

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task US09_invalid_phone_is_400()
    {
        var response = await _client.PostJsonAsync("/api/customers",
            new { fullName = "A", email = "a.phone@example.com", phone = "12345" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task US10_order_copies_prices_and_adds_delivery_fee()
    {
        var restaurant = await TestData.CreateRestaurantAsync(_client);
        var curry = await TestData.AddDishAsync(_client, restaurant.Id, 160m, "Curry");
        var naan = await TestData.AddDishAsync(_client, restaurant.Id, 40m, "Naan");
        var customer = await TestData.CreateCustomerAsync(_client);

        var order = await TestData.PlaceOrderAsync(_client, customer.Id, restaurant.Id, (curry.Id, 1), (naan.Id, 4));

        Assert.Equal(OrderStatus.Placed, order.Status);
        Assert.Equal(320.00m, order.Subtotal);   // 160 + 4 x 40
        Assert.Equal(40.00m, order.DeliveryFee); // below 500
        Assert.Equal(360.00m, order.Total);
        Assert.Contains(order.Items, i => i.DishName == "Naan" && i.LineTotal == 160m);
    }

    [Fact]
    public async Task US10_delivery_is_free_from_500()
    {
        var restaurant = await TestData.CreateRestaurantAsync(_client);
        var dish = await TestData.AddDishAsync(_client, restaurant.Id, 250m);
        var customer = await TestData.CreateCustomerAsync(_client);

        var order = await TestData.PlaceOrderAsync(_client, customer.Id, restaurant.Id, (dish.Id, 2));

        Assert.Equal(0m, order.DeliveryFee);
        Assert.Equal(500m, order.Total);
    }

    [Fact]
    public async Task US10_closed_restaurant_is_422()
    {
        var restaurant = await TestData.CreateRestaurantAsync(_client, open: false);
        var dish = await TestData.AddDishAsync(_client, restaurant.Id, 100m);
        var customer = await TestData.CreateCustomerAsync(_client);

        var response = await _client.PostJsonAsync("/api/orders",
            new { customerId = customer.Id, restaurantId = restaurant.Id, items = new[] { new { dishId = dish.Id, quantity = 1 } } });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await response.ReadAsync<ProblemDetails>();
        Assert.Contains("closed", problem.Detail);
    }

    [Fact]
    public async Task US10_unavailable_or_foreign_dishes_are_422_and_named()
    {
        var restaurant = await TestData.CreateRestaurantAsync(_client);
        var offSale = await TestData.AddDishAsync(_client, restaurant.Id, 100m, "Sold Out Soup");
        await _client.PatchJsonAsync($"/api/restaurants/{restaurant.Id}/dishes/{offSale.Id}/availability", new { isAvailable = false });
        var other = await TestData.CreateRestaurantAsync(_client);
        var foreign = await TestData.AddDishAsync(_client, other.Id, 100m, "Other Place Dish");
        var customer = await TestData.CreateCustomerAsync(_client);

        var response = await _client.PostJsonAsync("/api/orders", new
        {
            customerId = customer.Id,
            restaurantId = restaurant.Id,
            items = new[] { new { dishId = offSale.Id, quantity = 1 }, new { dishId = foreign.Id, quantity = 1 } }
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Sold Out Soup", body);
        Assert.Contains("Other Place Dish", body);
    }

    [Fact]
    public async Task US10_unknown_customer_is_404_and_bad_contents_are_400()
    {
        var restaurant = await TestData.CreateRestaurantAsync(_client);
        var dish = await TestData.AddDishAsync(_client, restaurant.Id, 100m);

        var unknownCustomer = await _client.PostJsonAsync("/api/orders",
            new { customerId = 999999, restaurantId = restaurant.Id, items = new[] { new { dishId = dish.Id, quantity = 1 } } });
        var noDishes = await _client.PostJsonAsync("/api/orders",
            new { customerId = 1, restaurantId = restaurant.Id, items = Array.Empty<object>() });
        var duplicate = await _client.PostJsonAsync("/api/orders",
            new { customerId = 1, restaurantId = restaurant.Id, items = new[] { new { dishId = dish.Id, quantity = 1 }, new { dishId = dish.Id, quantity = 1 } } });

        Assert.Equal(HttpStatusCode.NotFound, unknownCustomer.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, noDishes.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, duplicate.StatusCode);
    }

    [Fact]
    public async Task US06_editing_a_dish_does_not_change_placed_orders()
    {
        var restaurant = await TestData.CreateRestaurantAsync(_client);
        var dish = await TestData.AddDishAsync(_client, restaurant.Id, 200m, "Old Name");
        var customer = await TestData.CreateCustomerAsync(_client);
        var order = await TestData.PlaceOrderAsync(_client, customer.Id, restaurant.Id, (dish.Id, 1));

        var edit = await _client.PutAsync($"/api/restaurants/{restaurant.Id}/dishes/{dish.Id}",
            System.Net.Http.Json.JsonContent.Create(new { name = "New Name", price = 999, category = "MainCourse" }));
        edit.EnsureSuccessStatusCode();

        var reloaded = await (await _client.GetAsync($"/api/orders/{order.Id}")).ReadAsync<OrderResponse>();
        Assert.Equal("Old Name", reloaded.Items[0].DishName);
        Assert.Equal(200m, reloaded.Items[0].UnitPrice);
    }

    [Fact]
    public async Task US11_view_order_shows_everything_and_unknown_is_404()
    {
        var restaurant = await TestData.CreateRestaurantAsync(_client);
        var dish = await TestData.AddDishAsync(_client, restaurant.Id, 120m, "Samosa");
        var customer = await TestData.CreateCustomerAsync(_client);
        var placed = await TestData.PlaceOrderAsync(_client, customer.Id, restaurant.Id, (dish.Id, 3));

        var order = await (await _client.GetAsync($"/api/orders/{placed.Id}")).ReadAsync<OrderResponse>();
        var missing = await _client.GetAsync("/api/orders/999999");

        Assert.Equal(restaurant.Name, order.RestaurantName);
        Assert.Equal(customer.FullName, order.CustomerName);
        Assert.Equal(360m, order.Subtotal);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task US12_history_is_newest_first_filterable_and_empty_for_new_customer()
    {
        var restaurant = await TestData.CreateRestaurantAsync(_client);
        var dish = await TestData.AddDishAsync(_client, restaurant.Id, 100m);
        var customer = await TestData.CreateCustomerAsync(_client);
        var first = await TestData.PlaceOrderAsync(_client, customer.Id, restaurant.Id, (dish.Id, 1));
        var second = await TestData.PlaceOrderAsync(_client, customer.Id, restaurant.Id, (dish.Id, 2));
        await _client.PostJsonAsync($"/api/orders/{first.Id}/cancel", new { reason = "Changed my mind" });

        var all = await (await _client.GetAsync($"/api/customers/{customer.Id}/orders")).ReadAsync<PagedResult<OrderSummaryResponse>>();
        var cancelled = await (await _client.GetAsync($"/api/customers/{customer.Id}/orders?status=Cancelled"))
            .ReadAsync<PagedResult<OrderSummaryResponse>>();
        var newCustomer = await TestData.CreateCustomerAsync(_client);
        var empty = await (await _client.GetAsync($"/api/customers/{newCustomer.Id}/orders")).ReadAsync<PagedResult<OrderSummaryResponse>>();
        var unknown = await _client.GetAsync("/api/customers/999999/orders");

        Assert.Equal([second.Id, first.Id], all.Items.Select(o => o.Id));
        Assert.Equal(1, all.Items[0].DishCount);
        Assert.Equal(first.Id, Assert.Single(cancelled.Items).Id);
        Assert.Empty(empty.Items);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
    }

    [Fact]
    public async Task US13_and_US14_order_lifecycle()
    {
        var restaurant = await TestData.CreateRestaurantAsync(_client);
        var dish = await TestData.AddDishAsync(_client, restaurant.Id, 100m);
        var customer = await TestData.CreateCustomerAsync(_client);
        var order = await TestData.PlaceOrderAsync(_client, customer.Id, restaurant.Id, (dish.Id, 1));
        var url = $"/api/orders/{order.Id}";

        // Skipping a step is a conflict
        Assert.Equal(HttpStatusCode.Conflict, (await _client.PatchJsonAsync($"{url}/status", new { status = "Delivered" })).StatusCode);

        // One step at a time works
        Assert.Equal(HttpStatusCode.OK, (await _client.PatchJsonAsync($"{url}/status", new { status = "Preparing" })).StatusCode);

        // Too late to cancel now
        Assert.Equal(HttpStatusCode.Conflict, (await _client.PostJsonAsync($"{url}/cancel", new { reason = "Too slow" })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await _client.PatchJsonAsync($"{url}/status", new { status = "OutForDelivery" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _client.PatchJsonAsync($"{url}/status", new { status = "Delivered" })).StatusCode);

        // Delivered is final
        Assert.Equal(HttpStatusCode.Conflict, (await _client.PatchJsonAsync($"{url}/status", new { status = "Preparing" })).StatusCode);
    }

    [Fact]
    public async Task US14_cancel_placed_order_and_unknown_is_404()
    {
        var restaurant = await TestData.CreateRestaurantAsync(_client);
        var dish = await TestData.AddDishAsync(_client, restaurant.Id, 100m);
        var customer = await TestData.CreateCustomerAsync(_client);
        var order = await TestData.PlaceOrderAsync(_client, customer.Id, restaurant.Id, (dish.Id, 1));

        var cancel = await _client.PostJsonAsync($"/api/orders/{order.Id}/cancel", new { reason = "Ordered by mistake" });
        var missing = await _client.PostJsonAsync("/api/orders/999999/cancel", new { reason = "x" });

        Assert.Equal(OrderStatus.Cancelled, (await cancel.ReadAsync<OrderResponse>()).Status);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task US16_cancel_needs_a_reason_of_at_most_250_characters()
    {
        var restaurant = await TestData.CreateRestaurantAsync(_client);
        var dish = await TestData.AddDishAsync(_client, restaurant.Id, 100m);
        var customer = await TestData.CreateCustomerAsync(_client);
        var order = await TestData.PlaceOrderAsync(_client, customer.Id, restaurant.Id, (dish.Id, 1));
        var url = $"/api/orders/{order.Id}/cancel";

        var noReason = await _client.PostJsonAsync(url, new { });
        var blankReason = await _client.PostJsonAsync(url, new { reason = "   " });
        var tooLong = await _client.PostJsonAsync(url, new { reason = new string('r', 251) });

        Assert.Equal(HttpStatusCode.BadRequest, noReason.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, blankReason.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
    }

    [Fact]
    public async Task US16_order_details_show_reason_and_time_of_cancellation()
    {
        var restaurant = await TestData.CreateRestaurantAsync(_client);
        var dish = await TestData.AddDishAsync(_client, restaurant.Id, 100m);
        var customer = await TestData.CreateCustomerAsync(_client);
        var order = await TestData.PlaceOrderAsync(_client, customer.Id, restaurant.Id, (dish.Id, 1));

        Assert.Null(order.CancellationReason);
        Assert.Null(order.CancelledAt);

        await _client.PostJsonAsync($"/api/orders/{order.Id}/cancel", new { reason = "Restaurant too far" });
        var details = await (await _client.GetAsync($"/api/orders/{order.Id}")).ReadAsync<OrderResponse>();

        Assert.Equal("Restaurant too far", details.CancellationReason);
        Assert.NotNull(details.CancelledAt);
    }
}
