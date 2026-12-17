using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Infrastructure.Configurations;

/// <summary>
/// EF Core configuration for StockBalance entity.
/// Aligned with new StockBalance structure using Value Objects.
/// </summary>
public class StockBalanceConfiguration : IEntityTypeConfiguration<StockBalance>
{
    public void Configure(EntityTypeBuilder<StockBalance> builder)
    {
        builder.ToTable("stock_balances", "friend_peanut");

        // Primary key
        builder.HasKey(b => b.Id);

        // Foreign keys
        builder.Property(b => b.ItemId).HasColumnName("item_id").IsRequired();
        builder.Property(b => b.WarehouseId).HasColumnName("warehouse_id").IsRequired();
        builder.Property(b => b.LotId).HasColumnName("lot_id");

        // Value Object: OnHandQuantity (Complex Type)
        builder.OwnsOne(b => b.OnHandQuantity, q =>
        {
            q.Property(p => p.Value).HasColumnName("on_hand_quantity").HasColumnType("numeric(18,3)").IsRequired();
            q.Property(p => p.UnitCode).HasColumnName("on_hand_unit_code").HasMaxLength(20).IsRequired();
        });

        // Value Object: ReservedQuantity (Complex Type)
        builder.OwnsOne(b => b.ReservedQuantity, q =>
        {
            q.Property(p => p.Value).HasColumnName("reserved_quantity").HasColumnType("numeric(18,3)").HasDefaultValue(0m);
            q.Property(p => p.UnitCode).HasColumnName("reserved_unit_code").HasMaxLength(20);
        });

        // AvailableQuantity is a computed property (not mapped)
        builder.Ignore(b => b.AvailableQuantity);

        // Domain events are transient (not persisted)
        builder.Ignore(b => b.DomainEvents);

        // Indexes for performance
        builder.HasIndex(b => new { b.ItemId, b.WarehouseId, b.LotId })
            .IsUnique()
            .HasDatabaseName("IX_stock_balances_item_warehouse_lot");

        builder.HasIndex(b => b.ItemId)
            .HasDatabaseName("IX_stock_balances_item_id");

        builder.HasIndex(b => b.WarehouseId)
            .HasDatabaseName("IX_stock_balances_warehouse_id");
    }
}
