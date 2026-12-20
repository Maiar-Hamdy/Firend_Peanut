using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Common.Exceptions;

namespace FriendPeanut.Domain.Identity;

public class AppUser : AggregateRoot
{
    public short SlotNo { get; private set; }
    public string Username { get; private set; } = null!;
    public string DisplayName { get; private set; } = null!;
    public string? PasswordHash { get; private set; }
    public string Status { get; private set; } = null!;
    public bool MustChangePassword { get; private set; }
    public bool RemoteAccessEnabled { get; private set; }
    public int FailedLoginCount { get; private set; }
    public Guid SecurityStamp { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private AppUser() { }

    public AppUser(Guid id, short slotNo, string username, string displayName) : base(id)
    {
        if (slotNo < 1 || slotNo > 15)
            throw new DomainException("Slot number must be between 1 and 15.");

        SlotNo = slotNo;
        Username = Guard.AgainstNullOrWhiteSpace(username, nameof(username));
        DisplayName = Guard.AgainstNullOrWhiteSpace(displayName, nameof(displayName));
        Status = "INACTIVE";
        MustChangePassword = true;
        RemoteAccessEnabled = false;
        FailedLoginCount = 0;
        SecurityStamp = Guid.NewGuid();
        CreatedAt = DateTime.UtcNow;
    }

    public void SetPassword(string passwordHash)
    {
        PasswordHash = Guard.AgainstNullOrWhiteSpace(passwordHash, nameof(passwordHash));
        if (Status == "INACTIVE") Status = "ACTIVE";
    }

    public void RecordFailedLogin()
    {
        FailedLoginCount++;
        if (FailedLoginCount >= 5)
        {
            Status = "LOCKED";
        }
    }

    public void ResetFailedLoginCount()
    {
        FailedLoginCount = 0;
    }

    public void Unlock()
    {
        if (Status != "LOCKED")
            throw new BusinessRuleViolationException("Only locked accounts can be unlocked.");
        Status = "ACTIVE";
        FailedLoginCount = 0;
    }

    public void EnableRemoteAccess()
    {
        RemoteAccessEnabled = true;
        SecurityStamp = Guid.NewGuid();
    }

    public void DisableRemoteAccess()
    {
        RemoteAccessEnabled = false;
        SecurityStamp = Guid.NewGuid();
    }

    public void RequirePasswordChange()
    {
        MustChangePassword = true;
    }

    public void CompletePasswordChange()
    {
        MustChangePassword = false;
    }
}
