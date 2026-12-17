using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Features.Auth;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;

namespace FriendPeanut.Application.Features.Admin;

public enum AdminOutcome
{
    Done,
    Forbidden,
    NotFound,
    Conflict,
    LastOwnerProtected,
    ValidationFailed,
}

/// <summary>
/// AUTH-08 user/grant administration service layer. Every operation first
/// loads the caller's effective access and demands the explicit manage
/// permission (an unauthenticated or under-privileged caller changes
/// nothing); every successful change is audited in the same unit of work
/// and bumps security state so affected sessions/caches are invalidated
/// by the AUTH-03 validator.
/// </summary>
public sealed class AdminUserService(
    IUserAccountStore userStore,
    IIdentityAdminStore adminStore,
    IAuthorizationStore authorizationStore,
    ResourceAuthorizationService authorizationService,
    IPasswordVerifier passwordVerifier,
    ISessionStore sessionStore,
    IAuditRecorder auditRecorder,
    IClock clock,
    IUnitOfWork unitOfWork)
{
    public const string ActionUserCreated = "admin.user.created";
    public const string ActionUserActivated = "admin.user.activated";
    public const string ActionUserDeactivated = "admin.user.deactivated";
    public const string ActionProfileChanged = "admin.user.profile_changed";
    public const string ActionRemoteEligibilityChanged = "admin.user.remote_eligibility_changed";
    public const string ActionGrantAdded = "admin.grant.added";
    public const string ActionGrantRemoved = "admin.grant.removed";

    public sealed record CreateUserCommand(
        string Login,
        string Password,
        string? DisplayName,
        AccessProfile AccessProfile,
        bool RemoteEligible = false);

    public async Task<(AdminOutcome Outcome, Guid? UserId)> CreateUserAsync(
        Guid callerUserId,
        CreateUserCommand command,
        string? traceId,
        CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.AdminUsersManage, cancellationToken))
        {
            return (AdminOutcome.Forbidden, null);
        }

        if (string.IsNullOrWhiteSpace(command.Login) || string.IsNullOrEmpty(command.Password) ||
            command.Login.Trim().Length > AuthLoginLimits.MaxNormalizedLoginLength)
        {
            return (AdminOutcome.ValidationFailed, null);
        }

        var normalizedLogin = command.Login.Trim().ToUpperInvariant();
        if (await userStore.FindByNormalizedLoginAsync(normalizedLogin, cancellationToken) is not null)
        {
            return (AdminOutcome.Conflict, null);
        }

        var user = new User(
            Guid.NewGuid(),
            normalizedLogin,
            passwordVerifier.HashPassword(command.Password),
            isActive: true,
            mfaEnabled: false,
            command.AccessProfile,
            command.DisplayName,
            command.RemoteEligible);
        adminStore.AddUser(user);
        await adminStore.AssignProfileRoleAsync(user.Id, command.AccessProfile, cancellationToken);

        Record(callerUserId, ActionUserCreated, normalizedLogin, traceId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return (AdminOutcome.Done, user.Id);
    }

    public async Task<AdminOutcome> SetActiveAsync(
        Guid callerUserId, Guid targetUserId, bool isActive, string? traceId, CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.AdminUsersManage, cancellationToken))
        {
            return AdminOutcome.Forbidden;
        }

        var target = await userStore.FindByIdAsync(targetUserId, cancellationToken);
        if (target is null)
        {
            return AdminOutcome.NotFound;
        }

        if (!isActive && target.AccessProfile == AccessProfile.BusinessAdmin && target.IsActive &&
            await adminStore.CountActiveUsersWithProfileAsync(AccessProfile.BusinessAdmin, cancellationToken) <= 1)
        {
            return AdminOutcome.LastOwnerProtected;
        }

        target.SetActive(isActive);
        if (!isActive)
        {
            await sessionStore.RevokeAllForUserAsync(targetUserId, clock.UtcNow, cancellationToken);
        }

        Record(callerUserId, isActive ? ActionUserActivated : ActionUserDeactivated, target.NormalizedLogin, traceId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return AdminOutcome.Done;
    }

    public async Task<AdminOutcome> SetProfileAsync(
        Guid callerUserId, Guid targetUserId, AccessProfile profile, string? traceId, CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.AdminUsersManage, cancellationToken))
        {
            return AdminOutcome.Forbidden;
        }

        var target = await userStore.FindByIdAsync(targetUserId, cancellationToken);
        if (target is null)
        {
            return AdminOutcome.NotFound;
        }

        if (target.AccessProfile == AccessProfile.BusinessAdmin &&
            profile != AccessProfile.BusinessAdmin && target.IsActive &&
            await adminStore.CountActiveUsersWithProfileAsync(AccessProfile.BusinessAdmin, cancellationToken) <= 1)
        {
            return AdminOutcome.LastOwnerProtected;
        }

        target.SetAccessProfile(profile);
        await adminStore.AssignProfileRoleAsync(targetUserId, profile, cancellationToken);
        Record(callerUserId, ActionProfileChanged, target.NormalizedLogin, traceId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return AdminOutcome.Done;
    }

    public async Task<AdminOutcome> SetRemoteEligibleAsync(
        Guid callerUserId, Guid targetUserId, bool remoteEligible, string? traceId, CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.AdminUsersManage, cancellationToken))
        {
            return AdminOutcome.Forbidden;
        }

        var target = await userStore.FindByIdAsync(targetUserId, cancellationToken);
        if (target is null)
        {
            return AdminOutcome.NotFound;
        }

        target.SetRemoteEligible(remoteEligible);
        Record(callerUserId, ActionRemoteEligibilityChanged, target.NormalizedLogin, traceId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return AdminOutcome.Done;
    }

    public async Task<AdminOutcome> AddGrantAsync(
        Guid callerUserId,
        Guid? subjectUserId,
        Guid? subjectRoleId,
        ResourceDimension dimension,
        Guid resourceId,
        string permissionName,
        string? traceId,
        CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.AdminGrantsManage, cancellationToken))
        {
            return AdminOutcome.Forbidden;
        }

        if (!PermissionCatalog.IsKnown(permissionName) ||
            !await authorizationStore.PermissionExistsAsync(permissionName, cancellationToken))
        {
            return AdminOutcome.ValidationFailed;
        }

        adminStore.AddGrant(new ResourceGrant(
            Guid.NewGuid(), subjectUserId, subjectRoleId, dimension, resourceId,
            permissionName, clock.UtcNow, callerUserId));
        Record(callerUserId, ActionGrantAdded, permissionName, traceId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return AdminOutcome.Done;
    }

    public async Task<AdminOutcome> RemoveGrantAsync(
        Guid callerUserId, Guid grantId, string? traceId, CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.AdminGrantsManage, cancellationToken))
        {
            return AdminOutcome.Forbidden;
        }

        if (!await adminStore.RemoveGrantAsync(grantId, cancellationToken))
        {
            return AdminOutcome.NotFound;
        }

        Record(callerUserId, ActionGrantRemoved, grantId.ToString(), traceId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return AdminOutcome.Done;
    }

    private async Task<bool> CallerHasAsync(
        Guid callerUserId, string permissionName, CancellationToken cancellationToken)
    {
        var access = await authorizationService.LoadAsync(callerUserId, cancellationToken);
        return access is not null && ResourceAuthorizationService.HasPermission(access, permissionName);
    }

    private void Record(Guid callerUserId, string action, string? target, string? traceId) =>
        auditRecorder.Record(new SecurityAuditEvent(clock.UtcNow, callerUserId, action, target, traceId));
}
