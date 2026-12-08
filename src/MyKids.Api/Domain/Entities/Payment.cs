using MyKids.Api.Domain.Enums;

namespace MyKids.Api.Domain.Entities;

public class Payment : IAuditable
{
    private Payment()
    {
    }

    public Guid Id { get; private set; }

    public Guid OrderId { get; private set; }

    public decimal Amount { get; private set; }

    public PaymentStatus Status { get; private set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    /// <summary>
    /// Records a successful payment for the order total and marks the order as paid.
    /// The caller must save both changes in the same unit of work.
    /// </summary>
    public static Payment For(Order order)
    {
        order.MarkPaid();

        return new Payment
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            Amount = order.TotalAmount,
            Status = PaymentStatus.Succeeded
        };
    }
}
