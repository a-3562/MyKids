using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using MyKids.Api.Domain.Entities;
using MyKids.Api.Domain.Enums;
using MyKids.Api.Domain.Exceptions;
using MyKids.Api.Infrastructure.Auth;
using MyKids.Api.Infrastructure.Data;

namespace MyKids.Api.Features.Payments;

public sealed class PaymentService(AppDbContext db, ICurrentUser currentUser)
{
    private const int MaxAttempts = 5;

    /// <summary>
    /// Records a successful payment for a Pending order owned by the caller and marks it Paid
    /// in one SaveChanges. Paying an already-Paid order returns the existing payment (idempotent).
    /// </summary>
    public async Task<RecordPaymentResult> RecordAsync(CreatePaymentRequest request, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var order = await FindOwnedOrderAsync(request.OrderId, cancellationToken);

                if (order.Status == OrderStatus.Paid)
                {
                    return new RecordPaymentResult(await GetByOrderIdAsync(order.Id, cancellationToken), Created: false);
                }

                var payment = Payment.For(order);
                db.Payments.Add(payment);
                await db.SaveChangesAsync(cancellationToken);

                return new RecordPaymentResult(Map(payment), Created: true);
            }
            catch (DbUpdateConcurrencyException) when (attempt < MaxAttempts)
            {
                // Another request paid or cancelled first; reload and either return that payment or fail cleanly.
                db.ChangeTracker.Clear();
                await Task.Delay(Random.Shared.Next(10, 50) * attempt, cancellationToken);
            }
            catch (DbUpdateException exception) when (exception.IsUniqueViolation())
            {
                // UNIQUE(OrderId) means a parallel request already inserted the payment.
                db.ChangeTracker.Clear();
                return new RecordPaymentResult(await GetByOrderIdAsync(request.OrderId, cancellationToken), Created: false);
            }
        }
    }

    /// <summary>
    /// Customers can only read payments for their own orders; anyone else's is reported as not found.
    /// Admins can read every payment.
    /// </summary>
    public async Task<PaymentResponse> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var isAdmin = currentUser.IsAdmin;
        var userId = currentUser.Id;

        return await db.Payments.AsNoTracking()
            .Where(p => p.Id == id)
            .Where(p => isAdmin || db.Orders.Any(o => o.Id == p.OrderId && o.CustomerId == userId))
            .Select(ToResponse)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Payment", id);
    }

    private async Task<Order> FindOwnedOrderAsync(Guid orderId, CancellationToken cancellationToken)
    {
        return await db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.CustomerId == currentUser.Id, cancellationToken)
            ?? throw new NotFoundException("Order", orderId);
    }

    private async Task<PaymentResponse> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken)
    {
        return await db.Payments.AsNoTracking()
            .Where(p => p.OrderId == orderId)
            .Select(ToResponse)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Payment for order", orderId);
    }

    private static readonly Expression<Func<Payment, PaymentResponse>> ToResponse = p =>
        new PaymentResponse(p.Id, p.OrderId, p.Amount, p.Status, p.CreatedAt, p.UpdatedAt);

    private static readonly Func<Payment, PaymentResponse> Map = ToResponse.Compile();
}
