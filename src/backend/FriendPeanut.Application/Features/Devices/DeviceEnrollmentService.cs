using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Features.Auth;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;

namespace FriendPeanut.Application.Features.Devices;

public enum DeviceOutcome
{
    Done,
    Forbidden,
    NotFound,
    NotActionable,
}

/// <summary>
/// AUTH-06 enrollment lifecycle (data level): request → approve/reject →
/// revoke. Approval requires the named TechnicalSupport permission
/// (<c>support.devices.manage</c>) evaluated by AUTH-05; revocation also
/// revokes the device's certificates and live sessions. The cryptographic
/// device-proof mechanism itself remains OPEN I-4 — login/refresh keep
/// failing closed at the <see cref="IDeviceProofValidator"/> port until it lands.
/// </summary>
public sealed class DeviceEnrollmentService(
    IDeviceStore deviceStore,
    ISessionStore sessionStore,
    ResourceAuthorizationService authorizationService,
    IAuditRecorder auditRecorder,
    IClock clock,
    IUnitOfWork unitOfWork,
    AuthDeviceOptions options)
{
    public const string ActionEnrollmentRequested = "device.enrollment.requested";
    public const string ActionDeviceApproved = "device.approved";
    public const string ActionDeviceRevoked = "device.revoked";

    public async Task<Guid> RequestEnrollmentAsync(
        Guid requestingUserId,
        string publicFingerprint,
        DateTimeOffset certificateExpiresAtUtc,
        string? label,
        string? traceId,
        CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var device = new Device(Guid.NewGuid(), requestingUserId, label, now);
        var certificate = new DeviceCertificate(
            Guid.NewGuid(), device.Id, publicFingerprint, certificateExpiresAtUtc, now);
        var enrollment = new DeviceEnrollment(
            Guid.NewGuid(), device.Id, requestingUserId, now, now + options.EnrollmentLifetime);

        deviceStore.AddDevice(device, certificate, enrollment);
        Record(requestingUserId, ActionEnrollmentRequested, device.Id.ToString(), traceId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return device.Id;
    }

    public async Task<DeviceOutcome> ApproveAsync(
        Guid callerUserId, Guid deviceId, string? traceId, CancellationToken cancellationToken)
    {
        if (!await CallerCanManageDevicesAsync(callerUserId, cancellationToken))
        {
            return DeviceOutcome.Forbidden;
        }

        var device = await deviceStore.FindDeviceByIdAsync(deviceId, cancellationToken);
        if (device is null)
        {
            return DeviceOutcome.NotFound;
        }

        var now = clock.UtcNow;
        var enrollment = await deviceStore.FindPendingEnrollmentAsync(deviceId, cancellationToken);
        if (enrollment is null || !enrollment.IsActionableAt(now))
        {
            return DeviceOutcome.NotActionable;
        }

        enrollment.Approve();
        device.Approve(now);
        Record(callerUserId, ActionDeviceApproved, deviceId.ToString(), traceId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return DeviceOutcome.Done;
    }

    public async Task<DeviceOutcome> RevokeAsync(
        Guid callerUserId, Guid deviceId, string? traceId, CancellationToken cancellationToken)
    {
        if (!await CallerCanManageDevicesAsync(callerUserId, cancellationToken))
        {
            return DeviceOutcome.Forbidden;
        }

        var device = await deviceStore.FindDeviceByIdAsync(deviceId, cancellationToken);
        if (device is null)
        {
            return DeviceOutcome.NotFound;
        }

        var now = clock.UtcNow;
        device.Revoke(now);
        foreach (var certificate in await deviceStore.GetCertificatesAsync(deviceId, cancellationToken))
        {
            certificate.Revoke(now);
        }

        await sessionStore.RevokeAllForDeviceAsync(deviceId, now, cancellationToken);
        Record(callerUserId, ActionDeviceRevoked, deviceId.ToString(), traceId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return DeviceOutcome.Done;
    }

    private async Task<bool> CallerCanManageDevicesAsync(Guid callerUserId, CancellationToken cancellationToken)
    {
        var access = await authorizationService.LoadAsync(callerUserId, cancellationToken);
        return access is not null &&
               ResourceAuthorizationService.HasPermission(access, PermissionCatalog.SupportDevicesManage);
    }

    private void Record(Guid actorUserId, string action, string? target, string? traceId) =>
        auditRecorder.Record(new SecurityAuditEvent(clock.UtcNow, actorUserId, action, target, traceId));
}
