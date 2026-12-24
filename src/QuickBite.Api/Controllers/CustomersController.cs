using Microsoft.AspNetCore.Mvc;
using QuickBite.Api.Common;
using QuickBite.Api.Dtos;
using QuickBite.Api.Services;

namespace QuickBite.Api.Controllers;

[ApiController]
[Route("api/customers")]
[Produces("application/json")]
public class CustomersController(CustomerService customers, OrderService orders) : ControllerBase
{
    /// <summary>US-09 Sign up as a customer.</summary>
    [HttpPost]
    [ProducesResponseType<CustomerResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CustomerResponse>> SignUp(CreateCustomerRequest request, CancellationToken ct)
    {
        var customer = await customers.SignUpAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = customer.Id }, customer);
    }

    /// <summary>Get one customer.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<CustomerResponse> GetById(int id, CancellationToken ct) => customers.GetAsync(id, ct);

    /// <summary>US-12 See my order history.</summary>
    [HttpGet("{id:int}/orders")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<PagedResult<OrderSummaryResponse>> GetOrderHistory(int id, [FromQuery] OrderHistoryQuery query, CancellationToken ct) =>
        orders.GetHistoryAsync(id, query, ct);
}
