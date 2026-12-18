using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FriendPeanut.Infrastructure.Persistence.Configurations;

/// <summary>Fluent mapping for <c>audit_events</c> (DATA §3): append-only security audit.</summary>
public sealed class AuditEventRecordConfiguration : IEntityTypeConfiguration<AuditEventRecord>
{
    public void Configure(EntityTypeBuilder<AuditEventRecord> builder)
    {
        builder.ToTable("audit_events");
        builder.HasKey(record => record.Id);
        builder.Property(record => record.Id).HasColumnName("id");
        builder.Property(record => record.OccurredAtUtc).HasColumnName("occurred_at_utc").IsRequired();
        builder.Property(record => record.ActorUserId).HasColumnName("actor_user_id");
        builder.Property(record => record.Action).HasColumnName("action").IsRequired().HasMaxLength(128);
        builder.Property(record => record.Target).HasColumnName("target").HasMaxLength(256);
        builder.Property(record => record.TraceId).HasColumnName("trace_id").HasMaxLength(128);
        builder.HasIndex(record => record.OccurredAtUtc).HasDatabaseName("ix_audit_events_occurred_at_utc");
    }
}
