using FriendPeanut.Domain.Identity;

namespace FriendPeanut.Application.Ports.Identity;

/// <summary>Persistence for session families and refresh tokens (AUTH-03; DATA §3).</summary>
public interface ISessionStore
{
    void AddSession(UserSession session, RefreshToken refreshToken);

    void AddRefreshToken(RefreshToken refreshToken);

    Task<UserSession?> FindByAccessTokenHashAsync(string accessTokenHash, CancellationToken cancellationToken);

    Task<UserSession?> FindByIdAsync(Guid sessionId, CancellationToken cancellationToken);

    Task<RefreshToken?> FindRefreshTokenByHashAsync(string tokenHash, CancellationToken cancellationToken);

    Task RevokeAllForUserAsync(Guid userId, DateTimeOffset nowUtc, CancellationToken cancellationToken);

    Task RevokeAllForDeviceAsync(Guid deviceId, DateTimeOffset nowUtc, CancellationToken cancellationToken);

    Task RevokeFamilyAsync(Guid tokenFamilyId, DateTimeOffset nowUtc, CancellationToken cancellationToken);
}
