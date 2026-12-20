using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;

namespace FriendPeanut.Application.Features.Auth;

/// <summary>
/// AUTH-01 explicit handler: credential verification, account-status and
/// lockout checks, generic failure, and security audit (API §3; AT-AUTH-01).
///
/// Scope boundaries, by design:
/// - Device-proof validation is delegated to <see cref="IDeviceProofValidator"/>
///   (AUTH-06/I-4 blocked; the production adapter fails closed).
/// - An MFA-enrolled account stops at <see cref="LoginOutcome.MfaChallengeRequired"/>
///   (AUTH-02 blocked). No challenge is created here.
/// - Sessions/tokens (AUTH-03) are issued only after full credential success
///   for a non-MFA account, inside the same unit of work as the audit row.
///   Lifetimes are deployment configuration (OPEN O-2), never hardcoded.
/// - Each attempt writes its audit event(s) and the account security state in
///   the same unit of work; credentials/proofs are never audited, and the
///   audit target is truncated to the persistence bound so attacker input
///   can never overflow the column or lose the audit row.
/// - Concurrent commits are retried a bounded number of times against fresh
///   state (<see cref="ConcurrencyConflictException"/>). A conflicted attempt
///   persists nothing (its audit row included), so retries cannot duplicate
///   audit records; exhaustion returns the generic failure, never an exception.
/// - Unknown/disabled/locked attempts run a dummy password verification so
///   their cost approximates a genuine wrong-password check (timing
///   mitigation only — timing is not claimed identical).
/// </summary>
public sealed class LoginHandler
{
    public const string ActionSucceeded = "auth.login.succeeded";
    public const string ActionFailed = "auth.login.failed";
    public const string ActionFailedDisabled = "auth.login.failed.disabled";
    public const string ActionFailedLockedOut = "auth.login.failed.locked_out";
    public const string ActionFailedDeviceProof = "auth.login.failed.device_proof";
    public const string ActionLockoutTriggered = "auth.login.lockout_triggered";
    public const string ActionMfaChallengeRequired = "auth.login.mfa_challenge_required";

    // Bounded retry for optimistic-concurrency conflicts. Each retry re-reads
    // fresh state and re-verifies (the hashing window is where parallel
    // attempts collide), so the bound must comfortably exceed the number of
    // simultaneous attempts on one account; small jittered backoff between
    // attempts desynchronizes contenders. Exhaustion still fails generically.
    private const int MaxCommitAttempts = 12;

    private readonly IUserAccountStore _accountStore;
    private readonly IPasswordVerifier _passwordVerifier;
    private readonly IDeviceProofValidator _deviceProofValidator;
    private readonly IAuditRecorder _auditRecorder;
    private readonly IClock _clock;
    private readonly IUnitOfWork _unitOfWork;
    private readonly AuthLoginOptions _options;
    private readonly ISessionIssuer _sessionIssuer;

    public LoginHandler(
        IUserAccountStore accountStore,
        IPasswordVerifier passwordVerifier,
        IDeviceProofValidator deviceProofValidator,
        IAuditRecorder auditRecorder,
        IClock clock,
        IUnitOfWork unitOfWork,
        AuthLoginOptions options,
        ISessionIssuer sessionIssuer)
    {
        _accountStore = accountStore;
        _passwordVerifier = passwordVerifier;
        _deviceProofValidator = deviceProofValidator;
        _auditRecorder = auditRecorder;
        _clock = clock;
        _unitOfWork = unitOfWork;
        _options = options;
        _sessionIssuer = sessionIssuer;
    }

    public async Task<LoginResult> LoginAsync(
        LoginRequest request,
        string? traceId,
        CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        var normalizedLogin = NormalizeLogin(request.Login);

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await AttemptAsync(request, normalizedLogin, traceId, now, cancellationToken);
            }
            catch (ConcurrencyConflictException) when (attempt < MaxCommitAttempts)
            {
                // Nothing from the conflicted attempt was persisted (audit
                // included). Discard tracked state and re-read fresh state.
                _unitOfWork.ResetChangeTracker();
                await Task.Delay(BackoffFor(attempt), cancellationToken);
            }
            catch (ConcurrencyConflictException)
            {
                // Retries exhausted: fail safely with the generic outcome.
                // Internal persistence details never reach the caller.
                _unitOfWork.ResetChangeTracker();
                return new LoginResult(LoginOutcome.Failed, null);
            }
        }
    }

    private async Task<LoginResult> AttemptAsync(
        LoginRequest request,
        string normalizedLogin,
        string? traceId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Login) || string.IsNullOrEmpty(request.Password))
        {
            Record(now, null, ActionFailed, normalizedLogin, traceId);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return new LoginResult(LoginOutcome.Failed, null);
        }

        var user = await _accountStore.FindByNormalizedLoginAsync(normalizedLogin, cancellationToken);
        if (user is null)
        {
            _passwordVerifier.VerifyDummyPassword(request.Password);
            Record(now, null, ActionFailed, normalizedLogin, traceId);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return new LoginResult(LoginOutcome.Failed, null);
        }

        if (!user.IsActive)
        {
            _passwordVerifier.VerifyDummyPassword(request.Password);
            Record(now, user.Id, ActionFailedDisabled, normalizedLogin, traceId);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return new LoginResult(LoginOutcome.Failed, null);
        }

        if (user.IsLockedOutAt(now))
        {
            _passwordVerifier.VerifyDummyPassword(request.Password);
            Record(now, user.Id, ActionFailedLockedOut, normalizedLogin, traceId);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return new LoginResult(LoginOutcome.Failed, null);
        }

        if (!_passwordVerifier.VerifyPassword(user, user.PasswordHash, request.Password))
        {
            var triggeredLockout = user.RegisterFailedAccess(
                now, _options.MaxFailedAccessAttempts, _options.LockoutDuration);
            Record(now, user.Id, ActionFailed, normalizedLogin, traceId);
            if (triggeredLockout)
            {
                Record(now, user.Id, ActionLockoutTriggered, normalizedLogin, traceId);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return new LoginResult(LoginOutcome.Failed, null);
        }

        if (!await _deviceProofValidator.IsValidAsync(user, request.DeviceProof, cancellationToken))
        {
            Record(now, user.Id, ActionFailedDeviceProof, normalizedLogin, traceId);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return new LoginResult(LoginOutcome.Failed, null);
        }

        user.RegisterSuccessfulAccess();
        if (user.MfaEnabled)
        {
            Record(now, user.Id, ActionMfaChallengeRequired, normalizedLogin, traceId);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return new LoginResult(LoginOutcome.MfaChallengeRequired, null);
        }

        var tokens = await _sessionIssuer.IssueAsync(user, deviceId: null, cancellationToken);
        Record(now, user.Id, ActionSucceeded, normalizedLogin, traceId);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return new LoginResult(LoginOutcome.Succeeded, tokens);
    }

    private static TimeSpan BackoffFor(int attempt) =>
        TimeSpan.FromMilliseconds(Math.Min(200, 20 * attempt) + Random.Shared.Next(0, 20));

    private void Record(DateTimeOffset now, Guid? actorUserId, string action, string? target, string? traceId) =>
        _auditRecorder.Record(new SecurityAuditEvent(now, actorUserId, action, TruncateForAudit(target), traceId));

    /// <summary>
    /// Bounds attacker-controlled audit text to the persistence limit
    /// (<c>audit_events.target varchar(256)</c>) without dropping the event.
    /// </summary>
    internal static string? TruncateForAudit(string? target) =>
        target is { Length: > AuthLoginLimits.MaxNormalizedLoginLength }
            ? target[..AuthLoginLimits.MaxNormalizedLoginLength]
            : target;

    internal static string NormalizeLogin(string? login) =>
        string.IsNullOrWhiteSpace(login) ? string.Empty : login.Trim().ToUpperInvariant();
}


