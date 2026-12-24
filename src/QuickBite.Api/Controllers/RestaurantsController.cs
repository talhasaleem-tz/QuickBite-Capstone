using Microsoft.AspNetCore.Mvc;
using QuickBite.Api.Common;
using QuickBite.Api.Dtos;
using QuickBite.Api.Services;

namespace QuickBite.Api.Controllers;

[ApiController]
[Route("api/restaurants")]
[Produces("application/json")]
public class RestaurantsController(RestaurantService restaurants) : ControllerBase
{
    /// <summary>US-01 Onboard a restaurant.</summary>
    [HttpPost]
    [ProducesResponseType<RestaurantResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<RestaurantResponse>> Create(CreateRestaurantRequest request, CancellationToken ct)
    {
        var created = await restaurants.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>US-02 Browse restaurants.</summary>
    [HttpGet]
    public Task<PagedResult<RestaurantResponse>> List([FromQuery] RestaurantListQuery query, CancellationToken ct) =>
        restaurants.ListAsync(query, ct);

    /// <summary>US-03 View a restaurant.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<RestaurantDetailsResponse> GetById(int id, CancellationToken ct) =>
        restaurants.GetAsync(id, ct);

    /// <summary>US-04 Open or close a restaurant.</summary>
    [HttpPatch("{id:int}/open-status")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<RestaurantResponse> SetOpen(int id, SetRestaurantOpenRequest request, CancellationToken ct) =>
        restaurants.SetOpenAsync(id, request.IsOpen!.Value, ct);
}
