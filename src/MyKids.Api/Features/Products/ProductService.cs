using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using MyKids.Api.Common.Pagination;
using MyKids.Api.Domain.Entities;
using MyKids.Api.Domain.Enums;
using MyKids.Api.Domain.Exceptions;
using MyKids.Api.Infrastructure.Auth;
using MyKids.Api.Infrastructure.Data;

namespace MyKids.Api.Features.Products;

public sealed class ProductService(AppDbContext db, ICurrentUser currentUser)
{
    private const int MaxConcurrencyAttempts = 5;

    public async Task<PagedResult<ProductResponse>> ListAsync(ProductQuery query, CancellationToken cancellationToken)
    {
        var products = db.Products.AsNoTracking().Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            products = products.Where(p => p.Name.Contains(search) || (p.Description != null && p.Description.Contains(search)));
        }

        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            var category = query.Category.Trim();
            products = products.Where(p => p.Category == category);
        }

        if (query.MinPrice is { } minPrice)
        {
            products = products.Where(p => p.Price >= minPrice);
        }

        if (query.MaxPrice is { } maxPrice)
        {
            products = products.Where(p => p.Price <= maxPrice);
        }

        if (query.InStock is { } inStock)
        {
            products = inStock ? products.Where(p => p.Stock > 0) : products.Where(p => p.Stock == 0);
        }

        // Id as the last key keeps the order stable between pages when values are equal.
        products = query.SortBy switch
        {
            ProductSort.PriceAsc => products.OrderBy(p => p.Price).ThenBy(p => p.Id),
            ProductSort.PriceDesc => products.OrderByDescending(p => p.Price).ThenBy(p => p.Id),
            ProductSort.Newest => products.OrderByDescending(p => p.CreatedAt).ThenBy(p => p.Id),
            _ => products.OrderBy(p => p.Name).ThenBy(p => p.Id)
        };

        return await products.Select(ToResponse).ToPagedResultAsync(query, cancellationToken);
    }

    public async Task<ProductResponse> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        return await db.Products.AsNoTracking()
            .Where(p => p.Id == id && p.IsActive)
            .Select(ToResponse)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Product", id);
    }

    public async Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken)
    {
        var product = Product.Create(request.Name, request.Description, request.Category, request.Price);
        db.Products.Add(product);

        if (request.InitialStock > 0)
        {
            db.InventoryAdjustments.Add(
                product.AdjustStock(request.InitialStock, AdjustmentReason.InitialStock, performedBy: currentUser.Id));
        }

        await db.SaveChangesAsync(cancellationToken);
        return MapToResponse(product);
    }

    public async Task<ProductResponse> UpdateAsync(Guid id, UpdateProductRequest request, CancellationToken cancellationToken)
    {
        var product = await FindActiveAsync(id, cancellationToken);
        product.Update(
            request.Name ?? product.Name,
            request.Description ?? product.Description,
            request.Category ?? product.Category,
            request.Price ?? product.Price);

        await db.SaveChangesAsync(cancellationToken);
        return MapToResponse(product);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var product = await FindActiveAsync(id, cancellationToken);
        product.Deactivate();

        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Adds or removes stock. If another request changed the product at the same time,
    /// the change is retried on fresh data instead of failing.
    /// </summary>
    public async Task<ProductResponse> AdjustStockAsync(Guid id, AdjustStockRequest request, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            var product = await FindActiveAsync(id, cancellationToken);
            db.InventoryAdjustments.Add(
                product.AdjustStock(request.QuantityChange, request.Reason, performedBy: currentUser.Id));

            try
            {
                await db.SaveChangesAsync(cancellationToken);
                return MapToResponse(product);
            }
            catch (DbUpdateConcurrencyException) when (attempt < MaxConcurrencyAttempts)
            {
                db.ChangeTracker.Clear();
                // A short random pause so requests that collided don't retry in lockstep.
                await Task.Delay(Random.Shared.Next(10, 50) * attempt, cancellationToken);
            }
        }
    }

    public async Task<PagedResult<InventoryAdjustmentResponse>> GetHistoryAsync(
        Guid productId,
        PaginationQuery query,
        CancellationToken cancellationToken)
    {
        if (!await db.Products.AnyAsync(p => p.Id == productId, cancellationToken))
        {
            throw new NotFoundException("Product", productId);
        }

        return await db.InventoryAdjustments.AsNoTracking()
            .Where(a => a.ProductId == productId)
            .OrderByDescending(a => a.CreatedAt)
            .ThenBy(a => a.Id)
            .Select(a => new InventoryAdjustmentResponse(
                a.Id, a.QuantityChange, a.StockAfter, a.Reason, a.OrderId, a.PerformedBy, a.CreatedAt))
            .ToPagedResultAsync(query, cancellationToken);
    }

    private async Task<Product> FindActiveAsync(Guid id, CancellationToken cancellationToken)
    {
        return await db.Products.FirstOrDefaultAsync(p => p.Id == id && p.IsActive, cancellationToken)
            ?? throw new NotFoundException("Product", id);
    }

    // Used in queries so EF Core selects only these columns.
    private static readonly Expression<Func<Product, ProductResponse>> ToResponse = p =>
        new ProductResponse(p.Id, p.Name, p.Description, p.Category, p.Price, p.Stock, p.CreatedAt, p.UpdatedAt);

    private static readonly Func<Product, ProductResponse> MapToResponse = ToResponse.Compile();
}
