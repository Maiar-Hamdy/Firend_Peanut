namespace FriendPeanut.Domain.Identity;

public enum DeviceEnrollmentStatus
{
    Pending,
    Approved,
    Rejected,
    Expired,
}

/// <summary>
/// Short-lived enrollment request (AUTH-06; API §3). No business access
/// exists before approval; an unapproved or expired enrollment is inert.
/// </summary>
public sealed class DeviceEnrollment
{
    private DeviceEnrollment()
    {
    }

    public DeviceEnrollment(
        Guid id,
        Guid deviceId,
        Guid requestedByUserId,
        DateTimeOffset createdAtUtc,
        DateTimeOffset expiresAtUtc)
    {
        Id = id;
        DeviceId = deviceId;
        RequestedByUserId = requestedByUserId;
        Status = DeviceEnrollmentStatus.Pending;
        CreatedAtUtc = createdAtUtc;
        ExpiresAtUtc = expiresAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid DeviceId { get; private set; }

    public Guid RequestedByUserId { get; private set; }

    public DeviceEnrollmentStatus Status { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset ExpiresAtUtc { get; private set; }

    public bool IsActionableAt(DateTimeOffset nowUtc) =>
        Status == DeviceEnrollmentStatus.Pending && ExpiresAtUtc > nowUtc;

    public void Approve() => Status = DeviceEnrollmentStatus.Approved;

    public void Reject() => Status = DeviceEnrollmentStatus.Rejected;

    public void Expire() => Status = DeviceEnrollmentStatus.Expired;
}
