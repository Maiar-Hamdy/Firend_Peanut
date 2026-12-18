using FriendPeanut.Domain.Finance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FriendPeanut.Infrastructure.Persistence.Configurations;

public class PartyFinancialProfileConfiguration : IEntityTypeConfiguration<PartyFinancialProfile>
{
    public void Configure(EntityTypeBuilder<PartyFinancialProfile> builder)
    {
        builder.ToTable("finance_party_profiles");
        builder.Property(p => p.TaxNumber).HasMaxLength(50);
        builder.Property(p => p.CreditLimit).HasColumnType("decimal(18,4)");
        builder.HasIndex(p => p.PartyId).IsUnique();
    }
}
