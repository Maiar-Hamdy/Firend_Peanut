using FriendPeanut.Infrastructure.Repositories;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Features.Auth;
using FriendPeanut.Infrastructure.Identity;
using FriendPeanut.Infrastructure.Persistence;
using FriendPeanut.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.PostgreSql.IntegrationTests;

/// <summary>
/// Genuinely parallel failed logins against real PostgreSQL (each attempt
/// owns its DbContext/handler, like separate HTTP requests). Proves the
/// D2 bounded-retry strategy: no lost increments, exact lockout threshold,
/// exactly one primary audit event per attempt (plus the single
/// lockout-triggered event), and no exception escaping to the caller.
/// </summary>
public class ConcurrencyTests
{
    [Fact]
    public async Task Parallel_failures_reach_exact_lockout_threshold_without_lost_increments_or_duplicate_audits()
    {
        const int maxFailedAttempts = 5;
        const int parallelAttempts = 10;

        var (userId, login) = await TestDb.SeedUserAsync("correct-password");
        try
        {
            var options = new AuthLoginOptions
            {
                MaxFailedAccessAttempts = maxFailedAttempts,
                LockoutDuration = TimeSpan.FromMinutes(15),
                RateLimitPermitLimit = 1000,
                RateLimitWindow = TimeSpan.FromMinutes(1),
            };

            var traces = Enumerable.Range(0, parallelAttempts)
                .Select(_ => "it-par-" + Guid.NewGuid())
                .ToArray();

            async Task<LoginOutcome> Attempt(string traceId)
            {
                var context = TestDb.CreateAppContext();
                var clock = new SystemClock();
                var handler = new LoginHandler(
                    new EfUserAccountStore(context),
                    new PasswordHasherVerifier(),
                    new AcceptAllDeviceProofValidator(),
                    new EfAuditRecorder(context),
                    clock,
                    new EfUnitOfWork(context),
                    options,
                    TestDb.CreateIssuer(context, clock));
                var result = await handler.LoginAsync(
                    new LoginRequest(login, "wrong-password", "proof"), traceId, default);
                return result.Outcome;
            }

            // If any attempt throws (e.g. an unhandled concurrency conflict
            // surfacing as a 500), WhenAll faults and this test fails.
            var outcomes = await Task.WhenAll(traces.Select(Attempt));

            Assert.All(outcomes, outcome => Assert.Equal(LoginOutcome.Failed, outcome));

            var reloaded = await TestDb.ReloadUserAsync(userId);

            await using var verify = TestDb.CreateMigratorContext();
            var rows = await verify.AuditEvents.AsNoTracking()
                .Where(a => a.ActorUserId == userId && traces.Contains(a.TraceId!))
                .ToListAsync();

            Assert.True(
                reloaded!.LockoutEndUtc is not null,
                $"Expected lockout after {parallelAttempts} parallel failures (threshold {maxFailedAttempts}). " +
                $"Committed AccessFailedCount={reloaded.AccessFailedCount}, Version={reloaded.Version}, " +
                $"audit rows={rows.Count}, failed={rows.Count(r => r.Action == LoginHandler.ActionFailed)}, " +
                $"lockedOut={rows.Count(r => r.Action == LoginHandler.ActionFailedLockedOut)}, " +
                $"triggered={rows.Count(r => r.Action == LoginHandler.ActionLockoutTriggered)}.");

            // Every attempt persisted exactly one primary event; the
            // threshold-crossing attempt additionally recorded the trigger.
            Assert.Equal(parallelAttempts + 1, rows.Count);
            Assert.Equal(parallelAttempts, rows.Select(r => r.TraceId).Distinct().Count());
            Assert.Equal(maxFailedAttempts, rows.Count(r => r.Action == LoginHandler.ActionFailed));
            Assert.Single(rows, r => r.Action == LoginHandler.ActionLockoutTriggered);
            Assert.Equal(
                parallelAttempts - maxFailedAttempts,
                rows.Count(r => r.Action == LoginHandler.ActionFailedLockedOut));
        }
        finally
        {
            await TestDb.CleanupAsync(userId);
        }
    }
}
