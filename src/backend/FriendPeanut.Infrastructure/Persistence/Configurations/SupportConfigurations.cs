using FriendPeanut.Domain.Identity;
using FriendPeanut.Domain.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FriendPeanut.Infrastructure.Persistence.Configurations;

/// <summary>Fluent mapping for <c>managed_assets</c> (SUP-01/04; DATA §7).</summary>
public sealed class ManagedAssetConfiguration : IEntityTypeConfiguration<ManagedAsset>
{
    public void Configure(EntityTypeBuilder<ManagedAsset> builder)
    {
        builder.ToTable("managed_assets");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("id");
        builder.Property(a => a.Name).HasColumnName("name").IsRequired().HasMaxLength(128);
        builder.Property(a => a.AssetType).HasColumnName("asset_type").IsRequired().HasMaxLength(64);
        builder.Property(a => a.ObservedVersion).HasColumnName("observed_version").HasMaxLength(64);
        builder.Property(a => a.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
    }
}

/// <summary>Fluent mapping for <c>asset_capabilities</c> (SUP-04/12; DATA §7).</summary>
public sealed class AssetCapabilityConfiguration : IEntityTypeConfiguration<AssetCapability>
{
    public void Configure(EntityTypeBuilder<AssetCapability> builder)
    {
        builder.ToTable("asset_capabilities");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("id");
        builder.Property(c => c.AssetId).HasColumnName("asset_id").IsRequired();
        builder.HasOne<ManagedAsset>()
            .WithMany()
            .HasForeignKey(c => c.AssetId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(c => c.SettingCode).HasColumnName("setting_code").IsRequired().HasMaxLength(128);
        builder.HasIndex(c => new { c.AssetId, c.SettingCode }).IsUnique().HasDatabaseName("ux_asset_capabilities_asset_setting");
        builder.Property(c => c.IsReadable).HasColumnName("is_readable").IsRequired();
        builder.Property(c => c.IsWritable).HasColumnName("is_writable").IsRequired();
        builder.Property(c => c.UnsupportedReason).HasColumnName("unsupported_reason").HasMaxLength(512);
        builder.Property(c => c.ObservedVersion).HasColumnName("observed_version").HasMaxLength(64);
        builder.Property(c => c.ObservedAtUtc).HasColumnName("observed_at_utc").IsRequired();
    }
}

/// <summary>Fluent mapping for <c>device_heartbeats</c> (SUP-01; DATA §7).</summary>
public sealed class DeviceHeartbeatConfiguration : IEntityTypeConfiguration<DeviceHeartbeat>
{
    public void Configure(EntityTypeBuilder<DeviceHeartbeat> builder)
    {
        builder.ToTable("device_heartbeats");
        builder.HasKey(h => h.Id);
        builder.Property(h => h.Id).HasColumnName("id");
        builder.Property(h => h.DeviceId).HasColumnName("device_id").IsRequired();
        builder.HasOne<Device>()
            .WithMany()
            .HasForeignKey(h => h.DeviceId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(h => h.AppVersion).HasColumnName("app_version").HasMaxLength(64);
        builder.Property(h => h.AgentVersion).HasColumnName("agent_version").HasMaxLength(64);
        builder.Property(h => h.ClientObservedAtUtc).HasColumnName("client_observed_at_utc").IsRequired();
        builder.Property(h => h.ServerReceivedAtUtc).HasColumnName("server_received_at_utc").IsRequired();
        builder.HasIndex(h => new { h.DeviceId, h.ServerReceivedAtUtc }).HasDatabaseName("ix_device_heartbeats_device_seen");
    }
}

/// <summary>Fluent mapping for <c>telemetry_streams</c> (SUP-03; DATA §7).</summary>
public sealed class TelemetryStreamConfiguration : IEntityTypeConfiguration<TelemetryStream>
{
    public void Configure(EntityTypeBuilder<TelemetryStream> builder)
    {
        builder.ToTable("telemetry_streams");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnName("id");
        builder.Property(s => s.DeviceId).HasColumnName("device_id").IsRequired();
        builder.HasOne<Device>()
            .WithMany()
            .HasForeignKey(s => s.DeviceId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(s => s.StreamId).HasColumnName("stream_id").IsRequired().HasMaxLength(128);
        builder.HasIndex(s => new { s.DeviceId, s.StreamId }).IsUnique().HasDatabaseName("ux_telemetry_streams_device_stream");
        builder.Property(s => s.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
    }
}

/// <summary>Fluent mapping for <c>client_log_events</c> (SUP-02/03; DATA §7). Unique (device, stream, sequence) is the dedup guarantee.</summary>
public sealed class ClientLogEventConfiguration : IEntityTypeConfiguration<ClientLogEvent>
{
    public void Configure(EntityTypeBuilder<ClientLogEvent> builder)
    {
        builder.ToTable("client_log_events");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id");
        builder.Property(e => e.DeviceId).HasColumnName("device_id").IsRequired();
        builder.HasOne<Device>()
            .WithMany()
            .HasForeignKey(e => e.DeviceId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(e => e.StreamId).HasColumnName("stream_id").IsRequired().HasMaxLength(128);
        builder.Property(e => e.Sequence).HasColumnName("sequence").IsRequired();
        builder.HasIndex(e => new { e.DeviceId, e.StreamId, e.Sequence }).IsUnique().HasDatabaseName("ux_client_log_events_device_stream_sequence");
        builder.Property(e => e.SessionId).HasColumnName("session_id");
        builder.Property(e => e.AppVersion).HasColumnName("app_version").HasMaxLength(64);
        builder.Property(e => e.Platform).HasColumnName("platform").HasMaxLength(64);
        builder.Property(e => e.Component).HasColumnName("component").IsRequired().HasMaxLength(128);
        builder.Property(e => e.Level).HasColumnName("level").IsRequired().HasMaxLength(32);
        builder.Property(e => e.EventCode).HasColumnName("event_code").IsRequired().HasMaxLength(128);
        builder.Property(e => e.Message).HasColumnName("message").HasMaxLength(512);
        builder.Property(e => e.PropertiesJson).HasColumnName("properties_json").HasColumnType("text");
        builder.Property(e => e.TraceId).HasColumnName("trace_id").HasMaxLength(128);
        builder.Property(e => e.ClientOccurredAtUtc).HasColumnName("client_occurred_at_utc").IsRequired();
        builder.Property(e => e.ServerReceivedAtUtc).HasColumnName("server_received_at_utc").IsRequired();
        builder.HasIndex(e => e.ServerReceivedAtUtc).HasDatabaseName("ix_client_log_events_server_received_at_utc");
        builder.HasIndex(e => e.TraceId).HasDatabaseName("ix_client_log_events_trace_id");
    }
}

/// <summary>Fluent mapping for <c>telemetry_ingest_receipts</c> (SUP-03; DATA §7).</summary>
public sealed class TelemetryIngestReceiptConfiguration : IEntityTypeConfiguration<TelemetryIngestReceipt>
{
    public void Configure(EntityTypeBuilder<TelemetryIngestReceipt> builder)
    {
        builder.ToTable("telemetry_ingest_receipts");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnName("id");
        builder.Property(r => r.DeviceId).HasColumnName("device_id").IsRequired();
        builder.HasOne<Device>()
            .WithMany()
            .HasForeignKey(r => r.DeviceId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(r => r.StreamId).HasColumnName("stream_id").IsRequired().HasMaxLength(128);
        builder.HasIndex(r => new { r.DeviceId, r.StreamId }).IsUnique().HasDatabaseName("ux_telemetry_receipts_device_stream");
        builder.Property(r => r.HighestContiguousSequence).HasColumnName("highest_contiguous_sequence").IsRequired();
        builder.Property(r => r.UpdatedAtUtc).HasColumnName("updated_at_utc").IsRequired();
    }
}

/// <summary>Fluent mapping for <c>network_change_plans</c> (SUP-04/06; DATA §7).</summary>
public sealed class NetworkChangePlanConfiguration : IEntityTypeConfiguration<NetworkChangePlan>
{
    public void Configure(EntityTypeBuilder<NetworkChangePlan> builder)
    {
        builder.ToTable("network_change_plans");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("id");
        builder.Property(p => p.TargetAssetId).HasColumnName("target_asset_id").IsRequired();
        builder.HasOne<ManagedAsset>()
            .WithMany()
            .HasForeignKey(p => p.TargetAssetId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(p => p.DesiredConfigurationJson).HasColumnName("desired_configuration_json").HasColumnType("text").IsRequired();
        builder.Property(p => p.ExpectedObservedVersion).HasColumnName("expected_observed_version").IsRequired().HasMaxLength(64);
        builder.Property(p => p.PlanHash).HasColumnName("plan_hash").IsRequired().HasMaxLength(128);
        builder.Property(p => p.CreatedByUserId).HasColumnName("created_by_user_id").IsRequired();
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(p => p.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(p => p.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
    }
}

/// <summary>Fluent mapping for <c>operations_jobs</c> (SUP-05/06; DATA §7).</summary>
public sealed class OperationsJobConfiguration : IEntityTypeConfiguration<OperationsJob>
{
    public void Configure(EntityTypeBuilder<OperationsJob> builder)
    {
        builder.ToTable("operations_jobs");
        builder.HasKey(j => j.Id);
        builder.Property(j => j.Id).HasColumnName("id");
        builder.Property(j => j.OperationType).HasColumnName("operation_type").IsRequired().HasMaxLength(64);
        builder.Property(j => j.TargetAssetId).HasColumnName("target_asset_id").IsRequired();
        builder.HasOne<ManagedAsset>()
            .WithMany()
            .HasForeignKey(j => j.TargetAssetId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(j => j.ActorUserId).HasColumnName("actor_user_id").IsRequired();
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(j => j.ActorUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(j => j.SessionId).HasColumnName("session_id");
        builder.Property(j => j.PlanId).HasColumnName("plan_id");
        builder.HasOne<NetworkChangePlan>()
            .WithMany()
            .HasForeignKey(j => j.PlanId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(j => j.ParametersJson).HasColumnName("parameters_json").HasColumnType("text").IsRequired();
        builder.Property(j => j.PlanHash).HasColumnName("plan_hash").IsRequired().HasMaxLength(128);
        builder.Property(j => j.Reason).HasColumnName("reason").IsRequired().HasMaxLength(512);
        builder.Property(j => j.State).HasColumnName("state").HasConversion<string>().IsRequired();
        builder.Property(j => j.ErrorCode).HasColumnName("error_code").HasMaxLength(128);
        builder.Property(j => j.StepCode).HasColumnName("step_code").HasMaxLength(128);
        builder.Property(j => j.RollbackArmed).HasColumnName("rollback_armed").IsRequired();
        builder.Property(j => j.ConfirmationRequired).HasColumnName("confirmation_required").IsRequired();
        builder.Property(j => j.ConfirmationNonceHash).HasColumnName("confirmation_nonce_hash").HasMaxLength(128);
        builder.Property(j => j.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
        builder.Property(j => j.UpdatedAtUtc).HasColumnName("updated_at_utc").IsRequired();
        builder.Property(j => j.StartedAtUtc).HasColumnName("started_at_utc");
        builder.Property(j => j.CompletedAtUtc).HasColumnName("completed_at_utc");
        builder.HasIndex(j => j.State).HasDatabaseName("ix_operations_jobs_state");
    }
}

/// <summary>Fluent mapping for <c>operations_job_steps</c> (SUP-05/06; DATA §7).</summary>
public sealed class OperationsJobStepConfiguration : IEntityTypeConfiguration<OperationsJobStep>
{
    public void Configure(EntityTypeBuilder<OperationsJobStep> builder)
    {
        builder.ToTable("operations_job_steps");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnName("id");
        builder.Property(s => s.JobId).HasColumnName("job_id").IsRequired();
        builder.HasOne<OperationsJob>()
            .WithMany()
            .HasForeignKey(s => s.JobId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(s => s.StepCode).HasColumnName("step_code").IsRequired().HasMaxLength(128);
        builder.Property(s => s.Detail).HasColumnName("detail").HasMaxLength(512);
        builder.Property(s => s.OccurredAtUtc).HasColumnName("occurred_at_utc").IsRequired();
    }
}

/// <summary>Fluent mapping for <c>used_operation_nonces</c> (SUP-05; DATA §7).</summary>
public sealed class UsedOperationNonceConfiguration : IEntityTypeConfiguration<UsedOperationNonce>
{
    public void Configure(EntityTypeBuilder<UsedOperationNonce> builder)
    {
        builder.ToTable("used_operation_nonces");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id).HasColumnName("id");
        builder.Property(n => n.JobId).HasColumnName("job_id").IsRequired();
        builder.HasOne<OperationsJob>()
            .WithMany()
            .HasForeignKey(n => n.JobId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(n => n.NonceHash).HasColumnName("nonce_hash").IsRequired().HasMaxLength(128);
        builder.HasIndex(n => n.NonceHash).IsUnique().HasDatabaseName("ux_used_operation_nonces_nonce_hash");
        builder.Property(n => n.UsedAtUtc).HasColumnName("used_at_utc").IsRequired();
    }
}

/// <summary>Fluent mapping for <c>backup_runs</c> (SUP-09; DATA §7).</summary>
public sealed class BackupRunConfiguration : IEntityTypeConfiguration<BackupRun>
{
    public void Configure(EntityTypeBuilder<BackupRun> builder)
    {
        builder.ToTable("backup_runs");
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).HasColumnName("id");
        builder.Property(b => b.Status).HasColumnName("status").IsRequired().HasMaxLength(64);
        builder.Property(b => b.ArtifactReference).HasColumnName("artifact_reference").HasMaxLength(512);
        builder.Property(b => b.SizeBytes).HasColumnName("size_bytes");
        builder.Property(b => b.Error).HasColumnName("error").HasMaxLength(512);
        builder.Property(b => b.StartedAtUtc).HasColumnName("started_at_utc").IsRequired();
        builder.Property(b => b.CompletedAtUtc).HasColumnName("completed_at_utc");
    }
}

/// <summary>Fluent mapping for <c>restore_drills</c> (SUP-09; DATA §7).</summary>
public sealed class RestoreDrillConfiguration : IEntityTypeConfiguration<RestoreDrill>
{
    public void Configure(EntityTypeBuilder<RestoreDrill> builder)
    {
        builder.ToTable("restore_drills");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).HasColumnName("id");
        builder.Property(d => d.Status).HasColumnName("status").IsRequired().HasMaxLength(64);
        builder.Property(d => d.Detail).HasColumnName("detail").HasMaxLength(1024);
        builder.Property(d => d.StartedAtUtc).HasColumnName("started_at_utc").IsRequired();
        builder.Property(d => d.CompletedAtUtc).HasColumnName("completed_at_utc");
        builder.Property(d => d.MeasuredDurationSeconds).HasColumnName("measured_duration_seconds");
        builder.Property(d => d.MeasuredRpoMinutes).HasColumnName("measured_rpo_minutes").HasColumnType("numeric(18,3)");
    }
}

/// <summary>Fluent mapping for <c>release_manifests</c> (SUP-10; DATA §7).</summary>
public sealed class ReleaseManifestConfiguration : IEntityTypeConfiguration<ReleaseManifest>
{
    public void Configure(EntityTypeBuilder<ReleaseManifest> builder)
    {
        builder.ToTable("release_manifests");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).HasColumnName("id");
        builder.Property(m => m.Version).HasColumnName("version").IsRequired().HasMaxLength(64);
        builder.Property(m => m.ManifestJson).HasColumnName("manifest_json").HasColumnType("text").IsRequired();
        builder.Property(m => m.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
    }
}

/// <summary>Fluent mapping for <c>release_jobs</c> (SUP-10; DATA §7).</summary>
public sealed class ReleaseJobConfiguration : IEntityTypeConfiguration<ReleaseJob>
{
    public void Configure(EntityTypeBuilder<ReleaseJob> builder)
    {
        builder.ToTable("release_jobs");
        builder.HasKey(j => j.Id);
        builder.Property(j => j.Id).HasColumnName("id");
        builder.Property(j => j.ManifestId).HasColumnName("manifest_id").IsRequired();
        builder.HasOne<ReleaseManifest>()
            .WithMany()
            .HasForeignKey(j => j.ManifestId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(j => j.State).HasColumnName("state").IsRequired().HasMaxLength(64);
        builder.Property(j => j.CreatedByUserId).HasColumnName("created_by_user_id").IsRequired();
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(j => j.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(j => j.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
    }
}

/// <summary>Fluent mapping for <c>diagnostic_bundle_jobs</c> (SUP-03; DATA §7).</summary>
public sealed class DiagnosticBundleJobConfiguration : IEntityTypeConfiguration<DiagnosticBundleJob>
{
    public void Configure(EntityTypeBuilder<DiagnosticBundleJob> builder)
    {
        builder.ToTable("diagnostic_bundle_jobs");
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).HasColumnName("id");
        builder.Property(b => b.CreatedByUserId).HasColumnName("created_by_user_id").IsRequired();
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(b => b.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(b => b.FilterSummary).HasColumnName("filter_summary").IsRequired().HasMaxLength(512);
        builder.Property(b => b.EventCount).HasColumnName("event_count").IsRequired();
        builder.Property(b => b.Content).HasColumnName("content").HasColumnType("text").IsRequired();
        builder.Property(b => b.CreatedAtUtc).HasColumnName("created_at_utc").IsRequired();
    }
}
