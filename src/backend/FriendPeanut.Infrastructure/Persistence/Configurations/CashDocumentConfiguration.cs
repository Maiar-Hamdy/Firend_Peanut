using FriendPeanut.Domain.Finance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FriendPeanut.Infrastructure.Persistence.Configurations;

public class CashDocumentConfiguration : IEntityTypeConfiguration<CashDocument>
{
    public void Configure(EntityTypeBuilder<CashDocument> builder)
    {
        builder.ToTable("finance_cash_documents");
        builder.Property(d => d.DocumentNumber).HasMaxLength(100).IsRequired();
        builder.Property(d => d.Amount).HasColumnType("decimal(18,4)");
        builder.Property(d => d.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(d => d.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(d => d.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(d => d.IdempotencyKey).HasMaxLength(200);
        builder.HasIndex(d => d.IdempotencyKey).IsUnique().HasFilter("\"IdempotencyKey\" IS NOT NULL");
        builder.HasIndex(d => d.DocumentNumber).IsUnique();
    }
}
