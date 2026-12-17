using System.Reflection;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Features.Auth;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;

namespace FriendPeanut.Application.Tests;

/// <summary>
/// AUTH-01 acceptance tests (AT-AUTH-01) incl. audit-fix regression tests
/// D1 (audit storage safety), D2 (concurrency), D4 (dummy verification).
/// The fakes model real transactional semantics: a conflicted commit
/// persists neither the account change nor its audit rows, and a tracker
/// reset discards pending clones â€” exactly like EF Core + PostgreSQL.
/// Option values are test fixtures only; production values remain OPEN I-1.
/// Real-PostgreSQL verification is NOT RUN here (see AI_WORK_STATE.md).
/// </summary>
public class LoginHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);
    private const string CorrectPassword = "correct-password";
    private const string WrongPassword = "wrong-password";
    private const string Login = "USER@EXAMPLE.COM";

    [Fact]
    public async Task Successful_login_verifies_credentials_resets_counters_and_audits()
    {
        var fixture = new Fixture();
        fixture.AddUser(password: CorrectPassword);
        await fixture.Handler.LoginAsync(new LoginRequest("user@example.com", WrongPassword, "proof"), "trace-1", default);
        Assert.Equal(1, fixture.Store.Committed(Login).AccessFailedCount);

        var outcome = await fixture.Handler.LoginAsync(
            new LoginRequest("  user@Example.COM ", CorrectPassword, "proof"), "trace-1", default);

        Assert.Equal(LoginOutcome.Succeeded, outcome.Outcome);
        Assert.Equal(0, fixture.Store.Committed(Login).AccessFailedCount);
        Assert.Null(fixture.Store.Committed(Login).LockoutEndUtc);
        Assert.Contains(fixture.Audit.Events, e => e.Action == LoginHandler.ActionSucceeded);
    }

    [Fact]
    public async Task Wrong_password_fails_generically_increments_counter_and_audits()
    {
        var fixture = new Fixture();
        fixture.AddUser(password: CorrectPassword);

        var outcome = await fixture.Handler.LoginAsync(
            new LoginRequest("user@example.com", WrongPassword, "proof"), "trace-2", default);

        Assert.Equal(LoginOutcome.Failed, outcome.Outcome);
        Assert.Equal(1, fixture.Store.Committed(Login).AccessFailedCount);
        Assert.Contains(fixture.Audit.Events, e => e.Action == LoginHandler.ActionFailed);
        Assert.Equal(0, fixture.Verifier.DummyVerifyCount);
    }

    [Fact]
    public async Task Unknown_account_fails_identically_to_wrong_password_and_runs_dummy_verification()
    {
        var fixture = new Fixture();
        fixture.AddUser(password: CorrectPassword);

        var unknownOutcome = await fixture.Handler.LoginAsync(
            new LoginRequest("ghost@example.com", CorrectPassword, "proof"), "trace-3", default);
        Assert.Equal(1, fixture.Verifier.DummyVerifyCount);

        var wrongPasswordOutcome = await fixture.Handler.LoginAsync(
            new LoginRequest("user@example.com", WrongPassword, "proof"), "trace-3", default);

        // Indistinguishable to the caller: same generic outcome either way.
        Assert.Equal(LoginOutcome.Failed, unknownOutcome.Outcome);
        Assert.Equal(unknownOutcome, wrongPasswordOutcome);
        Assert.True(fixture.Audit.Events.All(e => e.Action == LoginHandler.ActionFailed));
    }

    [Fact]
    public async Task Disabled_account_never_authenticates_even_with_correct_password()
    {
        var fixture = new Fixture();
        fixture.AddUser(password: CorrectPassword, isActive: false);

        var outcome = await fixture.Handler.LoginAsync(
            new LoginRequest("user@example.com", CorrectPassword, "proof"), "trace-4", default);

        Assert.Equal(LoginOutcome.Failed, outcome.Outcome);
        Assert.Contains(fixture.Audit.Events, e => e.Action == LoginHandler.ActionFailedDisabled);
        Assert.Equal(1, fixture.Verifier.DummyVerifyCount);
    }

    [Fact]
    public async Task Repeated_failures_trigger_lockout_and_correct_password_is_rejected_during_lockout()
    {
        var fixture = new Fixture(); // MaxFailedAccessAttempts = 3 in test options.
        fixture.AddUser(password: CorrectPassword);

        for (var i = 0; i < 3; i++)
        {
            await fixture.Handler.LoginAsync(
                new LoginRequest("user@example.com", WrongPassword, "proof"), "trace-5", default);
        }

        Assert.NotNull(fixture.Store.Committed(Login).LockoutEndUtc);
        Assert.Contains(fixture.Audit.Events, e => e.Action == LoginHandler.ActionLockoutTriggered);

        var dummyBefore = fixture.Verifier.DummyVerifyCount;
        var duringLockout = await fixture.Handler.LoginAsync(
            new LoginRequest("user@example.com", CorrectPassword, "proof"), "trace-5", default);

        Assert.Equal(LoginOutcome.Failed, duringLockout.Outcome);
        Assert.Equal(dummyBefore + 1, fixture.Verifier.DummyVerifyCount);
        Assert.Contains(fixture.Audit.Events, e => e.Action == LoginHandler.ActionFailedLockedOut);
    }

    [Fact]
    public async Task Login_succeeds_again_after_lockout_expires()
    {
        var fixture = new Fixture();
        fixture.AddUser(password: CorrectPassword);
        for (var i = 0; i < 3; i++)
        {
            await fixture.Handler.LoginAsync(
                new LoginRequest("user@example.com", WrongPassword, "proof"), "trace-6", default);
        }

        var lockoutEnd = fixture.Store.Committed(Login).LockoutEndUtc;
        Assert.NotNull(lockoutEnd);
        fixture.Clock.UtcNow = lockoutEnd!.Value.AddMinutes(1);

        var outcome = await fixture.Handler.LoginAsync(
            new LoginRequest("user@example.com", CorrectPassword, "proof"), "trace-6", default);

        Assert.Equal(LoginOutcome.Succeeded, outcome.Outcome);
        Assert.Null(fixture.Store.Committed(Login).LockoutEndUtc);
    }

    [Fact]
    public async Task Invalid_device_proof_fails_generically_without_counting_as_credential_failure()
    {
        var fixture = new Fixture();
        fixture.AddUser(password: CorrectPassword);
        fixture.DeviceProof.IsValid = false;

        var outcome = await fixture.Handler.LoginAsync(
            new LoginRequest("user@example.com", CorrectPassword, "bad-proof"), "trace-7", default);

        Assert.Equal(LoginOutcome.Failed, outcome.Outcome);
        Assert.Equal(0, fixture.Store.Committed(Login).AccessFailedCount);
        Assert.Contains(fixture.Audit.Events, e => e.Action == LoginHandler.ActionFailedDeviceProof);
    }

    [Fact]
    public async Task Mfa_enabled_account_stops_at_challenge_requirement_and_issues_nothing()
    {
        var fixture = new Fixture();
        fixture.AddUser(password: CorrectPassword, mfaEnabled: true);

        var outcome = await fixture.Handler.LoginAsync(
            new LoginRequest("user@example.com", CorrectPassword, "proof"), "trace-8", default);

        // AUTH-02 owns the challenge itself; AUTH-01 must not report success.
        Assert.Equal(LoginOutcome.MfaChallengeRequired, outcome.Outcome);
        Assert.DoesNotContain(fixture.Audit.Events, e => e.Action == LoginHandler.ActionSucceeded);
        Assert.Contains(fixture.Audit.Events, e => e.Action == LoginHandler.ActionMfaChallengeRequired);
    }

    [Fact]
    public async Task Empty_credentials_fail_and_no_audit_event_contains_secrets()
    {
        var fixture = new Fixture();
        fixture.AddUser(password: CorrectPassword);

        var outcome = await fixture.Handler.LoginAsync(
            new LoginRequest("", "", "proof"), "trace-9", default);

        Assert.Equal(LoginOutcome.Failed, outcome.Outcome);
        Assert.All(
            fixture.Audit.Events,
            e => Assert.True(
                e.Action.IndexOf(CorrectPassword, StringComparison.Ordinal) < 0 &&
                e.Action.IndexOf(WrongPassword, StringComparison.Ordinal) < 0 &&
                (e.Target is null || e.Target.IndexOf("proof", StringComparison.OrdinalIgnoreCase) < 0),
                "Audit events must never carry passwords or device proofs."));
    }

    [Fact]
    public void Options_without_deployment_values_fail_validation_instead_of_defaulting()
    {
        var options = new AuthLoginOptions();

        var exception = Assert.Throws<InvalidOperationException>(options.Validate);
        Assert.Contains("MaxFailedAccessAttempts", exception.Message);
        Assert.Contains("RateLimitPermitLimit", exception.Message);
    }

    // ---- D1: login length / audit storage safety ----

    [Theory]
    [InlineData(256)]
    [InlineData(300)]
    public async Task Overlong_login_is_audited_safely_with_bounded_target(int loginLength)
    {
        var fixture = new Fixture();
        var login = new string('a', loginLength);

        var outcome = await fixture.Handler.LoginAsync(
            new LoginRequest(login, CorrectPassword, "proof"), "trace-d1", default);

        Assert.Equal(LoginOutcome.Failed, outcome.Outcome);
        var auditEvent = Assert.Single(fixture.Audit.Events);
        Assert.Equal(LoginHandler.ActionFailed, auditEvent.Action);
        Assert.Equal(AuthLoginLimits.MaxNormalizedLoginLength, auditEvent.Target!.Length);
    }

    // ---- D2: concurrency ----

    [Fact]
    public async Task Concurrency_conflict_retries_and_counts_the_attempt_exactly_once()
    {
        var fixture = new Fixture();
        fixture.AddUser(password: CorrectPassword);
        fixture.UnitOfWork.ConflictsRemaining = 2;

        var outcome = await fixture.Handler.LoginAsync(
            new LoginRequest("user@example.com", WrongPassword, "proof"), "trace-d2", default);

        Assert.Equal(LoginOutcome.Failed, outcome.Outcome);
        Assert.Equal(1, fixture.Store.Committed(Login).AccessFailedCount);
        // Exactly one audit row for the attempt â€” retries must not duplicate.
        Assert.Single(fixture.Audit.Events, e => e.Action == LoginHandler.ActionFailed);
    }

    [Fact]
    public async Task Concurrent_failures_reach_the_exact_lockout_threshold_without_losing_increments()
    {
        var fixture = new Fixture();
        fixture.AddUser(password: CorrectPassword);

        // Three distinct attempts, each losing its first commit race.
        for (var i = 0; i < 3; i++)
        {
            fixture.UnitOfWork.ConflictsRemaining = 1;
            var outcome = await fixture.Handler.LoginAsync(
                new LoginRequest("user@example.com", WrongPassword, "proof"), "trace-d2b", default);
            Assert.Equal(LoginOutcome.Failed, outcome.Outcome);
        }

        Assert.NotNull(fixture.Store.Committed(Login).LockoutEndUtc);
        Assert.Equal(3, fixture.Audit.Events.Count(e => e.Action == LoginHandler.ActionFailed));
        Assert.Single(fixture.Audit.Events, e => e.Action == LoginHandler.ActionLockoutTriggered);
    }

    [Fact]
    public async Task Retry_exhaustion_fails_safely_with_generic_outcome_and_no_partial_state()
    {
        var fixture = new Fixture();
        fixture.AddUser(password: CorrectPassword);
        fixture.UnitOfWork.ConflictsRemaining = 99;

        var outcome = await fixture.Handler.LoginAsync(
            new LoginRequest("user@example.com", WrongPassword, "proof"), "trace-d2c", default);

        // No exception escapes; externally indistinguishable from a normal failure.
        Assert.Equal(LoginOutcome.Failed, outcome.Outcome);
        Assert.Equal(0, fixture.Store.Committed(Login).AccessFailedCount);
        Assert.Empty(fixture.Audit.Events);
    }

    private sealed class Fixture
    {
        public Fixture()
        {
            UnitOfWork = new FakeUnitOfWork(Store, Audit);
            Handler = new LoginHandler(
                Store,
                Verifier,
                DeviceProof,
                Audit,
                Clock,
                UnitOfWork,
                new AuthLoginOptions
                {
                    MaxFailedAccessAttempts = 3,
                    LockoutDuration = TimeSpan.FromMinutes(15),
                    RateLimitPermitLimit = 5,
                    RateLimitWindow = TimeSpan.FromMinutes(1),
                },
                new FakeSessionIssuer());
        }

        public LoginHandler Handler { get; }

        public FakeUserStore Store { get; } = new();

        public FakePasswordVerifier Verifier { get; } = new();

        public FakeDeviceProofValidator DeviceProof { get; } = new();

        public FakeAuditRecorder Audit { get; } = new();

        public FakeClock Clock { get; } = new() { UtcNow = Now };

        public FakeUnitOfWork UnitOfWork { get; }

        public void AddUser(string password, bool isActive = true, bool mfaEnabled = false) =>
            Store.Add(new User(
                Guid.NewGuid(),
                Login,
                FakePasswordVerifier.Hash(password),
                isActive,
                mfaEnabled));
    }

    /// <summary>
    /// Transactional fake: reads materialize tracked clones from committed
    /// state; only a successful unit-of-work commit replaces committed state
    /// (and pending audit rows). A conflict discards both, mirroring EF Core.
    /// </summary>
    private sealed class FakeUserStore : IUserAccountStore
    {
        private readonly Dictionary<string, User> _committed = new(StringComparer.Ordinal);
        private readonly Dictionary<Guid, User> _pending = new();

        public void Add(User user) => _committed[user.NormalizedLogin] = user;

        public User Committed(string normalizedLogin) => Clone(_committed[normalizedLogin]);

        public Task<User?> FindByNormalizedLoginAsync(string normalizedLogin, CancellationToken cancellationToken)
        {
            if (!_committed.TryGetValue(normalizedLogin, out var committed))
            {
                return Task.FromResult<User?>(null);
            }

            var clone = Clone(committed);
            _pending[clone.Id] = clone;
            return Task.FromResult<User?>(clone);
        }

        public Task<User?> FindByIdAsync(Guid userId, CancellationToken cancellationToken)
        {
            var committed = _committed.Values.FirstOrDefault(u => u.Id == userId);
            if (committed is null)
            {
                return Task.FromResult<User?>(null);
            }

            var clone = Clone(committed);
            _pending[clone.Id] = clone;
            return Task.FromResult<User?>(clone);
        }

        public void CommitPending()
        {
            foreach (var user in _pending.Values)
            {
                _committed[user.NormalizedLogin] = Clone(user);
            }

            _pending.Clear();
        }

        public void DiscardPending() => _pending.Clear();

        private static User Clone(User source)
        {
            var clone = new User(source.Id, source.NormalizedLogin, source.PasswordHash, source.IsActive, source.MfaEnabled);
            SetBackingField(clone, nameof(User.AccessFailedCount), source.AccessFailedCount);
            SetBackingField(clone, nameof(User.LockoutEndUtc), source.LockoutEndUtc);
            SetBackingField(clone, nameof(User.SecurityVersion), source.SecurityVersion);
            return clone;
        }

        private static void SetBackingField(User target, string propertyName, object? value) =>
            typeof(User)
                .GetField($"<{propertyName}>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)!
                .SetValue(target, value);
    }

    private sealed class FakePasswordVerifier : IPasswordVerifier
    {
        public int DummyVerifyCount { get; private set; }

        public static string Hash(string password) => "test-hash:" + password;

        public string HashPassword(string password) => Hash(password);

        public bool VerifyPassword(User user, string hashedPassword, string providedPassword) =>
            hashedPassword == Hash(providedPassword);

        public bool VerifyDummyPassword(string providedPassword)
        {
            DummyVerifyCount++;
            return false;
        }
    }

    private sealed class FakeSessionIssuer : ISessionIssuer
    {
        public int IssuedCount { get; private set; }

        public Task<IssuedTokens> IssueAsync(User user, Guid? deviceId, CancellationToken cancellationToken)
        {
            IssuedCount++;
            return Task.FromResult(new IssuedTokens("test-access-token", "test-refresh-token", Now.AddMinutes(15)));
        }
    }

    private sealed class FakeDeviceProofValidator : IDeviceProofValidator
    {
        public bool IsValid { get; set; } = true;

        public Task<bool> IsValidAsync(User user, string? deviceProof, CancellationToken cancellationToken) =>
            Task.FromResult(IsValid);
    }

    private sealed class FakeAuditRecorder : IAuditRecorder
    {
        private readonly List<SecurityAuditEvent> _pending = [];

        public List<SecurityAuditEvent> Events { get; } = [];

        public void Record(SecurityAuditEvent auditEvent) => _pending.Add(auditEvent);

        public void CommitPending()
        {
            Events.AddRange(_pending);
            _pending.Clear();
        }

        public void DiscardPending() => _pending.Clear();
    }

    private sealed class FakeClock : IClock
    {
        public DateTimeOffset UtcNow { get; set; }
    }

    private sealed class FakeUnitOfWork(FakeUserStore store, FakeAuditRecorder audit) : IUnitOfWork
    {
        public int ConflictsRemaining { get; set; }

        public int SaveCount { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        {
            if (ConflictsRemaining > 0)
            {
                ConflictsRemaining--;
                throw new ConcurrencyConflictException("Simulated concurrency conflict (test fake).");
            }

            store.CommitPending();
            audit.CommitPending();
            SaveCount++;
            return Task.FromResult(1);
        }

        public void ResetChangeTracker()
        {
            store.DiscardPending();
            audit.DiscardPending();
        }
    
        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task CommitTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;}
}
