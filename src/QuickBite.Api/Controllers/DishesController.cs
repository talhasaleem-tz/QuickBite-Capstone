using Microsoft.AspNetCore.Mvc;
using QuickBite.Api.Common;
using QuickBite.Api.Dtos;
using QuickBite.Api.Services;

namespace QuickBite.Api.Controllers;

[ApiController]
[Route("api/restaurants/{restaurantId:int}/dishes")]
[Produces("application/json")]
public class DishesController(DishService dishes) : ControllerBase
{
    /// <summary>US-05 Add a dish to the menu.</summary>
    [HttpPost]
    [ProducesResponseType<DishResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DishResponse>> Add(int restaurantId, DishRequest request, CancellationToken ct)
    {
        var dish = await dishes.AddAsync(restaurantId, request, ct);
        return CreatedAtAction(nameof(GetById), new { restaurantId, dishId = dish.Id }, dish);
    }

    /// <summary>US-08 Browse a restaurant's menu.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<PagedResult<DishResponse>> GetMenu(int restaurantId, [FromQuery] MenuQuery query, CancellationToken ct) =>
        dishes.GetMenuAsync(restaurantId, query, ct);

    /// <summary>Get one dish.</summary>
    [HttpGet("{dishId:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<DishResponse> GetById(int restaurantId, int dishId, CancellationToken ct) =>
        dishes.GetAsync(restaurantId, dishId, ct);

    /// <summary>US-06 Edit a dish.</summary>
    [HttpPut("{dishId:int}")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<DishResponse> Update(int restaurantId, int dishId, DishRequest request, CancellationToken ct) =>
        dishes.UpdateAsync(restaurantId, dishId, request, ct);

    /// <summary>US-07 Take a dish off sale (or put it back on sale).</summary>
    [HttpPatch("{dishId:int}/availability")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<DishResponse> SetAvailability(int restaurantId, int dishId, SetDishAvailabilityRequest request, CancellationToken ct) =>
        dishes.SetAvailabilityAsync(restaurantId, dishId, request.IsAvailable!.Value, ct);
}
