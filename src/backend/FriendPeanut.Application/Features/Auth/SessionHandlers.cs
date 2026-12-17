using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;

namespace FriendPeanut.Application.Features.Auth;

/// <summary>Authenticated session identity produced by access-token validation.</summary>
public sealed record AuthenticatedSession(Guid UserId, Guid SessionId, Guid? DeviceId);

/// <summary>
/// Validates an opaque access token against current server state (AUTH-03):
/// session exists, not revoked, access token unexpired, account active, and
/// the user's security version still matches the session's issue-time version.
/// Signature-only validation is explicitly insufficient (BACKEND §5).
/// </summary>
public sealed class AccessTokenValidator(
    ISessionStore sessionStore,
    IUserAccountStore userAccountStore,
    ITokenGenerator tokenGenerator,
    IClock clock)
{
    public async Task<AuthenticatedSession?> ValidateAsync(string? accessToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return null;
        }

        var session = await sessionStore.FindByAccessTokenHashAsync(
            tokenGenerator.HashToken(accessToken), cancellationToken);
        if (session is null || session.IsRevoked || session.IsAccessExpiredAt(clock.UtcNow))
        {
            return null;
        }

        var user = await userAccountStore.FindByIdAsync(session.UserId, cancellationToken);
        if (user is null || !user.IsActive || user.SecurityVersion != session.SecurityVersionAtIssue)
        {
            return null;
        }

        return new AuthenticatedSession(user.Id, session.Id, session.DeviceId);
    }
}

/// <summary>
/// AUTH-03 refresh: one-time rotation of the opaque refresh token (plus
/// device proof), reuse detection revoking the whole family. Bounded
/// concurrency retry against fresh state; a conflicted attempt persists
/// nothing (no rotation, no audit), exhaustion fails generically.
/// </summary>
public sealed class RefreshSessionHandler(
    ISessionStore sessionStore,
    IUserAccountStore userAccountStore,
    IDeviceProofValidator deviceProofValidator,
    IAuditRecorder auditRecorder,
    ITokenGenerator tokenGenerator,
    IClock clock,
    IUnitOfWork unitOfWork,
    AuthSessionOptions options)
{
    public const string ActionRefreshed = "auth.session.refreshed";
    public const string ActionReuseDetected = "auth.session.reuse_detected";
    public const string ActionRefreshFailed = "auth.session.refresh_failed";

    private const int MaxCommitAttempts = 12;

    public sealed record Request(string? RefreshToken, string? DeviceProof);

    public async Task<LoginResult> RefreshAsync(Request request, string? traceId, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await AttemptAsync(request, traceId, now, cancellationToken);
            }
            catch (ConcurrencyConflictException) when (attempt < MaxCommitAttempts)
            {
                unitOfWork.ResetChangeTracker();
                await Task.Delay(Math.Min(200, 20 * attempt) + Random.Shared.Next(0, 20), cancellationToken);
            }
            catch (ConcurrencyConflictException)
            {
                unitOfWork.ResetChangeTracker();
                return new LoginResult(LoginOutcome.Failed, null);
            }
        }
    }

    private void Record(DateTimeOffset now, Guid? userId, string action, string? traceId) =>
        auditRecorder.Record(new SecurityAuditEvent(now, userId, action, null, traceId));

    private async Task<LoginResult> AttemptAsync(
        Request request, string? traceId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            Record(now, null, ActionRefreshFailed, traceId);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return new LoginResult(LoginOutcome.Failed, null);
        }

        var presented = await sessionStore.FindRefreshTokenByHashAsync(
            tokenGenerator.HashToken(request.RefreshToken), cancellationToken);
        if (presented is null)
        {
            Record(now, null, ActionRefreshFailed, traceId);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return new LoginResult(LoginOutcome.Failed, null);
        }

        var session = await sessionStore.FindByIdAsync(presented.SessionId, cancellationToken);
        if (session is null)
        {
            Record(now, null, ActionRefreshFailed, traceId);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return new LoginResult(LoginOutcome.Failed, null);
        }

        if (presented.IsReuseCandidate)
        {
            // Reuse of a rotated/revoked token == presumed theft: revoke the
            // entire family (all sessions + refresh tokens) and audit it.
            await sessionStore.RevokeFamilyAsync(presented.TokenFamilyId, now, cancellationToken);
            Record(now, session.UserId, ActionReuseDetected, traceId);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return new LoginResult(LoginOutcome.Failed, null);
        }

        var user = await userAccountStore.FindByIdAsync(session.UserId, cancellationToken);
        if (user is null || !user.IsActive ||
            user.SecurityVersion != session.SecurityVersionAtIssue ||
            session.IsRevoked || presented.IsExpiredAt(now) || session.RefreshExpiresAtUtc <= now)
        {
            Record(now, session.UserId, ActionRefreshFailed, traceId);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return new LoginResult(LoginOutcome.Failed, null);
        }

        if (!await deviceProofValidator.IsValidAsync(user, request.DeviceProof, cancellationToken))
        {
            Record(now, user.Id, ActionRefreshFailed, traceId);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return new LoginResult(LoginOutcome.Failed, null);
        }

        var newAccessToken = tokenGenerator.NewOpaqueToken();
        var newRefreshToken = tokenGenerator.NewOpaqueToken();
        var accessExpires = now + options.AccessTokenLifetime;
        var refreshExpires = now + options.RefreshTokenLifetime;

        var replacement = new RefreshToken(
            Guid.NewGuid(), session.Id, session.TokenFamilyId,
            tokenGenerator.HashToken(newRefreshToken), now, refreshExpires);
        presented.MarkReplaced(now, replacement.Id);
        sessionStore.AddRefreshToken(replacement);
        session.ReplaceAccessToken(
            tokenGenerator.HashToken(newAccessToken), accessExpires, refreshExpires);

        Record(now, user.Id, ActionRefreshed, traceId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new LoginResult(
            LoginOutcome.Succeeded,
            new IssuedTokens(newAccessToken, newRefreshToken, accessExpires));
    }
}

/// <summary>Revoke one session (logout) or all of the user's sessions (logout-all).</summary>
public sealed class LogoutHandlers(
    ISessionStore sessionStore,
    IAuditRecorder auditRecorder,
    IClock clock,
    IUnitOfWork unitOfWork)
{
    public const string ActionLogout = "auth.logout";
    public const string ActionLogoutAll = "auth.logout_all";

    public async Task LogoutAsync(Guid userId, Guid sessionId, string? traceId, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var session = await sessionStore.FindByIdAsync(sessionId, cancellationToken);
        if (session is null || session.UserId != userId || session.IsRevoked)
        {
            return;
        }

        session.Revoke(now);
        auditRecorder.Record(new SecurityAuditEvent(now, userId, ActionLogout, null, traceId));
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task LogoutAllAsync(Guid userId, string? traceId, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        await sessionStore.RevokeAllForUserAsync(userId, now, cancellationToken);
        auditRecorder.Record(new SecurityAuditEvent(now, userId, ActionLogoutAll, null, traceId));
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
