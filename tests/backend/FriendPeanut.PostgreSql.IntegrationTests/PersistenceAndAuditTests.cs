using FriendPeanut.Infrastructure.Repositories;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Features.Auth;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;
using FriendPeanut.Infrastructure.Identity;
using FriendPeanut.Infrastructure.Persistence;
using FriendPeanut.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.PostgreSql.IntegrationTests;

/// <summary>Real-PostgreSQL persistence + audit tests for AUTH-01 (T-02 style).</summary>
public class PersistenceAndAuditTests
{
    private static AuthLoginOptions Options(int maxFailedAttempts = 3) => new()
    {
        MaxFailedAccessAttempts = maxFailedAttempts,
        LockoutDuration = TimeSpan.FromMinutes(15),
        RateLimitPermitLimit = 100,
        RateLimitWindow = TimeSpan.FromMinutes(1),
    };

    private static LoginHandler CreateHandler(AuthLoginOptions options, MutableClock? clock = null)
    {
        var context = TestDb.CreateAppContext();
        IClock effectiveClock = (IClock?)clock ?? new SystemClock();
        return new LoginHandler(
            new EfUserAccountStore(context),
            new PasswordHasherVerifier(),
            new AcceptAllDeviceProofValidator(),
            new EfAuditRecorder(context),
            effectiveClock,
            new EfUnitOfWork(context),
            options,
            TestDb.CreateIssuer(context, effectiveClock));
    }

    [Fact]
    public async Task Failed_attempt_persists_counter_and_exactly_one_audit_event_atomically()
    {
        var (userId, login) = await TestDb.SeedUserAsync("correct-password");
        try
        {
            var traceId = "it-failed-" + Guid.NewGuid();
            var outcome = await CreateHandler(Options()).LoginAsync(
                new LoginRequest(login, "wrong-password", "proof"), traceId, default);

            Assert.Equal(LoginOutcome.Failed, outcome.Outcome);

            var reloaded = await TestDb.ReloadUserAsync(userId);
            Assert.NotNull(reloaded);
            Assert.Equal(1, reloaded!.AccessFailedCount);
            Assert.Equal(1, await TestDb.AuditCountAsync(userId, traceId, LoginHandler.ActionFailed));
            Assert.Equal(1, await TestDb.AuditCountAsync(userId, traceId));
        }
        finally
        {
            await TestDb.CleanupAsync(userId);
        }
    }

    [Fact]
    public async Task Successful_attempt_persists_reset_and_exactly_one_audit_event()
    {
        var (userId, login) = await TestDb.SeedUserAsync("correct-password");
        try
        {
            var handler = CreateHandler(Options());
            await handler.LoginAsync(new LoginRequest(login, "wrong-password", "proof"), "it-seed-" + Guid.NewGuid(), default);
            Assert.Equal(1, (await TestDb.ReloadUserAsync(userId))!.AccessFailedCount);

            var traceId = "it-success-" + Guid.NewGuid();
            var outcome = await CreateHandler(Options()).LoginAsync(
                new LoginRequest(login, "correct-password", "proof"), traceId, default);

            Assert.Equal(LoginOutcome.Succeeded, outcome.Outcome);
            Assert.Equal(0, (await TestDb.ReloadUserAsync(userId))!.AccessFailedCount);
            Assert.Equal(1, await TestDb.AuditCountAsync(userId, traceId, LoginHandler.ActionSucceeded));
            Assert.Equal(1, await TestDb.AuditCountAsync(userId, traceId));
        }
        finally
        {
            await TestDb.CleanupAsync(userId);
        }
    }

    [Fact]
    public async Task Normalized_login_uniqueness_is_enforced_by_postgresql()
    {
        var (userId, login) = await TestDb.SeedUserAsync("correct-password");
        try
        {
            await using var context = TestDb.CreateMigratorContext();
            context.Users.Add(new User(Guid.NewGuid(), login, "another-hash"));

            var exception = await Assert.ThrowsAsync<DbUpdateException>(
                () => context.SaveChangesAsync());
            Assert.Contains("23505", exception.InnerException?.Message ?? exception.Message);
        }
        finally
        {
            await TestDb.CleanupAsync(userId);
        }
    }

    [Fact]
    public async Task Lockout_state_persists_and_rejects_correct_password_until_expiry()
    {
        var (userId, login) = await TestDb.SeedUserAsync("correct-password");
        try
        {
            var handler = CreateHandler(Options(maxFailedAttempts: 3));
            for (var i = 0; i < 3; i++)
            {
                await handler.LoginAsync(
                    new LoginRequest(login, "wrong-password", "proof"), "it-lock-" + Guid.NewGuid(), default);
            }

            var reloaded = await TestDb.ReloadUserAsync(userId);
            Assert.NotNull(reloaded!.LockoutEndUtc);
            Assert.True(reloaded.LockoutEndUtc > DateTimeOffset.UtcNow);

            var traceId = "it-locked-" + Guid.NewGuid();
            var duringLockout = await CreateHandler(Options()).LoginAsync(
                new LoginRequest(login, "correct-password", "proof"), traceId, default);

            Assert.Equal(LoginOutcome.Failed, duringLockout.Outcome);
            Assert.Equal(1, await TestDb.AuditCountAsync(userId, traceId, LoginHandler.ActionFailedLockedOut));
        }
        finally
        {
            await TestDb.CleanupAsync(userId);
        }
    }
}
