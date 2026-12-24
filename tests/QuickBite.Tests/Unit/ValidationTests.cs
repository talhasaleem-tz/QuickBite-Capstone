using System.ComponentModel.DataAnnotations;
using QuickBite.Api.Dtos;
using QuickBite.Api.Entities;

namespace QuickBite.Tests.Unit;

/// <summary>Checks the validation attributes on the request DTOs (the 400 Bad Request rules).</summary>
public class ValidationTests
{
    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    [Theory]
    [InlineData("0", false)]
    [InlineData("-5", false)]
    [InlineData("0.01", true)]
    [InlineData("10000", true)]
    [InlineData("10000.01", false)]
    public void Dish_price_must_be_above_0_and_at_most_10000(string price, bool valid)
    {
        var dish = new DishRequest { Name = "Test", Price = decimal.Parse(price), Category = DishCategory.Starter };

        Assert.Equal(valid, Validate(dish).Count == 0);
    }

    [Fact]
    public void Dish_name_over_100_characters_is_rejected()
    {
        var dish = new DishRequest { Name = new string('a', 101), Price = 10m, Category = DishCategory.Starter };

        Assert.Contains(Validate(dish), r => r.MemberNames.Contains(nameof(DishRequest.Name)));
    }

    [Fact]
    public void Dish_category_is_required()
    {
        var dish = new DishRequest { Name = "Test", Price = 10m, Category = null };

        Assert.Contains(Validate(dish), r => r.MemberNames.Contains(nameof(DishRequest.Category)));
    }

    [Theory]
    [InlineData("9876543210", true)]
    [InlineData("987654321", false)]
    [InlineData("98765432101", false)]
    [InlineData("98765abcde", false)]
    public void Customer_phone_must_be_10_digits(string phone, bool valid)
    {
        var customer = new CreateCustomerRequest { FullName = "A B", Email = "a@b.com", Phone = phone };

        Assert.Equal(valid, Validate(customer).Count == 0);
    }

    [Fact]
    public void Customer_email_must_be_valid()
    {
        var customer = new CreateCustomerRequest { FullName = "A B", Email = "not-an-email", Phone = "9876543210" };

        Assert.Contains(Validate(customer), r => r.MemberNames.Contains(nameof(CreateCustomerRequest.Email)));
    }

    [Fact]
    public void Order_with_the_same_dish_twice_is_rejected()
    {
        var order = new PlaceOrderRequest
        {
            CustomerId = 1,
            RestaurantId = 1,
            Items = [new() { DishId = 5, Quantity = 1 }, new() { DishId = 5, Quantity = 2 }]
        };

        Assert.Contains(Validate(order), r => r.ErrorMessage!.Contains("more than once"));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(20, true)]
    [InlineData(21, false)]
    public void Order_must_have_1_to_20_dishes(int dishCount, bool valid)
    {
        var order = new PlaceOrderRequest
        {
            CustomerId = 1,
            RestaurantId = 1,
            Items = Enumerable.Range(1, dishCount).Select(id => new OrderItemRequest { DishId = id, Quantity = 1 }).ToList()
        };

        Assert.Equal(valid, Validate(order).Count == 0);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(10, true)]
    [InlineData(11, false)]
    public void Quantity_must_be_1_to_10(int quantity, bool valid)
    {
        var item = new OrderItemRequest { DishId = 1, Quantity = quantity };

        Assert.Equal(valid, Validate(item).Count == 0);
    }
}
