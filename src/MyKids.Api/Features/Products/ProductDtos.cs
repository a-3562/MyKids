using MyKids.Api.Common.Pagination;
using MyKids.Api.Domain.Enums;

namespace MyKids.Api.Features.Products;

public enum ProductSort
{
    Name,
    PriceAsc,
    PriceDesc,
    Newest
}

/// <summary>Filters for the product list. All filters are optional and combined with AND.</summary>
public sealed class ProductQuery : PaginationQuery
{
    /// <summary>Text to find in the product name or description.</summary>
    public string? Search { get; init; }

    public string? Category { get; init; }

    public decimal? MinPrice { get; init; }

    public decimal? MaxPrice { get; init; }

    /// <summary>true: only products with stock; false: only sold-out products.</summary>
    public bool? InStock { get; init; }

    public ProductSort SortBy { get; init; } = ProductSort.Name;
}

/// <summary>Creates a product. A positive initialStock is written to the inventory history.</summary>
/// <example>
/// {
///   "name": "Wooden Train Set",
///   "description": "Classic wooden train with tracks.",
///   "category": "Toys",
///   "price": 29.99,
///   "initialStock": 25
/// }
/// </example>
public sealed record CreateProductRequest(
    string Name,
    string? Description,
    string Category,
    decimal Price,
    int InitialStock);

/// <summary>
/// Partial update: only the fields you send are changed; omitted or null fields keep their value.
/// Send an empty description ("") to clear it.
/// </summary>
/// <example>
/// {
///   "name": "Wooden Train Set (Deluxe)",
///   "price": 34.99
/// }
/// </example>
public sealed record UpdateProductRequest(
    string? Name,
    string? Description,
    string? Category,
    decimal? Price);

/// <summary>Positive quantity adds stock, negative removes it.</summary>
/// <example>
/// {
///   "quantityChange": 10,
///   "reason": "Restock"
/// }
/// </example>
public sealed record AdjustStockRequest(int QuantityChange, AdjustmentReason Reason);

public sealed record ProductResponse(
    Guid Id,
    string Name,
    string? Description,
    string Category,
    decimal Price,
    int Stock,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record InventoryAdjustmentResponse(
    Guid Id,
    int QuantityChange,
    int StockAfter,
    AdjustmentReason Reason,
    Guid? OrderId,
    Guid? PerformedBy,
    DateTime CreatedAt);
