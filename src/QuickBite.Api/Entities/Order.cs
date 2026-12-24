using QuickBite.Api.Common;

namespace QuickBite.Api.Entities;

public enum OrderStatus
{
    Placed,
    Preparing,
    OutForDelivery,
    Delivered,
    Cancelled
}

public class Order
{
    public int Id { get; set; }

    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public int RestaurantId { get; set; }
    public Restaurant Restaurant { get; set; } = null!;

    public OrderStatus Status { get; set; } = OrderStatus.Placed;
    public DateTimeOffset PlacedAt { get; set; }
    public DateTimeOffset StatusChangedAt { get; set; }

    // Money is copied into the order when it is placed and never recalculated.
    public decimal Subtotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal Total { get; set; }

    // Sprint 2, US-16. Null for orders that are not cancelled, and for orders cancelled before this change.
    public string? CancellationReason { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }

    public List<OrderItem> Items { get; set; } = [];

    /// <summary>
    /// US-13: move the order exactly one step forward:
    /// Placed -> Preparing -> OutForDelivery -> Delivered.
    /// </summary>
    public void MoveTo(OrderStatus newStatus, DateTimeOffset now)
    {
        var next = NextStatus(Status);
        if (next is null)
            throw new ConflictException($"Order {Id} is {Status} and its status can no longer change.");

        if (newStatus != next)
            throw new ConflictException(
                $"Order {Id} is {Status}; the only allowed next status is {next}, not {newStatus}.");

        Status = newStatus;
        StatusChangedAt = now;
    }

    /// <summary>US-14: the customer can cancel only while the order is Placed. US-16: a reason is stored.</summary>
    public void Cancel(string reason, DateTimeOffset now)
    {
        if (Status != OrderStatus.Placed)
            throw new ConflictException(
                $"Order {Id} cannot be cancelled because it is already {Status}. Only Placed orders can be cancelled.");

        Status = OrderStatus.Cancelled;
        StatusChangedAt = now;
        CancellationReason = reason;
        CancelledAt = now;
    }

    /// <summary>The single allowed forward step, or null when the status is final.</summary>
    public static OrderStatus? NextStatus(OrderStatus current) => current switch
    {
        OrderStatus.Placed => OrderStatus.Preparing,
        OrderStatus.Preparing => OrderStatus.OutForDelivery,
        OrderStatus.OutForDelivery => OrderStatus.Delivered,
        _ => null // Delivered and Cancelled are final
    };
}

/// <summary>
/// One dish line in an order. Name and price are a snapshot taken when the order
/// was placed, so later menu changes never change what the customer was charged.
/// </summary>
public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }

    public int DishId { get; set; }
    public Dish Dish { get; set; } = null!;

    public string DishName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal { get; set; }
}
