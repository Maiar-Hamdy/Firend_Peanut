using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;
using FriendPeanut.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Infrastructure.Identity;

/// <summary>EF-backed user/grant administration persistence (AUTH-08).</summary>
public sealed class EfIdentityAdminStore(FriendPeanutDbContext db) : IIdentityAdminStore
{
    public void AddUser(User user) => db.Set<User>().Add(user);

    public Task<int> CountActiveUsersWithProfileAsync(AccessProfile profile, CancellationToken cancellationToken)
        => db.Set<User>().CountAsync(u => u.IsActive && u.AccessProfile == profile, cancellationToken);

    public async Task AssignProfileRoleAsync(Guid userId, AccessProfile profile, CancellationToken cancellationToken)
    {
        var roleCode = profile.ToString();
        var roleId = await db.Roles.Where(r => r.Code == roleCode)
            .Select(r => (Guid?)r.Id).FirstOrDefaultAsync(cancellationToken);

        if (roleId is null)
        {
            var role = new Role(Guid.NewGuid(), roleCode, roleCode);
            db.Roles.Add(role);
            roleId = role.Id;
        }

        var exists = await db.Set<UserRole>()
            .AnyAsync(ur => ur.UserId == userId && ur.RoleId == roleId.Value, cancellationToken);
        if (!exists)
        {
            db.Set<UserRole>().Add(new UserRole(userId, roleId.Value));
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public void AddGrant(ResourceGrant grant) => db.ResourceGrants.Add(grant);

    public async Task<bool> RemoveGrantAsync(Guid grantId, CancellationToken cancellationToken)
    {
        var grant = await db.ResourceGrants.SingleOrDefaultAsync(g => g.Id == grantId, cancellationToken);
        if (grant is null) return false;

        db.ResourceGrants.Remove(grant);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
