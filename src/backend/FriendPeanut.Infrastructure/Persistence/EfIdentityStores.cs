using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Infrastructure.Persistence;

/// <summary>EF-backed session/refresh-token store (AUTH-03).</summary>
public sealed class EfSessionStore(FriendPeanutDbContext dbContext) : ISessionStore
{
    public void AddSession(UserSession session, RefreshToken refreshToken)
    {
        dbContext.Sessions.Add(session);
        dbContext.RefreshTokens.Add(refreshToken);
    }

    public void AddRefreshToken(RefreshToken refreshToken) => dbContext.RefreshTokens.Add(refreshToken);

    public Task<UserSession?> FindByAccessTokenHashAsync(string accessTokenHash, CancellationToken cancellationToken) =>
        dbContext.Sessions.FirstOrDefaultAsync(s => s.AccessTokenHash == accessTokenHash, cancellationToken);

    public Task<UserSession?> FindByIdAsync(Guid sessionId, CancellationToken cancellationToken) =>
        dbContext.Sessions.FirstOrDefaultAsync(s => s.Id == sessionId, cancellationToken);

    public Task<RefreshToken?> FindRefreshTokenByHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        dbContext.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

    public async Task RevokeAllForUserAsync(Guid userId, DateTimeOffset nowUtc, CancellationToken cancellationToken)
    {
        var sessions = await dbContext.Sessions
            .Where(s => s.UserId == userId && s.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var session in sessions)
        {
            session.Revoke(nowUtc);
        }

        await RevokeRefreshTokensForSessionsAsync(sessions.Select(s => s.Id).ToArray(), nowUtc, cancellationToken);
    }

    public async Task RevokeAllForDeviceAsync(Guid deviceId, DateTimeOffset nowUtc, CancellationToken cancellationToken)
    {
        var sessions = await dbContext.Sessions
            .Where(s => s.DeviceId == deviceId && s.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var session in sessions)
        {
            session.Revoke(nowUtc);
        }

        await RevokeRefreshTokensForSessionsAsync(sessions.Select(s => s.Id).ToArray(), nowUtc, cancellationToken);
    }

    public async Task RevokeFamilyAsync(Guid tokenFamilyId, DateTimeOffset nowUtc, CancellationToken cancellationToken)
    {
        var sessions = await dbContext.Sessions
            .Where(s => s.TokenFamilyId == tokenFamilyId && s.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var session in sessions)
        {
            session.Revoke(nowUtc);
        }

        var tokens = await dbContext.RefreshTokens
            .Where(t => t.TokenFamilyId == tokenFamilyId && t.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var token in tokens)
        {
            token.Revoke(nowUtc);
        }
    }

    private async Task RevokeRefreshTokensForSessionsAsync(
        Guid[] sessionIds, DateTimeOffset nowUtc, CancellationToken cancellationToken)
    {
        if (sessionIds.Length == 0)
        {
            return;
        }

        var tokens = await dbContext.RefreshTokens
            .Where(t => sessionIds.Contains(t.SessionId) && t.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var token in tokens)
        {
            token.Revoke(nowUtc);
        }
    }
}

/// <summary>EF-backed authorization reads (AUTH-04/05).</summary>
public sealed class EfAuthorizationStore(FriendPeanutDbContext dbContext) : IAuthorizationStore
{
    public async Task<IReadOnlyList<Guid>> GetRoleIdsAsync(Guid userId, CancellationToken cancellationToken) =>
        await dbContext.UserRoles.AsNoTracking()
            .Where(ur => ur.UserId == userId)
            .Select(ur => ur.RoleId)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<string>> GetUnrestrictedPermissionNamesAsync(
        Guid userId,
        IReadOnlyList<Guid> roleIds,
        CancellationToken cancellationToken)
    {
        if (roleIds.Count == 0)
        {
            return [];
        }

        return await dbContext.RolePermissions.AsNoTracking()
            .Where(rp => roleIds.Contains(rp.RoleId))
            .Join(dbContext.Permissions.AsNoTracking(),
                rp => rp.PermissionId,
                p => p.Id,
                (_, p) => p.Name)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ResourceGrant>> GetGrantsAsync(
        Guid userId,
        IReadOnlyList<Guid> roleIds,
        CancellationToken cancellationToken) =>
        await dbContext.ResourceGrants.AsNoTracking()
            .Where(g => g.UserId == userId || (g.RoleId != null && roleIds.Contains(g.RoleId.Value)))
            .ToListAsync(cancellationToken);

    public Task<Guid?> FindRoleIdByCodeAsync(string roleCode, CancellationToken cancellationToken) =>
        dbContext.Roles.AsNoTracking()
            .Where(r => r.Code == roleCode)
            .Select(r => (Guid?)r.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> PermissionExistsAsync(string permissionName, CancellationToken cancellationToken) =>
        dbContext.Permissions.AsNoTracking().AnyAsync(p => p.Name == permissionName, cancellationToken);
}

/// <summary>EF-backed device store (AUTH-06).</summary>
public sealed class EfDeviceStore(FriendPeanutDbContext dbContext) : IDeviceStore
{
    public void AddDevice(Device device, DeviceCertificate certificate, DeviceEnrollment enrollment)
    {
        dbContext.Devices.Add(device);
        dbContext.DeviceCertificates.Add(certificate);
        dbContext.DeviceEnrollments.Add(enrollment);
    }

    public Task<Device?> FindDeviceByIdAsync(Guid deviceId, CancellationToken cancellationToken) =>
        dbContext.Devices.FirstOrDefaultAsync(d => d.Id == deviceId, cancellationToken);

    public Task<DeviceEnrollment?> FindPendingEnrollmentAsync(Guid deviceId, CancellationToken cancellationToken) =>
        dbContext.DeviceEnrollments
            .Where(e => e.DeviceId == deviceId && e.Status == DeviceEnrollmentStatus.Pending)
            .OrderByDescending(e => e.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<DeviceCertificate>> GetCertificatesAsync(
        Guid deviceId, CancellationToken cancellationToken) =>
        await dbContext.DeviceCertificates
            .Where(c => c.DeviceId == deviceId)
            .ToListAsync(cancellationToken);
}

/// <summary>EF-backed identity administration store (AUTH-08).</summary>
public sealed class EfIdentityAdminStore(FriendPeanutDbContext dbContext) : IIdentityAdminStore
{
    public void AddUser(User user) => dbContext.Users.Add(user);

    public Task<int> CountActiveUsersWithProfileAsync(AccessProfile profile, CancellationToken cancellationToken) =>
        dbContext.Users.AsNoTracking()
            .CountAsync(u => u.AccessProfile == profile && u.IsActive, cancellationToken);

    public async Task AssignProfileRoleAsync(Guid userId, AccessProfile profile, CancellationToken cancellationToken)
    {
        var roleId = await dbContext.Roles
            .Where(r => r.Code == profile.ToString())
            .Select(r => r.Id)
            .SingleAsync(cancellationToken);

        var existing = await dbContext.UserRoles
            .Where(ur => ur.UserId == userId)
            .ToListAsync(cancellationToken);
        dbContext.UserRoles.RemoveRange(existing);
        dbContext.UserRoles.Add(new UserRole(userId, roleId));
    }

    public void AddGrant(ResourceGrant grant) => dbContext.ResourceGrants.Add(grant);

    public async Task<bool> RemoveGrantAsync(Guid grantId, CancellationToken cancellationToken)
    {
        var grant = await dbContext.ResourceGrants.FirstOrDefaultAsync(g => g.Id == grantId, cancellationToken);
        if (grant is null)
        {
            return false;
        }

        dbContext.ResourceGrants.Remove(grant);
        return true;
    }
}
