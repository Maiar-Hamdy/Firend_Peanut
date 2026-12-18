namespace FriendPeanut.Domain.Identity;

public enum DeviceStatus
{
    Pending,
    Approved,
    Revoked,
}

/// <summary>
/// Enrolled device (AUTH-06; DATA §3 <c>devices</c>). A device grants no
/// business access until explicitly approved; the device label is never
/// authentication — the (still unspecified, I-4) proof mechanism is.
/// </summary>
public sealed class Device
{
    private Device()
    {
    }

    public Device(Guid id, Guid ownerUserId, string? label, DateTimeOffset createdAtUtc)
    {
        Id = id;
        OwnerUserId = ownerUserId;
        Label = label;
        Status = DeviceStatus.Pending;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid OwnerUserId { get; private set; }

    public string? Label { get; private set; }

    public DeviceStatus Status { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset? ApprovedAtUtc { get; private set; }

    public DateTimeOffset? RevokedAtUtc { get; private set; }

    public bool IsApproved => Status == DeviceStatus.Approved;

    public void Approve(DateTimeOffset nowUtc)
    {
        Status = DeviceStatus.Approved;
        ApprovedAtUtc = nowUtc;
        RevokedAtUtc = null;
    }

    public void Revoke(DateTimeOffset nowUtc)
    {
        Status = DeviceStatus.Revoked;
        RevokedAtUtc = nowUtc;
    }
}
