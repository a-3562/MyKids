using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using MyKids.Api.Common.Pagination;
using MyKids.Api.Domain.Entities;
using MyKids.Api.Domain.Enums;
using MyKids.Api.Domain.Exceptions;
using MyKids.Api.Infrastructure.Auth;
using MyKids.Api.Infrastructure.Data;

namespace MyKids.Api.Features.Orders;

public sealed class OrderService(AppDbContext db, ICurrentUser currentUser)
{
    /// <summary>
    /// Creates a Pending order and reserves its stock in one SaveChanges (one transaction).
    /// Each product has a concurrency token, so when two customers buy the last item at the same time
    /// only the first save succeeds; the other is retried on fresh data and fails with "insufficient stock".
    /// </summary>
    public Task<OrderResponse> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var productIds = request.Items.Select(i => i.ProductId).ToList();

        return db.RetryOnConflictAsync(async () =>
        {
            var products = await db.Products
                .Where(p => productIds.Contains(p.Id) && p.IsActive)
                .ToDictionaryAsync(p => p.Id, cancellationToken);

            var order = Order.Create(currentUser.Id);

            foreach (var item in request.Items)
            {
                if (!products.TryGetValue(item.ProductId, out var product))
                {
                    throw new NotFoundException("Product", item.ProductId);
                }

                order.AddItem(product, item.Quantity);
                db.InventoryAdjustments.Add(
                    product.AdjustStock(-item.Quantity, AdjustmentReason.OrderPlaced, order.Id, currentUser.Id));
            }

            db.Orders.Add(order);
            await db.SaveChangesAsync(cancellationToken);

            return MapToResponse(order);
        }, cancellationToken);
    }

    /// <summary>The caller's own orders, newest first.</summary>
    public async Task<PagedResult<OrderSummaryResponse>> ListMineAsync(OrderQuery query, CancellationToken cancellationToken)
    {
        var orders = db.Orders.AsNoTracking().Where(o => o.CustomerId == currentUser.Id);

        if (query.Status is { } status)
        {
            orders = orders.Where(o => o.Status == status);
        }

        return await orders
            .OrderByDescending(o => o.CreatedAt)
            .ThenBy(o => o.Id)
            .Select(o => new OrderSummaryResponse(o.Id, o.Status, o.TotalAmount, o.Items.Count, o.CreatedAt))
            .ToPagedResultAsync(query, cancellationToken);
    }

    /// <summary>
    /// Customers can only read their own orders; anyone else's order is reported as not found,
    /// so order ids cannot be probed. Admins can read every order.
    /// </summary>
    public async Task<OrderResponse> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var isAdmin = currentUser.IsAdmin;
        var userId = currentUser.Id;

        return await db.Orders.AsNoTracking()
            .Where(o => o.Id == id && (isAdmin || o.CustomerId == userId))
            .Select(ToResponse)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Order", id);
    }

    private static readonly Expression<Func<Order, OrderResponse>> ToResponse = o => new OrderResponse(
        o.Id,
        o.CustomerId,
        o.Status,
        o.TotalAmount,
        o.Items
            .OrderBy(i => i.ProductName)
            .Select(i => new OrderItemResponse(i.ProductId, i.ProductName, i.UnitPrice, i.Quantity, i.LineTotal))
            .ToList(),
        o.CreatedAt,
        o.UpdatedAt);

    private static readonly Func<Order, OrderResponse> MapToResponse = ToResponse.Compile();
}
