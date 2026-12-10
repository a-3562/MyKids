using MyKids.Api.Domain.Enums;

namespace MyKids.Api.Features.Payments;

/// <summary>Only the order id is accepted; the amount always comes from the order total in the database.</summary>
/// <example>
/// {
///   "orderId": "00000000-0000-0000-0000-000000000001"
/// }
/// </example>
public sealed record CreatePaymentRequest(Guid OrderId);

/// <summary>A recorded payment for an order.</summary>
public sealed record PaymentResponse(
    Guid Id,
    Guid OrderId,
    decimal Amount,
    PaymentStatus Status,
    DateTime CreatedAt,
    DateTime UpdatedAt);

/// <summary><see cref="Created"/> is false when the order was already paid and the existing payment is returned.</summary>
public sealed record RecordPaymentResult(PaymentResponse Payment, bool Created);
