using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyKids.Api.Common.Pagination;
using MyKids.Api.Domain.Enums;

namespace MyKids.Api.Features.Orders;

[ApiController]
[Route("admin/orders")]
[Authorize(Roles = nameof(UserRole.Admin))]
[Tags("Admin")]
public sealed class AdminOrdersController(OrderService orderService) : ControllerBase
{
    /// <summary>Lists every order, newest first (Admin). Filter by status and customer if needed.</summary>
    [HttpGet]
    [ProducesResponseType<PagedResult<OrderSummaryResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<PagedResult<OrderSummaryResponse>> List([FromQuery] AdminOrderQuery query, CancellationToken cancellationToken) =>
        await orderService.ListAllAsync(query, cancellationToken);
}
