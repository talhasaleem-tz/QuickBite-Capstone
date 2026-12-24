using System.ComponentModel.DataAnnotations;
using QuickBite.Api.Common;
using QuickBite.Api.Entities;

namespace QuickBite.Api.Dtos;

// ---------- Requests ----------

public class PlaceOrderRequest : IValidatableObject
{
    [Range(1, int.MaxValue)]
    public int CustomerId { get; init; }

    [Range(1, int.MaxValue)]
    public int RestaurantId { get; init; }

    // US-10 AC2: 1 to 20 different dishes.
    [Required, MinLength(1, ErrorMessage = "An order needs at least 1 dish."),
     MaxLength(20, ErrorMessage = "An order can have at most 20 different dishes.")]
    public List<OrderItemRequest> Items { get; init; } = [];

    // US-10 AC3: the same dish cannot appear twice.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var duplicates = (Items ?? []).GroupBy(i => i.DishId).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (duplicates.Count > 0)
        {
            yield return new ValidationResult(
                $"Dish(es) {string.Join(", ", duplicates)} appear more than once. Increase the quantity instead.",
                [nameof(Items)]);
        }
    }
}

public class OrderItemRequest
{
    [Range(1, int.MaxValue)]
    public int DishId { get; init; }

    [Range(1, 10, ErrorMessage = "Quantity must be between 1 and 10.")]
    public int Quantity { get; init; }
}

public class UpdateOrderStatusRequest
{
    [Required]
    public OrderStatus? Status { get; init; }
}

/// <summary>US-16: a reason is required to cancel.</summary>
public class CancelOrderRequest
{
    [Required(ErrorMessage = "A cancellation reason is required."), MaxLength(250)]
    public string Reason { get; init; } = string.Empty;
}

/// <summary>GET /api/customers/{id}/orders?status=Placed&amp;page=1&amp;pageSize=10</summary>
public class OrderHistoryQuery : PagingQuery
{
    public OrderStatus? Status { get; init; }
}

// ---------- Responses ----------

public record OrderItemResponse(int DishId, string DishName, decimal UnitPrice, int Quantity, decimal LineTotal);

public record OrderResponse(
    int Id,
    OrderStatus Status,
    int RestaurantId,
    string RestaurantName,
    int CustomerId,
    string CustomerName,
    DateTimeOffset PlacedAt,
    DateTimeOffset StatusChangedAt,
    IReadOnlyList<OrderItemResponse> Items,
    decimal Subtotal,
    decimal DeliveryFee,
    decimal Total,
    string? CancellationReason,
    DateTimeOffset? CancelledAt);

/// <summary>Short row for the order history list (US-12 AC3) - no dish list.</summary>
public record OrderSummaryResponse(
    int Id, string RestaurantName, int DishCount, decimal Total, OrderStatus Status, DateTimeOffset PlacedAt);
