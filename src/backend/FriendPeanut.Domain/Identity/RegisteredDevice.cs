using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Common.Exceptions;

namespace FriendPeanut.Domain.Identity;

public class RegisteredDevice : AggregateRoot
{
    public string ExternalDeviceKey { get; private set; } = null!;
    public string DisplayName { get; private set; } = null!;
    public string Status { get; private set; } = null!;
    public Guid? ApprovedBy { get; private set; }
    public DateTime? ApprovedAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }

    private RegisteredDevice() { }

    public RegisteredDevice(Guid id, string externalDeviceKey, string displayName) : base(id)
    {
        ExternalDeviceKey = Guard.AgainstNullOrWhiteSpace(externalDeviceKey, nameof(externalDeviceKey));
        DisplayName = Guard.AgainstNullOrWhiteSpace(displayName, nameof(displayName));
        Status = "PENDING";
    }

    public void Approve(Guid approvedBy)
    {
        if (Status != "PENDING")
            throw new BusinessRuleViolationException("Only pending devices can be approved.");
        Status = "APPROVED";
        ApprovedBy = approvedBy;
        ApprovedAt = DateTime.UtcNow;
    }

    public void Revoke()
    {
        if (Status != "APPROVED")
            throw new BusinessRuleViolationException("Only approved devices can be revoked.");
        Status = "REVOKED";
        RevokedAt = DateTime.UtcNow;
    }
}
