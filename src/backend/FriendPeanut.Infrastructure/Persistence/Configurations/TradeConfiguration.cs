using FriendPeanut.Domain.Trade;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FriendPeanut.Infrastructure.Persistence.Configurations;

public class TradeDocumentConfiguration : IEntityTypeConfiguration<TradeDocument>
{
    public void Configure(EntityTypeBuilder<TradeDocument> builder)
    {
        builder.ToTable("trade_documents");
        builder.Property(d => d.DocumentNumber).HasMaxLength(100).IsRequired();
        builder.Property(d => d.Type).HasConversion<string>().HasMaxLength(30);
        builder.Property(d => d.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(d => d.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(d => d.TotalAmount).HasColumnType("decimal(18,4)");
        builder.Property(d => d.AllocatedAmount).HasColumnType("decimal(18,4)");
        builder.HasIndex(d => d.DocumentNumber).IsUnique();
        builder.HasMany(d => d.Lines).WithOne().HasForeignKey(l => l.TradeDocumentId);
    }
}

public class TradeDocumentLineConfiguration : IEntityTypeConfiguration<TradeDocumentLine>
{
    public void Configure(EntityTypeBuilder<TradeDocumentLine> builder)
    {
        builder.ToTable("trade_document_lines");
        builder.Property(l => l.Quantity).HasColumnType("decimal(18,4)");
        builder.Property(l => l.UnitPrice).HasColumnType("decimal(18,4)");
        builder.Property(l => l.LineTotal).HasColumnType("decimal(18,4)");
    }
}

public class SettlementConfiguration : IEntityTypeConfiguration<Settlement>
{
    public void Configure(EntityTypeBuilder<Settlement> builder)
    {
        builder.ToTable("trade_settlements");
        builder.Property(s => s.AllocatedAmount).HasColumnType("decimal(18,4)");
        builder.HasIndex(s => new { s.TradeDocumentId, s.CashDocumentId }).IsUnique();
    }
}
