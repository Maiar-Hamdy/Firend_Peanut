using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Infrastructure.Configurations;

public class StockBalanceConfiguration : BaseEntityConfiguration<StockBalance>
{
    public override void Configure(EntityTypeBuilder<StockBalance> builder)
    {
        base.Configure(builder);
        builder.ToTable("stock_balances", "friend_peanut");

        builder.Property(b => b.QuantityBase)
               .HasColumnType("numeric(18,3)")
               .HasColumnName("quantity_base");

        builder.HasIndex(b => new { b.ItemId, b.WarehouseId, b.LotId })
               .IsUnique()
               .HasDatabaseName("ux_stock_balances_item_warehouse_lot");

        builder.Property(b => b.NegativeOverrideAuthorized).HasColumnName("negative_override_authorized");
        builder.Property(b => b.NegativeOverrideReason).HasMaxLength(600).HasColumnName("negative_override_reason");
    }
}
