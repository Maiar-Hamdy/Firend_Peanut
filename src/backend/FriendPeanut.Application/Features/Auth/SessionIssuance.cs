using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;

namespace FriendPeanut.Application.Features.Auth;

/// <summary>Newly issued opaque tokens. Plaintext exists only here, never persisted.</summary>
public sealed record IssuedTokens(string AccessToken, string RefreshToken, DateTimeOffset AccessExpiresAtUtc);

/// <summary>
/// AUTH-03 login result. <see cref="Tokens"/> is present only on full
/// credential success for a non-MFA account; AUTH-02/AUTH-06 boundaries keep
/// every other path tokenless.
/// </summary>
public sealed record LoginResult(LoginOutcome Outcome, IssuedTokens? Tokens);

/// <summary>Creates a session family + first refresh token (AUTH-03). Entities are added to the caller's unit of work.</summary>
public interface ISessionIssuer
{
    Task<IssuedTokens> IssueAsync(User user, Guid? deviceId, CancellationToken cancellationToken);
}

/// <summary>Default issuer used by the Api composition root.</summary>
public sealed class SessionIssuer(
    ISessionStore sessionStore,
    ITokenGenerator tokenGenerator,
    IClock clock,
    AuthSessionOptions options) : ISessionIssuer
{
    public Task<IssuedTokens> IssueAsync(User user, Guid? deviceId, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var familyId = Guid.NewGuid();
        var accessToken = tokenGenerator.NewOpaqueToken();
        var refreshToken = tokenGenerator.NewOpaqueToken();
        var accessExpires = now + options.AccessTokenLifetime;
        var refreshExpires = now + options.RefreshTokenLifetime;

        var session = new UserSession(
            Guid.NewGuid(),
            user.Id,
            familyId,
            tokenGenerator.HashToken(accessToken),
            accessExpires,
            refreshExpires,
            user.SecurityVersion,
            now,
            deviceId);
        var refresh = new RefreshToken(
            Guid.NewGuid(),
            session.Id,
            familyId,
            tokenGenerator.HashToken(refreshToken),
            now,
            refreshExpires);

        sessionStore.AddSession(session, refresh);
        return Task.FromResult(new IssuedTokens(accessToken, refreshToken, accessExpires));
    }
}
