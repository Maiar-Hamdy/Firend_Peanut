using FriendPeanut.Domain.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FriendPeanut.Infrastructure.Configurations;

public class StockDocumentConfiguration : IEntityTypeConfiguration<StockDocument>
{
    public void Configure(EntityTypeBuilder<StockDocument> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.DocumentNo).IsRequired().HasMaxLength(50);
        builder.Property(x => x.ReferenceType).IsRequired().HasMaxLength(100);
        builder.Property(x => x.DocumentDate).IsRequired();
        
        builder.HasIndex(x => x.DocumentNo).IsUnique();
        builder.HasIndex(x => new { x.WarehouseId, x.DocumentDate });
        
        builder.HasMany(x => x.Lines)
            .WithOne()
            .HasForeignKey(x => x.StockDocumentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
