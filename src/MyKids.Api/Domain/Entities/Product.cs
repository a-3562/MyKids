using MyKids.Api.Domain.Enums;
using MyKids.Api.Domain.Exceptions;

namespace MyKids.Api.Domain.Entities;

public class Product : IAuditable
{
    private Product()
    {
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public string Category { get; private set; } = string.Empty;

    public decimal Price { get; private set; }

    public int Stock { get; private set; }

    public bool IsActive { get; private set; }

    /// <summary>
    /// Optimistic concurrency token. Regenerated on every change so EF Core only
    /// writes the row if nobody else changed it since it was read.
    /// </summary>
    public Guid Version { get; private set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public static Product Create(string name, string? description, string category, decimal price)
    {
        var product = new Product
        {
            Id = Guid.NewGuid(),
            IsActive = true,
            Version = Guid.NewGuid()
        };
        product.SetDetails(name, description, category, price);
        return product;
    }

    public void Update(string name, string? description, string category, decimal price)
    {
        SetDetails(name, description, category, price);
        Version = Guid.NewGuid();
    }

    public void Deactivate()
    {
        IsActive = false;
        Version = Guid.NewGuid();
    }

    /// <summary>
    /// Changes stock by <paramref name="quantityChange"/> (positive adds, negative removes)
    /// and returns the history record describing the change.
    /// </summary>
    public InventoryAdjustment AdjustStock(
        int quantityChange,
        AdjustmentReason reason,
        Guid? orderId = null,
        Guid? performedBy = null)
    {
        if (quantityChange == 0)
        {
            throw new BusinessRuleException("Quantity change must not be zero.");
        }

        if (Stock + quantityChange < 0)
        {
            throw new ConflictException($"Insufficient stock for '{Name}'. Available: {Stock}.");
        }

        Stock += quantityChange;
        Version = Guid.NewGuid();

        return InventoryAdjustment.Create(Id, quantityChange, Stock, reason, orderId, performedBy);
    }

    private void SetDetails(string name, string? description, string category, decimal price)
    {
        if (price <= 0)
        {
            throw new BusinessRuleException("Price must be greater than zero.");
        }

        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        Category = category.Trim();
        Price = price;
    }
}
