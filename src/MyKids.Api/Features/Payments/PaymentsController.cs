using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyKids.Api.Domain.Enums;

namespace MyKids.Api.Features.Payments;

[ApiController]
[Route("payments")]
public sealed class PaymentsController(PaymentService paymentService) : ControllerBase
{
    /// <summary>
    /// Records payment for a Pending order owned by the caller (Customer). The amount is taken from
    /// the order total. If the order is already Paid, the existing payment is returned (200).
    /// </summary>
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
    [HttpGet("{id:guid}")]
    [Authorize]
    [ProducesResponseType<PaymentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<PaymentResponse> Get(Guid id, CancellationToken cancellationToken) =>
        await paymentService.GetAsync(id, cancellationToken);
}
