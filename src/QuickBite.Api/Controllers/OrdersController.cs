using Microsoft.AspNetCore.Mvc;
using QuickBite.Api.Dtos;
using QuickBite.Api.Services;

namespace QuickBite.Api.Controllers;

[ApiController]
[Route("api/orders")]
[Produces("application/json")]
public class OrdersController(OrderService orders) : ControllerBase
{
    /// <summary>US-10 Place an order.</summary>
    [HttpPost]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<OrderResponse>> Place(PlaceOrderRequest request, CancellationToken ct)
    {
        var order = await orders.PlaceAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
    }

    /// <summary>US-11 View an order.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<OrderResponse> GetById(int id, CancellationToken ct) => orders.GetAsync(id, ct);

    /// <summary>US-13 Move an order forward (Placed -> Preparing -> OutForDelivery -> Delivered).</summary>
    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<OrderResponse> UpdateStatus(int id, UpdateOrderStatusRequest request, CancellationToken ct) =>
        orders.UpdateStatusAsync(id, request.Status!.Value, ct);

    /// <summary>US-14 Cancel an order (US-16: with a reason).</summary>
    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<OrderResponse> Cancel(int id, CancelOrderRequest request, CancellationToken ct) =>
        orders.CancelAsync(id, request.Reason, ct);
}
