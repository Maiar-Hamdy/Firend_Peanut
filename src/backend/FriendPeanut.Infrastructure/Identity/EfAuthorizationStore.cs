using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;
using FriendPeanut.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Infrastructure.Identity;

/// <summary>
/// AUTH-05 authorization reads. Unrestricted permissions come only from
/// role_permissions; scoped grants come from resource_grants for either the
/// user or one of the user's roles. No business data is read here.
/// </summary>
public sealed class EfAuthorizationStore(FriendPeanutDbContext db) : IAuthorizationStore
{
    public async Task<IReadOnlyList<Guid>> GetRoleIdsAsync(Guid userId, CancellationToken cancellationToken)
        => await db.Set<UserRole>().AsNoTracking()
            .Where(ur => ur.UserId == userId)
            .Select(ur => ur.RoleId)
            .Distinct()
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<string>> GetUnrestrictedPermissionNamesAsync(
        Guid userId, IReadOnlyList<Guid> roleIds, CancellationToken cancellationToken)
    {
        if (roleIds.Count == 0) return [];

        return await (
            from ur in db.Set<UserRole>().AsNoTracking()
            join rp in db.RolePermissions.AsNoTracking() on ur.RoleId equals rp.RoleId
            join p in db.Permissions.AsNoTracking() on rp.PermissionId equals p.Id
            where ur.UserId == userId && roleIds.Contains(ur.RoleId)
            select p.Code
        ).Distinct().ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ResourceGrant>> GetGrantsAsync(
        Guid userId, IReadOnlyList<Guid> roleIds, CancellationToken cancellationToken)
    {
        var roleIdList = roleIds.ToList();
        return await db.ResourceGrants.AsNoTracking()
            .Where(g => g.UserId == userId ||
                        (g.RoleId.HasValue && roleIdList.Contains(g.RoleId.Value)))
            .ToListAsync(cancellationToken);
    }

    public Task<Guid?> FindRoleIdByCodeAsync(string roleCode, CancellationToken cancellationToken)
        => db.Roles.AsNoTracking()
            .Where(r => r.Code == roleCode)
            .Select(r => (Guid?)r.Id)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> PermissionExistsAsync(string permissionName, CancellationToken cancellationToken)
        => db.Permissions.AsNoTracking()
            .AnyAsync(p => p.Code == permissionName || p.Name == permissionName, cancellationToken);
}
