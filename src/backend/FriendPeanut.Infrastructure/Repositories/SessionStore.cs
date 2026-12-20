using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;
using FriendPeanut.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Infrastructure.Repositories;

/// <summary>EF-backed session/refresh-token persistence (AUTH-03).</summary>
public sealed class SessionStore(FriendPeanutDbContext db) : ISessionStore
{
    public void AddSession(UserSession session, RefreshToken refreshToken)
    {
        db.Set<UserSession>().Add(session);
        db.RefreshTokens.Add(refreshToken);
    }

    public void AddRefreshToken(RefreshToken refreshToken) => db.RefreshTokens.Add(refreshToken);

    public Task<UserSession?> FindByIdAsync(Guid sessionId, CancellationToken cancellationToken)
        => db.Set<UserSession>().AsNoTracking().SingleOrDefaultAsync(s => s.Id == sessionId, cancellationToken);

    public Task<UserSession?> FindByAccessTokenHashAsync(string tokenHash, CancellationToken cancellationToken)
        => db.Set<UserSession>().AsNoTracking()
            .SingleOrDefaultAsync(s => s.AccessTokenHash == tokenHash, cancellationToken);

    public Task<RefreshToken?> FindRefreshTokenByHashAsync(string tokenHash, CancellationToken cancellationToken)
        => db.RefreshTokens.AsNoTracking()
            .SingleOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

    public async Task RevokeAllForUserAsync(Guid userId, DateTimeOffset revokedAt, CancellationToken cancellationToken)
    {
        var sessions = await db.Set<UserSession>()
            .Where(s => s.UserId == userId && s.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);
        var sessionIds = sessions.Select(s => s.Id).ToList();
        var tokens = await db.RefreshTokens
            .Where(t => sessionIds.Contains(t.SessionId) && t.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var session in sessions) session.Revoke(revokedAt);
        foreach (var token in tokens) token.Revoke(revokedAt);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task RevokeAllForDeviceAsync(Guid deviceId, DateTimeOffset revokedAt, CancellationToken cancellationToken)
    {
        var sessions = await db.Set<UserSession>()
            .Where(s => s.DeviceId == deviceId && s.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);
        var sessionIds = sessions.Select(s => s.Id).ToList();
        var tokens = await db.RefreshTokens
            .Where(t => sessionIds.Contains(t.SessionId) && t.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var session in sessions) session.Revoke(revokedAt);
        foreach (var token in tokens) token.Revoke(revokedAt);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task RevokeFamilyAsync(Guid familyId, DateTimeOffset revokedAt, CancellationToken cancellationToken)
    {
        var sessions = await db.Set<UserSession>()
            .Where(s => s.TokenFamilyId == familyId && s.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);
        var tokens = await db.RefreshTokens
            .Where(t => t.TokenFamilyId == familyId && t.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);

        foreach (var session in sessions) session.Revoke(revokedAt);
        foreach (var token in tokens) token.Revoke(revokedAt);
        await db.SaveChangesAsync(cancellationToken);
    }
}
