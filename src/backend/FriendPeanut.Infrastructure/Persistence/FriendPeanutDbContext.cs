using FriendPeanut.Domain.Identity;
using FriendPeanut.Domain.Support;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Infrastructure.Persistence;

/// <summary>
/// PostgreSQL schema context. EF Fluent configurations and reviewed
/// migrations own the schema (CHARTER §4); no startup DDL is ever issued.
/// </summary>
public sealed class FriendPeanutDbContext : DbContext
{
    public FriendPeanutDbContext(DbContextOptions<FriendPeanutDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();

    public DbSet<AuditEventRecord> AuditEvents => Set<AuditEventRecord>();

    public DbSet<UserSession> Sessions => Set<UserSession>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Device> Devices => Set<Device>();

    public DbSet<DeviceCertificate> DeviceCertificates => Set<DeviceCertificate>();

    public DbSet<DeviceEnrollment> DeviceEnrollments => Set<DeviceEnrollment>();

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<Permission> Permissions => Set<Permission>();

    public DbSet<UserRole> UserRoles => Set<UserRole>();

    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    public DbSet<ResourceGrant> ResourceGrants => Set<ResourceGrant>();

    public DbSet<ManagedAsset> ManagedAssets => Set<ManagedAsset>();

    public DbSet<AssetCapability> AssetCapabilities => Set<AssetCapability>();

    public DbSet<DeviceHeartbeat> DeviceHeartbeats => Set<DeviceHeartbeat>();

    public DbSet<TelemetryStream> TelemetryStreams => Set<TelemetryStream>();

    public DbSet<ClientLogEvent> ClientLogEvents => Set<ClientLogEvent>();

    public DbSet<TelemetryIngestReceipt> TelemetryIngestReceipts => Set<TelemetryIngestReceipt>();

    public DbSet<NetworkChangePlan> NetworkChangePlans => Set<NetworkChangePlan>();

    public DbSet<OperationsJob> OperationsJobs => Set<OperationsJob>();

    public DbSet<OperationsJobStep> OperationsJobSteps => Set<OperationsJobStep>();

    public DbSet<UsedOperationNonce> UsedOperationNonces => Set<UsedOperationNonce>();

    public DbSet<BackupRun> BackupRuns => Set<BackupRun>();

    public DbSet<RestoreDrill> RestoreDrills => Set<RestoreDrill>();

    public DbSet<ReleaseManifest> ReleaseManifests => Set<ReleaseManifest>();

    public DbSet<ReleaseJob> ReleaseJobs => Set<ReleaseJob>();

    public DbSet<DiagnosticBundleJob> DiagnosticBundleJobs => Set<DiagnosticBundleJob>();

    public DbSet<ImportBatch> ImportBatches => Set<ImportBatch>();

    public DbSet<ImportMappingRow> ImportMappingRows => Set<ImportMappingRow>();

    public DbSet<ImportError> ImportErrors => Set<ImportError>();

    public DbSet<ReconciliationReport> ReconciliationReports => Set<ReconciliationReport>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FriendPeanutDbContext).Assembly);
    }
}
