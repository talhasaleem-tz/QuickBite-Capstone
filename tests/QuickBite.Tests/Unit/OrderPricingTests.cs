using QuickBite.Api.Services;

namespace QuickBite.Tests.Unit;

public class OrderPricingTests
{
    private static readonly DeliveryFeeOptions DefaultFees = new() { Fee = 40m, FreeDeliveryThreshold = 500m };

    // The worked examples from the assignment (US-10 AC8, AC9).
    [Theory]
    [InlineData("320.00", "40.00")]
    [InlineData("499.99", "40.00")]
    [InlineData("500.00", "0.00")]
    [InlineData("1250.50", "0.00")]
    public void DeliveryFee_follows_the_threshold(string subtotal, string expectedFee)
    {
        var fee = OrderPricing.DeliveryFee(decimal.Parse(subtotal), DefaultFees);

        Assert.Equal(decimal.Parse(expectedFee), fee);
    }

    [Fact]
    public void DeliveryFee_uses_configured_values()
    {
        var options = new DeliveryFeeOptions { Fee = 25m, FreeDeliveryThreshold = 300m };

        Assert.Equal(25m, OrderPricing.DeliveryFee(299.99m, options));
        Assert.Equal(0m, OrderPricing.DeliveryFee(300m, options));
    }

    [Theory]
    [InlineData("220.00", 1, "220.00")]
    [InlineData("40.00", 4, "160.00")]
    [InlineData("99.99", 3, "299.97")]
    public void LineTotal_is_price_times_quantity(string price, int quantity, string expected)
    {
        Assert.Equal(decimal.Parse(expected), OrderPricing.LineTotal(decimal.Parse(price), quantity));
    }
}
