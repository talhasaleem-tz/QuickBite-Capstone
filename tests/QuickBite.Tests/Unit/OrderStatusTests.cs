using QuickBite.Api.Common;
using QuickBite.Api.Entities;

namespace QuickBite.Tests.Unit;

public class OrderStatusTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private static Order OrderWithStatus(OrderStatus status) =>
        new() { Id = 1, Status = status, PlacedAt = Now.AddHours(-1), StatusChangedAt = Now.AddHours(-1) };

    [Theory]
    [InlineData(OrderStatus.Placed, OrderStatus.Preparing)]
    [InlineData(OrderStatus.Preparing, OrderStatus.OutForDelivery)]
    [InlineData(OrderStatus.OutForDelivery, OrderStatus.Delivered)]
    public void MoveTo_allows_exactly_one_step_forward(OrderStatus from, OrderStatus to)
    {
        var order = OrderWithStatus(from);

        order.MoveTo(to, Now);

        Assert.Equal(to, order.Status);
        Assert.Equal(Now, order.StatusChangedAt);   // US-13 AC4
    }

    [Theory]
    [InlineData(OrderStatus.Placed, OrderStatus.OutForDelivery)]     // skip
    [InlineData(OrderStatus.Placed, OrderStatus.Delivered)]          // skip
    [InlineData(OrderStatus.Preparing, OrderStatus.Placed)]          // backwards
    [InlineData(OrderStatus.OutForDelivery, OrderStatus.Preparing)]  // backwards
    [InlineData(OrderStatus.Placed, OrderStatus.Placed)]             // no change
    [InlineData(OrderStatus.Placed, OrderStatus.Cancelled)]          // manager cannot cancel
    public void MoveTo_rejects_skips_and_backward_moves(OrderStatus from, OrderStatus to)
    {
        var order = OrderWithStatus(from);

        Assert.Throws<ConflictException>(() => order.MoveTo(to, Now));
        Assert.Equal(from, order.Status);
    }

    [Theory]
    [InlineData(OrderStatus.Delivered)]
    [InlineData(OrderStatus.Cancelled)]
    public void Final_statuses_cannot_change(OrderStatus final)
    {
        var order = OrderWithStatus(final);

        foreach (var target in Enum.GetValues<OrderStatus>())
            Assert.Throws<ConflictException>(() => order.MoveTo(target, Now));
    }

    [Fact]
    public void Cancel_works_while_Placed()
    {
        var order = OrderWithStatus(OrderStatus.Placed);

        order.Cancel("Ordered by mistake", Now);

        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal("Ordered by mistake", order.CancellationReason); // US-16 AC2
        Assert.Equal(Now, order.CancelledAt);
    }

    [Theory]
    [InlineData(OrderStatus.Preparing)]
    [InlineData(OrderStatus.OutForDelivery)]
    [InlineData(OrderStatus.Delivered)]
    [InlineData(OrderStatus.Cancelled)]
    public void Cancel_is_rejected_after_Placed(OrderStatus status)
    {
        var order = OrderWithStatus(status);

        var error = Assert.Throws<ConflictException>(() => order.Cancel("Too late", Now));
        Assert.Contains(status.ToString(), error.Message); // the response says why (US-14 AC2)
    }
}
