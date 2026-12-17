using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;

namespace FriendPeanut.Application.Features.Auth;

/// <summary>Bootstrap payload shape follows API Â§3 (example). Fields the
/// example leaves implicit (capabilities detail, season/periods) stay empty
/// until their owning sprints define them â€” nothing is invented here.</summary>
public sealed record BootstrapResponse(
    BootstrapUser User,
    IReadOnlyList<string> Permissions,
    BootstrapScopes Scopes,
    BootstrapSession Session,
    BootstrapDevice? Device,
    DateTimeOffset ServerTimeUtc,
    IReadOnlyDictionary<string, string> Capabilities,
    BootstrapCompatibility Compatibility);

public sealed record BootstrapUser(Guid Id, string? DisplayName, IReadOnlyList<string> AccessProfiles);

public sealed record BootstrapScopes(
    IReadOnlyList<Guid> WarehouseIds,
    IReadOnlyList<Guid> FactoryIds,
    IReadOnlyList<Guid> FinanceAccountIds);

public sealed record BootstrapSession(Guid Id, bool Remote, bool MfaSatisfied);

public sealed record BootstrapDevice(Guid Id, string Status);

public sealed record BootstrapCompatibility(int ApiMajor, string MinimumClientVersion);

/// <summary>
/// AUTH-03 protected bootstrap: effective permissions/scopes are always
/// loaded from current server state for the authenticated session â€” never
/// from client-supplied preferences (API Â§3; PLT-03).
/// </summary>
public sealed class BootstrapHandler(
    IUserAccountStore userAccountStore,
    ISessionStore sessionStore,
    IDeviceStore deviceStore,
    ResourceAuthorizationService authorizationService,
    IClock clock)
{
    // From the API Â§3 bootstrap example (interim value, pending the S9
    // release-compatibility manifest that owns this policy).
    private const string MinimumClientVersion = "1.0.0";

    public async Task<BootstrapResponse?> GetAsync(
        Guid userId,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        var user = await userAccountStore.FindByIdAsync(userId, cancellationToken);
        var session = await sessionStore.FindByIdAsync(sessionId, cancellationToken);
        if (user is null || session is null || session.UserId != userId || session.IsRevoked)
        {
            return null;
        }

        var access = await authorizationService.LoadAsync(userId, cancellationToken);
        if (access is null)
        {
            return null;
        }

        var permissions = new HashSet<string>(access.UnrestrictedPermissions, StringComparer.Ordinal);
        foreach (var grant in access.Grants)
        {
            permissions.Add(grant.PermissionName);
        }

        Device? device = session.DeviceId is { } deviceId
            ? await deviceStore.FindDeviceByIdAsync(deviceId, cancellationToken)
            : null;

        return new BootstrapResponse(
            new BootstrapUser(user.Id, user.DisplayName, [user.AccessProfile.ToString()]),
            permissions.OrderBy(p => p, StringComparer.Ordinal).ToArray(),
            new BootstrapScopes(
                ScopeIds(access, ResourceDimension.Warehouse),
                ScopeIds(access, ResourceDimension.Factory),
                ScopeIds(access, ResourceDimension.FinanceAccount)),
            new BootstrapSession(
                session.Id,
                Remote: RemoteEligibilityPolicy.IsRemoteAllowed(user, device),
                MfaSatisfied: !user.MfaEnabled),
            device is null ? null : new BootstrapDevice(device.Id, device.Status.ToString()),
            clock.UtcNow,
            new Dictionary<string, string>(),
            new BootstrapCompatibility(1, MinimumClientVersion));
    }


    private static IReadOnlyList<Guid> ScopeIds(EffectiveAccess access, ResourceDimension dimension)
    {
        return access.Grants
            .Where(g => g.Dimension == dimension && g.ResourceId.HasValue)
            .Select(g => g.ResourceId!.Value)
            .Distinct()
            .ToList();
    }


}

