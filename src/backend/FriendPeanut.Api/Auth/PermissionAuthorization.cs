using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Ports.Identity;
using Microsoft.AspNetCore.Authorization;

namespace FriendPeanut.Api.Auth;

/// <summary>
/// Operation-level permission requirement. The name matches a stable
/// PermissionCatalog entry and is checked against current server-side
/// authorization data, not a self-asserted client claim.
/// </summary>
public sealed record PermissionRequirement(string PermissionName) : IAuthorizationRequirement;

public sealed class PermissionAuthorizationHandler(
    IAuthorizationStore authorizationStore,
    IUserAccountStore userAccountStore) : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        if (string.IsNullOrWhiteSpace(requirement.PermissionName))
            return;

        var userIdValue = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? context.User.FindFirst("sub")?.Value;
        if (!Guid.TryParse(userIdValue, out var userId) || userId == Guid.Empty)
            return;

        var user = await userAccountStore.FindByIdAsync(userId, context.CancellationToken());
        if (user is null || !user.IsActive)
            return;

        var roleIds = await authorizationStore.GetRoleIdsAsync(userId, context.CancellationToken());
        var unrestricted = await authorizationStore.GetUnrestrictedPermissionNamesAsync(
            userId, roleIds, context.CancellationToken());
        if (unrestricted.Contains(requirement.PermissionName, StringComparer.Ordinal))
        {
            context.Succeed(requirement);
            return;
        }

        var grants = await authorizationStore.GetGrantsAsync(userId, roleIds, context.CancellationToken());
        if (grants.Any(g => string.Equals(g.PermissionName, requirement.PermissionName, StringComparison.Ordinal)))
        {
            context.Succeed(requirement);
        }
    }
}

internal static class AuthorizationHandlerContextExtensions
{
    public static System.Threading.CancellationToken CancellationToken(this AuthorizationHandlerContext context)
        => context.Resource is Microsoft.AspNetCore.Http.HttpContext httpContext
            ? httpContext.RequestAborted
            : System.Threading.CancellationToken.None;
}
