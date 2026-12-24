namespace QuickBite.Api.Services;

/// <summary>Delivery fee settings, read from the "DeliveryFee" section of appsettings.json (US-10 AC8).</summary>
public class DeliveryFeeOptions
{
    public const string SectionName = "DeliveryFee";

    /// <summary>Fee charged when the dishes cost less than the threshold.</summary>
    public decimal Fee { get; set; } = 40m;

    /// <summary>From this subtotal upwards, delivery is free.</summary>
    public decimal FreeDeliveryThreshold { get; set; } = 500m;
}

/// <summary>Pure pricing rules for an order. No database, so it is easy to unit test.</summary>
public static class OrderPricing
{
    public static decimal LineTotal(decimal unitPrice, int quantity) =>
        Math.Round(unitPrice * quantity, 2, MidpointRounding.AwayFromZero);

    public static decimal DeliveryFee(decimal subtotal, DeliveryFeeOptions options) =>
        subtotal >= options.FreeDeliveryThreshold ? 0m : options.Fee;
}
