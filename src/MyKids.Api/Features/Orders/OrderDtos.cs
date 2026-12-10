using MyKids.Api.Common.Pagination;
using MyKids.Api.Domain.Enums;

namespace MyKids.Api.Features.Orders;

/// <summary>Only product ids and quantities are accepted; prices always come from the database.</summary>
/// <example>
/// {
///   "items": [
///     { "productId": "00000000-0000-0000-0000-000000000001", "quantity": 1 }
///   ]
/// }
/// </example>
public sealed record CreateOrderRequest(IReadOnlyList<OrderItemRequest> Items);

/// <summary>One line in a create-order request.</summary>
public sealed record OrderItemRequest(Guid ProductId, int Quantity);

/// <summary>Customer order list filters. Status is optional.</summary>
public sealed class OrderQuery : PaginationQuery
{
    public OrderStatus? Status { get; init; }
}

/// <summary>Admin order list filters. All filters are optional and combined with AND.</summary>
public sealed class AdminOrderQuery : PaginationQuery
{
    public OrderStatus? Status { get; init; }

    public Guid? CustomerId { get; init; }
}

public sealed record OrderItemResponse(
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);

public sealed record OrderResponse(
    Guid Id,
    Guid CustomerId,
    OrderStatus Status,
    decimal TotalAmount,
    IReadOnlyList<OrderItemResponse> Items,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record OrderSummaryResponse(
    Guid Id,
    Guid CustomerId,
    OrderStatus Status,
    decimal TotalAmount,
    int ItemCount,
    DateTime CreatedAt);
