using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Infrastructure.Configurations;

public class StockDocumentConfiguration : BaseEntityConfiguration<StockDocument>
{
    public override void Configure(EntityTypeBuilder<StockDocument> builder)
    {
        base.Configure(builder);
        builder.ToTable("stock_documents", "friend_peanut");

        builder.Property(d => d.DocumentNo).HasMaxLength(60).HasColumnName("document_no");
        builder.Property(d => d.MovementType).HasMaxLength(40).HasColumnName("movement_type");
        
        builder.HasMany(d => d.Lines)
               .WithOne()
               .HasForeignKey("StockDocumentId")
               .OnDelete(DeleteBehavior.Restrict);
    }
}
