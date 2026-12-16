using FriendPeanut.Domain.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FriendPeanut.Infrastructure.Persistence.Configurations;

/// <summary>Fluent mapping for <c>outbox_messages</c> (PLT-04; DATA §3).</summary>
public sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).HasColumnName("id");
        builder.Property(m => m.EventType).HasColumnName("event_type").IsRequired().HasMaxLength(128);
        builder.Property(m => m.SchemaVersion).HasColumnName("schema_version").IsRequired();
        builder.Property(m => m.ResourceType).HasColumnName("resource_type").IsRequired().HasMaxLength(64);
        builder.Property(m => m.ResourceId).HasColumnName("resource_id").IsRequired();
        builder.Property(m => m.ResourceVersion).HasColumnName("resource_version").IsRequired().HasMaxLength(32);
        builder.Property(m => m.PayloadJson).HasColumnName("payload_json").HasColumnType("text").IsRequired();
        builder.Property(m => m.OccurredAtUtc).HasColumnName("occurred_at_utc").IsRequired();
        builder.Property(m => m.AvailableAtUtc).HasColumnName("available_at_utc").IsRequired();
        builder.Property(m => m.LeaseExpiresAtUtc).HasColumnName("lease_expires_at_utc");
        builder.Property(m => m.LeaseOwner).HasColumnName("lease_owner").HasMaxLength(128);
        builder.Property(m => m.AttemptCount).HasColumnName("attempt_count").IsRequired();
        builder.Property(m => m.DeadLetteredAtUtc).HasColumnName("dead_lettered_at_utc");
        builder.HasIndex(m => new { m.AvailableAtUtc, m.OccurredAtUtc }).HasDatabaseName("ix_outbox_messages_due");
    }
}
