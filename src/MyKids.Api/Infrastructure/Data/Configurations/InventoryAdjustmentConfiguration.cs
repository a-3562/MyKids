using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyKids.Api.Domain.Entities;

namespace MyKids.Api.Infrastructure.Data.Configurations;

public class InventoryAdjustmentConfiguration : IEntityTypeConfiguration<InventoryAdjustment>
{
    public void Configure(EntityTypeBuilder<InventoryAdjustment> builder)
    {
        builder.ToTable("InventoryAdjustments", table =>
        {
            table.HasCheckConstraint("CK_InventoryAdjustments_QuantityChange_NonZero", "[QuantityChange] <> 0");
            table.HasCheckConstraint("CK_InventoryAdjustments_StockAfter_NonNegative", "[StockAfter] >= 0");
        });

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();

        builder.Property(a => a.QuantityChange).IsRequired();
        builder.Property(a => a.StockAfter).IsRequired();
        builder.Property(a => a.CreatedAt).IsRequired();

        builder.Property(a => a.Reason)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(a => a.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Order>()
            .WithMany()
            .HasForeignKey(a => a.OrderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(a => a.PerformedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
