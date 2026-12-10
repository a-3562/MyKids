using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyKids.Api.Domain.Enums;

namespace MyKids.Api.Features.Payments;

[ApiController]
[Route("payments")]
[Tags("Payments")]
public sealed class PaymentsController(PaymentService paymentService) : ControllerBase
{
    /// <summary>
    /// Records payment for a Pending order owned by the caller (Customer). The amount is taken from
    /// the order total. If the order is already Paid, the existing payment is returned (200).
    /// </summary>
    /// <response code="201">Payment recorded and the order is now Paid.</response>
    /// <response code="200">Order was already Paid; existing payment returned (safe to retry).</response>
    /// <response code="400">Validation failed.</response>
    /// <response code="404">Order not found or not owned by the caller.</response>
    /// <response code="409">Order is Cancelled or Failed and cannot be paid.</response>
    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Customer))]
    [ProducesResponseType<PaymentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<PaymentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(CreatePaymentRequest request, CancellationToken cancellationToken)
    {
        var result = await paymentService.RecordAsync(request, cancellationToken);

        return result.Created
            ? CreatedAtAction(nameof(Get), new { id = result.Payment.Id }, result.Payment)
            : Ok(result.Payment);
    }

    /// <summary>Returns one payment. Customers only see payments for their own orders; admins see all.</summary>
    /// <response code="200">Payment details.</response>
    /// <response code="404">Payment not found or not visible to the caller.</response>
    [HttpGet("{id:guid}")]
    [Authorize]
    [ProducesResponseType<PaymentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<PaymentResponse> Get(Guid id, CancellationToken cancellationToken) =>
        await paymentService.GetAsync(id, cancellationToken);
}
