using FriendPeanut.Infrastructure.Repositories;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FriendPeanut.PostgreSql.IntegrationTests;

/// <summary>
/// Runtime-role (friendpeanut_app) privilege proofs against real PostgreSQL:
/// permitted DML works; audit UPDATE/DELETE and schema DDL are denied by
/// the database itself (DATA §3: separate migration identity owns DDL).
/// </summary>
public class RuntimePermissionTests
{
    [Fact]
    public async Task Runtime_role_can_insert_audit_and_read_users()
    {
        var (userId, _) = await TestDb.SeedUserAsync("correct-password");
        try
        {
            await using var app = TestDb.CreateAppContext();

            var seeded = await app.Users.AsNoTracking().SingleAsync(u => u.Id == userId);
            Assert.Equal(userId, seeded.Id);

            app.AuditEvents.Add(new AuditEventRecord(
                Guid.NewGuid(), DateTimeOffset.UtcNow, userId, "verify.probe", "verify", "verify-trace"));
            await app.SaveChangesAsync();

            Assert.Equal(1, await TestDb.AuditCountAsync(userId, "verify-trace", "verify.probe"));
        }
        finally
        {
            // Cleanup runs before the finally-delete of the audit row by the
            // owner (migrator) — the app role itself is never granted DELETE.
            await TestDb.CleanupAsync(userId);
        }
    }

    [Fact]
    public async Task Runtime_role_cannot_update_or_delete_audit_rows()
    {
        var (userId, _) = await TestDb.SeedUserAsync("correct-password");
        try
        {
            var auditId = Guid.NewGuid();
            await using (var migrator = TestDb.CreateMigratorContext())
            {
                migrator.AuditEvents.Add(new AuditEventRecord(
                    auditId, DateTimeOffset.UtcNow, userId, "verify.seed", "verify", "verify-seed"));
                await migrator.SaveChangesAsync();
            }

            // The app role has no SELECT on audit_events either (INSERT-only);
            // UPDATE/DELETE are attempted by id and must be denied by PostgreSQL.
            await using (var appUpdate = TestDb.CreateAppContext())
            {
                var updateError = await Assert.ThrowsAsync<PostgresException>(() =>
                    appUpdate.Database.ExecuteSqlRawAsync(
                        "UPDATE audit_events SET action = 'tampered' WHERE id = {0}", auditId));
                Assert.Equal("42501", updateError.SqlState);
            }

            await using (var appDelete = TestDb.CreateAppContext())
            {
                var deleteError = await Assert.ThrowsAsync<PostgresException>(() =>
                    appDelete.Database.ExecuteSqlRawAsync(
                        "DELETE FROM audit_events WHERE id = {0}", auditId));
                Assert.Equal("42501", deleteError.SqlState);
            }

            // Seeded row survived both denied operations.
            Assert.Equal(1, await TestDb.AuditCountAsync(userId, "verify-seed", "verify.seed"));
        }
        finally
        {
            await TestDb.CleanupAsync(userId);
        }
    }

    [Fact]
    public async Task Runtime_role_cannot_create_tables()
    {
        await using var app = TestDb.CreateAppContext();

        var exception = await Assert.ThrowsAsync<PostgresException>(
            () => app.Database.ExecuteSqlRawAsync("CREATE TABLE t_probe_should_fail(x int)"));

        Assert.Equal("42501", exception.SqlState);
    }
}
