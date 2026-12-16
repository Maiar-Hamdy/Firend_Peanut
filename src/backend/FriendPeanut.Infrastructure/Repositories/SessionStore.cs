using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;

namespace FriendPeanut.Infrastructure.Repositories;

public class SessionStore : ISessionStore
{
    public Task<UserSession?> FindByIdAsync(Guid sessionId, CancellationToken cancellationToken = default)
        => throw new NotImplementedException("TODO: Implement SessionStore");

    public Task<UserSession?> FindByAccessTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default)
        => throw new NotImplementedException("TODO: Implement SessionStore");

    public void AddSession(UserSession session, RefreshToken refreshToken)
        => throw new NotImplementedException("TODO: Implement SessionStore");

    public void AddRefreshToken(RefreshToken refreshToken)
        => throw new NotImplementedException("TODO: Implement SessionStore");

    public Task<RefreshToken?> FindRefreshTokenByHashAsync(string tokenHash, CancellationToken cancellationToken = default)
        => throw new NotImplementedException("TODO: Implement SessionStore");

    public Task RevokeAllForUserAsync(Guid userId, DateTimeOffset revokedAt, CancellationToken cancellationToken = default)
        => throw new NotImplementedException("TODO: Implement SessionStore");

    public Task RevokeAllForDeviceAsync(Guid deviceId, DateTimeOffset revokedAt, CancellationToken cancellationToken = default)
        => throw new NotImplementedException("TODO: Implement SessionStore");

    public Task RevokeFamilyAsync(Guid familyId, DateTimeOffset revokedAt, CancellationToken cancellationToken = default)
        => throw new NotImplementedException("TODO: Implement SessionStore");
}
