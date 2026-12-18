using FriendPeanut.Domain.Finance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FriendPeanut.Infrastructure.Persistence.Configurations;

public class BalanceEffectConfiguration : IEntityTypeConfiguration<BalanceEffect>
{
    public void Configure(EntityTypeBuilder<BalanceEffect> builder)
    {
        builder.ToTable("finance_balance_effects");
        builder.Property(e => e.SourceDocumentType).HasMaxLength(50).IsRequired();
        builder.Property(e => e.EffectType).HasMaxLength(10).IsRequired();
        builder.Property(e => e.Amount).HasColumnType("decimal(18,4)");
        builder.HasIndex(e => e.SourceDocumentId);
    }
}

public class CurrencyRateHistoryConfiguration : IEntityTypeConfiguration<CurrencyRateHistory>
{
    public void Configure(EntityTypeBuilder<CurrencyRateHistory> builder)
    {
        builder.ToTable("finance_currency_rate_history");
        builder.Property(r => r.Rate).HasColumnType("decimal(18,6)");
        builder.Property(r => r.ApprovedBy).HasMaxLength(100);
        builder.HasIndex(r => r.CurrencyId);
    }
}
