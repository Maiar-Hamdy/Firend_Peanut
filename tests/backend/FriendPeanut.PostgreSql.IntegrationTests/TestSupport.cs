using FriendPeanut.Infrastructure.Repositories;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;
using FriendPeanut.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace FriendPeanut.PostgreSql.IntegrationTests;

/// <summary>
/// Real-PostgreSQL test plumbing. Connection strings come ONLY from
/// environment variables (never files, never printed):
///   FP_PG_MIGRATOR_CONNECTION (seed/cleanup/verify; owns schema objects)
///   FP_PG_APP_CONNECTION      (runtime role used by the handler/API)
/// Missing variables fail tests loudly instead of silently skipping.
/// Each test seeds uniquely-named rows and cleans up only its own records.
/// </summary>
internal static class TestDb
{
    public static string MigratorConnection => Required("FP_PG_MIGRATOR_CONNECTION");

    public static string AppConnection => Required("FP_PG_APP_CONNECTION");

    public static string BadDatabaseConnection
    {
        get
        {
            var builder = new Npgsql.NpgsqlConnectionStringBuilder(AppConnection)
            {
                Database = "friendpeanut_missing_it",
            };
            return builder.ConnectionString;
        }
    }

    private static string Required(string name) =>
        Environment.GetEnvironmentVariable(name)
        ?? throw new InvalidOperationException(
            $"{name} is not set. Set the integration-test connection strings in the environment (never in files).");

    public static FriendPeanutDbContext CreateMigratorContext() => CreateContext(MigratorConnection);

    public static FriendPeanutDbContext CreateAppContext() => CreateContext(AppConnection);

    /// <summary>Test-fixture lifetimes only — production values remain OPEN O-2 deployment configuration.</summary>
    public static Application.Features.Auth.AuthSessionOptions TestSessionOptions { get; } = new()
    {
        AccessTokenLifetime = TimeSpan.FromMinutes(15),
        RefreshTokenLifetime = TimeSpan.FromDays(7),
    };

    public static Application.Features.Auth.ISessionIssuer CreateIssuer(
        FriendPeanutDbContext context, FriendPeanut.Application.Ports.Identity.IClock clock) =>
        new Application.Features.Auth.SessionIssuer(
            new EfSessionStore(context),
            new Infrastructure.Identity.AuthTokenGenerator(),
            clock,
            TestSessionOptions);

    private static FriendPeanutDbContext CreateContext(string connectionString)
    {
        var options = new DbContextOptionsBuilder<FriendPeanutDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        return new FriendPeanutDbContext(options);
    }

    /// <summary>Seeds one user through the migrator-owned schema. Returns (id, normalized login).</summary>
    public static async Task<(Guid UserId, string NormalizedLogin)> SeedUserAsync(
        string password,
        bool isActive = true,
        bool mfaEnabled = false,
        AccessProfile profile = AccessProfile.BusinessUser,
        bool remoteEligible = false,
        bool assignProfileRole = false)
    {
        var login = $"it-{Guid.NewGuid():N}@example.com";
        var normalizedLogin = login.ToUpperInvariant();
        var userId = Guid.NewGuid();

        var hash = new Infrastructure.Identity.PasswordHasherVerifier().HashPassword(password);
        var user = new User(userId, normalizedLogin, hash, isActive, mfaEnabled, profile, null, remoteEligible);

        await using var context = CreateMigratorContext();
        context.Users.Add(user);
        if (assignProfileRole)
        {
            var roleId = await context.Roles
                .Where(r => r.Code == profile.ToString())
                .Select(r => r.Id)
                .SingleAsync();
            context.UserRoles.Add(new UserRole(userId, roleId));
        }

        await context.SaveChangesAsync();
        return (userId, normalizedLogin);
    }

    public static async Task AddGrantAsync(
        Guid subjectUserId, ResourceDimension dimension, Guid resourceId, string permissionName)
    {
        await using var context = CreateMigratorContext();
        context.ResourceGrants.Add(new ResourceGrant(
            Guid.NewGuid(), subjectUserId, null, dimension, resourceId,
            permissionName, DateTimeOffset.UtcNow, subjectUserId));
        await context.SaveChangesAsync();
    }

    /// <summary>Deletes only rows created by one test (audit rows by actor, then the user).</summary>
    public static async Task CleanupAsync(Guid userId)
    {
        await using var context = CreateMigratorContext();
        var sessionIds = context.Sessions.Where(s => s.UserId == userId).Select(s => s.Id);
        await context.RefreshTokens.Where(t => sessionIds.Contains(t.SessionId)).ExecuteDeleteAsync();
        await context.Sessions.Where(s => s.UserId == userId).ExecuteDeleteAsync();
        var deviceIds = await context.Devices.Where(d => d.OwnerUserId == userId).Select(d => d.Id).ToListAsync();
        await context.ClientLogEvents.Where(e => deviceIds.Contains(e.DeviceId)).ExecuteDeleteAsync();
        await context.TelemetryIngestReceipts.Where(r => deviceIds.Contains(r.DeviceId)).ExecuteDeleteAsync();
        await context.TelemetryStreams.Where(s => deviceIds.Contains(s.DeviceId)).ExecuteDeleteAsync();
        await context.DeviceHeartbeats.Where(h => deviceIds.Contains(h.DeviceId)).ExecuteDeleteAsync();
        await context.DeviceEnrollments
            .Where(e => deviceIds.Contains(e.DeviceId) || e.RequestedByUserId == userId)
            .ExecuteDeleteAsync();
        await context.DeviceCertificates.Where(c => deviceIds.Contains(c.DeviceId)).ExecuteDeleteAsync();
        await context.Devices.Where(d => d.OwnerUserId == userId).ExecuteDeleteAsync();
        await context.ResourceGrants.Where(g => g.UserId == userId).ExecuteDeleteAsync();
        await context.UserRoles.Where(ur => ur.UserId == userId).ExecuteDeleteAsync();
        var jobIds = context.OperationsJobs.Where(j => j.ActorUserId == userId).Select(j => j.Id);
        await context.OperationsJobSteps.Where(s => jobIds.Contains(s.JobId)).ExecuteDeleteAsync();
        await context.UsedOperationNonces.Where(n => jobIds.Contains(n.JobId)).ExecuteDeleteAsync();
        await context.OperationsJobs.Where(j => j.ActorUserId == userId).ExecuteDeleteAsync();
        await context.NetworkChangePlans.Where(p => p.CreatedByUserId == userId).ExecuteDeleteAsync();
        await context.ReleaseJobs.Where(j => j.CreatedByUserId == userId).ExecuteDeleteAsync();
        var batchIds = context.ImportBatches.Where(b => b.CreatedByUserId == userId).Select(b => b.Id);
        await context.ReconciliationReports.Where(r => batchIds.Contains(r.BatchId)).ExecuteDeleteAsync();
        await context.ImportErrors.Where(e => batchIds.Contains(e.BatchId)).ExecuteDeleteAsync();
        await context.ImportMappingRows.Where(r => batchIds.Contains(r.BatchId)).ExecuteDeleteAsync();
        await context.ImportBatches.Where(b => b.CreatedByUserId == userId).ExecuteDeleteAsync();
        await context.DiagnosticBundleJobs.Where(b => b.CreatedByUserId == userId).ExecuteDeleteAsync();
        await context.AuditEvents.Where(a => a.ActorUserId == userId).ExecuteDeleteAsync();
        await context.Users.Where(u => u.Id == userId).ExecuteDeleteAsync();
    }

    /// <summary>Seeds an approved device (with certificate + approved enrollment) for one user.</summary>
    public static async Task<Guid> SeedApprovedDeviceAsync(Guid ownerUserId)
    {
        var now = DateTimeOffset.UtcNow;
        var entity = new Domain.Identity.Device(Guid.NewGuid(), ownerUserId, "test-pc", now);
        entity.Approve(now);
        var certificate = new Domain.Identity.DeviceCertificate(
            Guid.NewGuid(), entity.Id, "fp-" + Guid.NewGuid(), now.AddDays(30), now);
        var enrollment = new Domain.Identity.DeviceEnrollment(
            Guid.NewGuid(), entity.Id, ownerUserId, now, now.AddDays(1));
        enrollment.Approve();

        await using var context = CreateMigratorContext();
        context.Devices.Add(entity);
        context.DeviceCertificates.Add(certificate);
        context.DeviceEnrollments.Add(enrollment);
        await context.SaveChangesAsync();
        return entity.Id;
    }

    /// <summary>Seeds a managed asset with an observed version (commissioning-style test data).</summary>
    public static async Task<Guid> SeedAssetAsync(string observedVersion)
    {
        var asset = new Domain.Support.ManagedAsset(
            Guid.NewGuid(), "it-asset-" + Guid.NewGuid(), "test", observedVersion, DateTimeOffset.UtcNow);
        await using var context = CreateMigratorContext();
        context.ManagedAssets.Add(asset);
        await context.SaveChangesAsync();
        return asset.Id;
    }

    public static async Task CleanupAssetAsync(Guid assetId)
    {
        await using var context = CreateMigratorContext();
        var jobIds = context.OperationsJobs.Where(j => j.TargetAssetId == assetId).Select(j => j.Id);
        await context.OperationsJobSteps.Where(s => jobIds.Contains(s.JobId)).ExecuteDeleteAsync();
        await context.UsedOperationNonces.Where(n => jobIds.Contains(n.JobId)).ExecuteDeleteAsync();
        await context.OperationsJobs.Where(j => j.TargetAssetId == assetId).ExecuteDeleteAsync();
        await context.NetworkChangePlans.Where(p => p.TargetAssetId == assetId).ExecuteDeleteAsync();
        await context.AssetCapabilities.Where(c => c.AssetId == assetId).ExecuteDeleteAsync();
        await context.ManagedAssets.Where(a => a.Id == assetId).ExecuteDeleteAsync();
    }

    public static async Task<User?> ReloadUserAsync(Guid userId)
    {
        await using var context = CreateMigratorContext();
        return await context.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId);
    }

    public static async Task<int> AuditCountAsync(Guid? userId = null, string? traceId = null, string? action = null)
    {
        await using var context = CreateMigratorContext();
        var query = context.AuditEvents.AsNoTracking().AsQueryable();
        if (userId is not null)
        {
            query = query.Where(a => a.ActorUserId == userId);
        }

        if (traceId is not null)
        {
            query = query.Where(a => a.TraceId == traceId);
        }

        if (action is not null)
        {
            query = query.Where(a => a.Action == action);
        }

        return await query.CountAsync();
    }
}

/// <summary>
/// Test-local device validator: AUTH-01 persistence/HTTP verification
/// substitutes the AUTH-06 gate (still fail-closed in production). This is a
/// test double confined to tests, per CHARTER §6.
/// </summary>
internal sealed class AcceptAllDeviceProofValidator : IDeviceProofValidator
{
    public Task<bool> IsValidAsync(User user, string? deviceProof, CancellationToken cancellationToken) =>
        Task.FromResult(true);
}

internal sealed class MutableClock(DateTimeOffset now) : IClock
{
    public DateTimeOffset UtcNow { get; set; } = now;
}
