using FriendPeanut.Domain.Identity;
using FriendPeanut.Domain.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FriendPeanut.Infrastructure.Persistence.Configurations;

/// <summary>Fluent mapping for <c>import_batches</c> (OPS-05/06; DATA §7).</summary>
public sealed class ImportBatchConfiguration : IEntityTypeConfiguration<ImportBatch>
{
    public void Configure(EntityTypeBuilder<ImportBatch> builder)
    {
        builder.ToTable("import_batches");
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).HasColumnName("id");
        builder.Property(b => b.SourceName).HasColumnName("source_name").IsRequired().HasMaxLength(256);
        builder.Property(b => b.SourceFingerprint).HasColumnName("source_fingerprint").IsRequired().HasMaxLength(256);
        builder.Property(b => b.Status).HasColumnName("status").HasConversion<string>().IsRequired();
        builder.Property(b => b.CreatedByUserId).HasColumnName("created_by_user_id").IsRequired();
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(b => b.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(b => b.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(b => b.AcceptedByUserId).HasColumnName("accepted_by_user_id");
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(b => b.AcceptedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(b => b.AcceptedAtUtc).HasColumnName("accepted_at_utc");
    }
}

/// <summary>Fluent mapping for <c>import_mapping_rows</c> (OPS-05; DATA §7). Unique (batch, entity, source key) is the re-import dedup guarantee.</summary>
public sealed class ImportMappingRowConfiguration : IEntityTypeConfiguration<ImportMappingRow>
{
    public void Configure(EntityTypeBuilder<ImportMappingRow> builder)
    {
        builder.ToTable("import_mapping_rows");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnName("id");
        builder.Property(r => r.BatchId).HasColumnName("batch_id").IsRequired();
        builder.HasOne<ImportBatch>()
            .WithMany()
            .HasForeignKey(r => r.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(r => r.EntityType).HasColumnName("entity_type").IsRequired().HasMaxLength(64);
        builder.Property(r => r.SourceKey).HasColumnName("source_key").IsRequired().HasMaxLength(256);
        builder.HasIndex(r => new { r.BatchId, r.EntityType, r.SourceKey })
            .IsUnique()
            .HasDatabaseName("ux_import_rows_batch_entity_key");
        builder.Property(r => r.TargetKey).HasColumnName("target_key").HasMaxLength(256);
        builder.Property(r => r.PayloadJson).HasColumnName("payload_json").HasColumnType("text").IsRequired();
        builder.Property(r => r.RowHash).HasColumnName("row_hash").IsRequired().HasMaxLength(128);
        builder.Property(r => r.Status).HasColumnName("status").HasConversion<string>().IsRequired();
        builder.Property(r => r.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
    }
}

/// <summary>Fluent mapping for <c>import_errors</c> (OPS-05; DATA §7).</summary>
public sealed class ImportErrorConfiguration : IEntityTypeConfiguration<ImportError>
{
    public void Configure(EntityTypeBuilder<ImportError> builder)
    {
        builder.ToTable("import_errors");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id");
        builder.Property(e => e.BatchId).HasColumnName("batch_id").IsRequired();
        builder.HasOne<ImportBatch>()
            .WithMany()
            .HasForeignKey(e => e.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(e => e.RowReference).HasColumnName("row_reference").HasMaxLength(256);
        builder.Property(e => e.ErrorCode).HasColumnName("error_code").IsRequired().HasMaxLength(64);
        builder.Property(e => e.Detail).HasColumnName("detail").IsRequired().HasMaxLength(512);
        builder.Property(e => e.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
    }
}

/// <summary>Fluent mapping for <c>reconciliation_reports</c> (OPS-06).</summary>
public sealed class ReconciliationReportConfiguration : IEntityTypeConfiguration<ReconciliationReport>
{
    public void Configure(EntityTypeBuilder<ReconciliationReport> builder)
    {
        builder.ToTable("reconciliation_reports");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnName("id");
        builder.Property(r => r.BatchId).HasColumnName("batch_id").IsRequired();
        builder.HasOne<ImportBatch>()
            .WithMany()
            .HasForeignKey(r => r.BatchId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(r => r.ReportJson).HasColumnName("report_json").HasColumnType("text").IsRequired();
        builder.Property(r => r.DiscrepancyCount).HasColumnName("discrepancy_count").IsRequired();
        builder.Property(r => r.CreatedByUserId).HasColumnName("created_by_user_id").IsRequired();
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(r => r.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(r => r.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
    }
}
