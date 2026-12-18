using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;

namespace FriendPeanut.Application.Authorization;

/// <summary>Effective access for one user: unrestricted permissions + scoped grants.</summary>
public sealed record EffectiveAccess(
    Guid UserId,
    AccessProfile Profile,
    IReadOnlySet<string> UnrestrictedPermissions,
    IReadOnlyList<ResourceGrant> Grants);

/// <summary>
/// AUTH-05 evaluator: every command/read is checked against the current
/// permission **and** every affected resource. An unrestricted (role) grant
/// covers any resource; otherwise an exact scoped grant is required.
/// Empty scope grants nothing, and changing a URL id cannot widen access
/// because the check always runs against the *target* resource here.
/// </summary>
public sealed class ResourceAuthorizationService(
    IAuthorizationStore authorizationStore,
    IUserAccountStore userAccountStore)
{
    public async Task<EffectiveAccess?> LoadAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await userAccountStore.FindByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var roleIds = await authorizationStore.GetRoleIdsAsync(userId, cancellationToken);
        var unrestricted = await authorizationStore.GetUnrestrictedPermissionNamesAsync(userId, roleIds, cancellationToken);
        var grants = await authorizationStore.GetGrantsAsync(userId, roleIds, cancellationToken);
        return new EffectiveAccess(
            userId,
            user.AccessProfile,
            unrestricted.ToHashSet(StringComparer.Ordinal),
            grants);
    }

    public static bool HasPermission(EffectiveAccess access, string permissionName) =>
        access.UnrestrictedPermissions.Contains(permissionName) ||
        access.Grants.Any(grant => grant.PermissionName == permissionName);

    /// <summary>
    /// Authorizes an action against one resource dimension. With no dimension
    /// requested (a truly global action) only an unrestricted permission counts.
    /// </summary>
    public static bool IsAuthorized(
        EffectiveAccess access,
        string permissionName,
        ResourceDimension? dimension = null,
        Guid? resourceId = null)
    {
        if (access.UnrestrictedPermissions.Contains(permissionName))
        {
            return true;
        }

        if (dimension is null || resourceId is null)
        {
            return false;
        }

        return access.Grants.Any(grant =>
            grant.PermissionName == permissionName &&
            grant.Dimension == dimension.Value &&
            grant.ResourceId == resourceId.Value);
    }
}

/// <summary>
/// AUTH-07 remote-eligibility policy (data level): remote use requires the
/// individually designated account flag **and** an approved device. VPN/proxy
/// transport evidence is owned by Network/Security (Yousef) and is evaluated
/// outside this policy; a LAN-only account stays ineligible here regardless.
/// </summary>
public static class RemoteEligibilityPolicy
{
    public static bool IsRemoteAllowed(User user, Device? device) =>
        user.RemoteEligible && device?.IsApproved == true;
}
