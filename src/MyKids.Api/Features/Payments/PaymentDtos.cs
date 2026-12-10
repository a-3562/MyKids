using MyKids.Api.Domain.Enums;

namespace MyKids.Api.Features.Payments;

/// <summary>Only the order id is accepted; the amount always comes from the order total in the database.</summary>
public sealed record CreatePaymentRequest(Guid OrderId);

public sealed record PaymentResponse(
    Guid Id,
    Guid OrderId,
    decimal Amount,
    PaymentStatus Status,
    DateTime CreatedAt,
    DateTime UpdatedAt);

/// <summary><see cref="Created"/> is false when the order was already paid and the existing payment is returned.</summary>
public sealed record RecordPaymentResult(PaymentResponse Payment, bool Created);
