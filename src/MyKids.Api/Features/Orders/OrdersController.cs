using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyKids.Api.Common.Pagination;
using MyKids.Api.Domain.Enums;

namespace MyKids.Api.Features.Orders;

[ApiController]
[Route("orders")]
public sealed class OrdersController(OrderService orderService) : ControllerBase
{
    /// <summary>
    /// Places an order (Customer). Send product ids and quantities only; prices and the total are
    /// calculated from the database. Stock is reserved immediately and the order starts as Pending.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Customer))]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var order = await orderService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = order.Id }, order);
    }

    /// <summary>Lists the caller's own orders, newest first (Customer). Filter by status if needed.</summary>
    [HttpGet]
    [Authorize(Roles = nameof(UserRole.Customer))]
    [ProducesResponseType<PagedResult<OrderSummaryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<PagedResult<OrderSummaryResponse>> List([FromQuery] OrderQuery query, CancellationToken cancellationToken) =>
        await orderService.ListMineAsync(query, cancellationToken);

    /// <summary>Returns one order with its items. Customers only see their own orders; admins see all.</summary>
    [HttpGet("{id:guid}")]
    [Authorize]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<OrderResponse> Get(Guid id, CancellationToken cancellationToken) =>
        await orderService.GetAsync(id, cancellationToken);

    /// <summary>
    /// Cancels a Pending order and restores its stock. Customers cancel their own orders; admins can cancel any.
    /// Paid, Cancelled and Failed orders cannot be cancelled (409).
    /// </summary>
    [HttpPost("{id:guid}/cancel")]
    [Authorize]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<OrderResponse> Cancel(Guid id, CancellationToken cancellationToken) =>
        await orderService.CancelAsync(id, cancellationToken);
}
