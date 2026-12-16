using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Infrastructure.Configurations;

public class StockDocumentLineConfiguration : BaseEntityConfiguration<StockDocumentLine>
{
    public override void Configure(EntityTypeBuilder<StockDocumentLine> builder)
    {
        base.Configure(builder);
        builder.ToTable("stock_document_lines", "friend_peanut");

        builder.Property(d => d.LineNo).HasColumnName("line_no");
        builder.Property(d => d.ItemId).HasColumnName("item_id");
        builder.Property(d => d.LotId).HasColumnName("lot_id");
        builder.Property(d => d.Direction).HasColumnName("direction");
        builder.Property(d => d.ItemNameSnapshot).HasColumnName("item_name_snapshot").HasMaxLength(200);

        // Map Value Object: EnteredQuantity
        builder.OwnsOne(d => d.EnteredQuantity, q => {
            q.Property(p => p.Value).HasColumnName("quantity_entered").HasColumnType("numeric(18,3)");
            q.Property(p => p.UnitCode).HasColumnName("unit_code").HasMaxLength(20);
        });

        // Map Value Object: BaseQuantity
        builder.OwnsOne(d => d.BaseQuantity, q => {
            q.Property(p => p.Value).HasColumnName("quantity_base").HasColumnType("numeric(18,3)");
            q.Property(p => p.UnitCode).HasColumnName("base_unit_code").HasMaxLength(20);
        });

        // Map Value Object: UnitPrice (Money)
        builder.OwnsOne(d => d.UnitPrice, m => {
            m.Property(p => p.Amount).HasColumnName("unit_price").HasColumnType("numeric(18,4)");
            m.Property(p => p.Currency).HasColumnName("currency").HasMaxLength(3);
        });
    }
}
