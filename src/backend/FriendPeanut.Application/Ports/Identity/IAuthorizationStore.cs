using FriendPeanut.Domain.Identity;

namespace FriendPeanut.Application.Ports.Identity;

/// <summary>Reads roles, permissions, and resource grants for authorization (AUTH-05; DATA §3).</summary>
public interface IAuthorizationStore
{
    Task<IReadOnlyList<Guid>> GetRoleIdsAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Permission names granted without resource restriction (via role_permissions).</summary>
    Task<IReadOnlyList<string>> GetUnrestrictedPermissionNamesAsync(
        Guid userId,
        IReadOnlyList<Guid> roleIds,
        CancellationToken cancellationToken);

    /// <summary>Scoped grants whose subject is the user or one of the user's roles.</summary>
    Task<IReadOnlyList<ResourceGrant>> GetGrantsAsync(
        Guid userId,
        IReadOnlyList<Guid> roleIds,
        CancellationToken cancellationToken);

    Task<Guid?> FindRoleIdByCodeAsync(string roleCode, CancellationToken cancellationToken);

    Task<bool> PermissionExistsAsync(string permissionName, CancellationToken cancellationToken);
}
