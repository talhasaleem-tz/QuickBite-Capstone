using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using QuickBite.Api.Common;
using QuickBite.Api.Data;
using QuickBite.Api.Dtos;
using QuickBite.Api.Entities;

namespace QuickBite.Api.Services;

/// <summary>Orders (US-10 to US-14).</summary>
public class OrderService(
    QuickBiteDbContext db,
    TimeProvider clock,
    IOptions<DeliveryFeeOptions> feeOptions,
    ILogger<OrderService> logger)
{
    /// <summary>US-10. The request shape (1-20 dishes, quantity 1-10, no repeats) is already checked by validation.</summary>
    public async Task<OrderResponse> PlaceAsync(PlaceOrderRequest request, CancellationToken ct)
    {
        // 1. Customer and restaurant must exist (404 - AC4)
        var customerExists = await db.Customers.AnyAsync(c => c.Id == request.CustomerId, ct);
        if (!customerExists)
            throw new NotFoundException($"Customer {request.CustomerId} was not found.");

        var restaurant = await db.Restaurants.AsNoTracking().FirstOrDefaultAsync(r => r.Id == request.RestaurantId, ct)
                         ?? throw new NotFoundException($"Restaurant {request.RestaurantId} was not found.");

        // 2. Restaurant must be open (422 - AC5)
        if (!restaurant.IsOpen)
            throw new BusinessRuleException($"Restaurant '{restaurant.Name}' is closed and is not accepting orders.");

        // 3. Every dish must belong to this restaurant and be available (422 - AC6)
        var dishIds = request.Items.Select(i => i.DishId).ToList();
        var dishes = await db.Dishes.AsNoTracking()
            .Where(d => dishIds.Contains(d.Id))
            .ToDictionaryAsync(d => d.Id, ct);

        var problems = new List<string>();
        foreach (var id in dishIds)
        {
            if (!dishes.TryGetValue(id, out var dish))
                problems.Add($"Dish {id} does not exist.");
            else if (dish.RestaurantId != restaurant.Id)
                problems.Add($"Dish {id} '{dish.Name}' belongs to a different restaurant.");
            else if (!dish.IsAvailable)
                problems.Add($"Dish {id} '{dish.Name}' is currently unavailable.");
        }

        if (problems.Count > 0)
            throw new BusinessRuleException("Some dishes cannot be ordered.", problems);

        // 4. Build the order, copying name and price as they are now (AC7)
        var now = clock.GetUtcNow();
        var order = new Order
        {
            CustomerId = request.CustomerId,
            RestaurantId = restaurant.Id,
            Status = OrderStatus.Placed,        // AC10
            PlacedAt = now,
            StatusChangedAt = now,
            Items = request.Items.Select(i =>
            {
                var dish = dishes[i.DishId];
                return new OrderItem
                {
                    DishId = dish.Id,
                    DishName = dish.Name,
                    UnitPrice = dish.Price,
                    Quantity = i.Quantity,
                    LineTotal = OrderPricing.LineTotal(dish.Price, i.Quantity)
                };
            }).ToList()
        };

        // 5. Amounts (AC8, AC9)
        order.Subtotal = order.Items.Sum(i => i.LineTotal);
        order.DeliveryFee = OrderPricing.DeliveryFee(order.Subtotal, feeOptions.Value);
        order.Total = order.Subtotal + order.DeliveryFee;

        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);

        logger.LogInformation(
            "Order {OrderId} placed by customer {CustomerId} at restaurant {RestaurantId} for {Total} INR",
            order.Id, order.CustomerId, order.RestaurantId, order.Total);

        return await GetAsync(order.Id, ct);
    }

    /// <summary>US-11. One SQL query: the projection joins restaurant, customer and items together.</summary>
    public async Task<OrderResponse> GetAsync(int id, CancellationToken ct)
    {
        return await db.Orders
                   .AsNoTracking()
                   .Where(o => o.Id == id)
                   .Select(o => new OrderResponse(
                       o.Id,
                       o.Status,
                       o.RestaurantId,
                       o.Restaurant.Name,
                       o.CustomerId,
                       o.Customer.FullName,
                       o.PlacedAt,
                       o.StatusChangedAt,
                       o.Items.OrderBy(i => i.Id)
                           .Select(i => new OrderItemResponse(i.DishId, i.DishName, i.UnitPrice, i.Quantity, i.LineTotal))
                           .ToList(),
                       o.Subtotal,
                       o.DeliveryFee,
                       o.Total,
                       o.CancellationReason,
                       o.CancelledAt))
                   .FirstOrDefaultAsync(ct)
               ?? throw new NotFoundException($"Order {id} was not found.");
    }

    /// <summary>US-12. Newest first, optional status filter, short rows only.</summary>
    public async Task<PagedResult<OrderSummaryResponse>> GetHistoryAsync(
        int customerId, OrderHistoryQuery query, CancellationToken ct)
    {
        if (!await db.Customers.AnyAsync(c => c.Id == customerId, ct))
            throw new NotFoundException($"Customer {customerId} was not found.");

        var orders = db.Orders.AsNoTracking().Where(o => o.CustomerId == customerId);
        if (query.Status is not null)
            orders = orders.Where(o => o.Status == query.Status);

        return await orders
            .OrderByDescending(o => o.PlacedAt).ThenByDescending(o => o.Id)
            .Select(o => new OrderSummaryResponse(
                o.Id, o.Restaurant.Name, o.Items.Count, o.Total, o.Status, o.PlacedAt))
            .ToPagedResultAsync(query.Page, query.PageSize, ct);
    }

    /// <summary>US-13. The rules live in Order.MoveTo so they can be unit tested.</summary>
    public async Task<OrderResponse> UpdateStatusAsync(int id, OrderStatus newStatus, CancellationToken ct)
    {
        var order = await FindOrderAsync(id, ct);
        var oldStatus = order.Status;

        order.MoveTo(newStatus, clock.GetUtcNow());
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Order {OrderId} status changed from {OldStatus} to {NewStatus}",
            order.Id, oldStatus, order.Status);

        return await GetAsync(id, ct);
    }

    /// <summary>US-14 and US-16.</summary>
    public async Task<OrderResponse> CancelAsync(int id, string reason, CancellationToken ct)
    {
        var order = await FindOrderAsync(id, ct);
        var oldStatus = order.Status;

        order.Cancel(reason.Trim(), clock.GetUtcNow());
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Order {OrderId} status changed from {OldStatus} to {NewStatus}",
            order.Id, oldStatus, order.Status);

        return await GetAsync(id, ct);
    }

    private async Task<Order> FindOrderAsync(int id, CancellationToken ct) =>
        await db.Orders.FirstOrDefaultAsync(o => o.Id == id, ct)
        ?? throw new NotFoundException($"Order {id} was not found.");
}
