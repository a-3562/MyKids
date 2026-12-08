using MyKids.Api.Domain.Enums;

namespace MyKids.Api.Domain.Entities;

public class InventoryAdjustment
{
    private InventoryAdjustment()
    {
    }

    public Guid Id { get; private set; }

    public Guid ProductId { get; private set; }

    public int QuantityChange { get; private set; }

    public int StockAfter { get; private set; }

    public AdjustmentReason Reason { get; private set; }

    public Guid? OrderId { get; private set; }

    public Guid? PerformedBy { get; private set; }

    public DateTime CreatedAt { get; private set; }

    internal static InventoryAdjustment Create(
        Guid productId,
        int quantityChange,
        int stockAfter,
        AdjustmentReason reason,
        Guid? orderId,
        Guid? performedBy)
    {
        return new InventoryAdjustment
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            QuantityChange = quantityChange,
            StockAfter = stockAfter,
            Reason = reason,
            OrderId = orderId,
            PerformedBy = performedBy,
            CreatedAt = DateTime.UtcNow
        };
    }
}
