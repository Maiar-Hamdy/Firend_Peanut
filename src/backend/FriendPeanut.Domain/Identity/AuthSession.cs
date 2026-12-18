using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Common.Exceptions;

namespace FriendPeanut.Domain.Identity;

public class AuthSession : AggregateRoot
{
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = null!;
    public Guid? DeviceId { get; private set; }
    public string AccessChannel { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public DateTime? MfaVerifiedAt { get; private set; }
    public Guid SecurityStamp { get; private set; }

    private AuthSession() { }

    public AuthSession(Guid id, Guid userId, string tokenHash, string accessChannel, DateTime expiresAt) : base(id)
    {
        UserId = userId;
        TokenHash = Guard.AgainstNullOrWhiteSpace(tokenHash, nameof(tokenHash));
        AccessChannel = accessChannel == "LAN" || accessChannel == "VPN"
            ? accessChannel
            : throw new DomainException("Access channel must be LAN or VPN.");
        CreatedAt = DateTime.UtcNow;
        ExpiresAt = expiresAt;
        SecurityStamp = Guid.NewGuid();
    }

    public void MarkMfaVerified()
    {
        MfaVerifiedAt = DateTime.UtcNow;
    }

    public void Revoke()
    {
        RevokedAt = DateTime.UtcNow;
    }

    public bool IsExpired() => DateTime.UtcNow > ExpiresAt;
    public bool IsRevoked() => RevokedAt.HasValue;
    public bool IsActive() => !IsExpired() && !IsRevoked();
}
