using FriendPeanut.Domain.Finance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FriendPeanut.Infrastructure.Persistence.Configurations;

public class JournalEntryConfiguration : IEntityTypeConfiguration<JournalEntry>
{
    public void Configure(EntityTypeBuilder<JournalEntry> builder)
    {
        builder.ToTable("finance_journal_entries");
        builder.Property(j => j.ReferenceNumber).HasMaxLength(100).IsRequired();
        builder.Property(j => j.Description).HasMaxLength(1000).IsRequired();
        builder.Property(j => j.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(j => j.IdempotencyKey).HasMaxLength(200);
        builder.HasIndex(j => j.IdempotencyKey).IsUnique().HasFilter("\"IdempotencyKey\" IS NOT NULL");
        builder.HasMany(j => j.Lines).WithOne().HasForeignKey(l => l.JournalEntryId);
    }
}

public class JournalLineConfiguration : IEntityTypeConfiguration<JournalLine>
{
    public void Configure(EntityTypeBuilder<JournalLine> builder)
    {
        builder.ToTable("finance_journal_lines");
        builder.Property(l => l.Debit).HasColumnType("decimal(18,4)");
        builder.Property(l => l.Credit).HasColumnType("decimal(18,4)");
    }
}
