using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Identity;

public class MfaCredential : AggregateRoot
{
    public Guid UserId { get; private set; }
    public string SecretCiphertext { get; private set; } = null!;
    public string EncryptionKeyId { get; private set; } = null!;
    public bool IsConfirmed { get; private set; }
    public long? LastAcceptedTimeStep { get; private set; }
    public DateTime? ConfirmedAt { get; private set; }

    private MfaCredential() { }

    public MfaCredential(Guid id, Guid userId, string secretCiphertext, string encryptionKeyId) : base(id)
    {
        UserId = userId;
        SecretCiphertext = Guard.AgainstNullOrWhiteSpace(secretCiphertext, nameof(secretCiphertext));
        EncryptionKeyId = Guard.AgainstNullOrWhiteSpace(encryptionKeyId, nameof(encryptionKeyId));
        IsConfirmed = false;
    }

    public void Confirm()
    {
        IsConfirmed = true;
        ConfirmedAt = DateTime.UtcNow;
    }

    public void UpdateLastAcceptedTimeStep(long timeStep)
    {
        LastAcceptedTimeStep = timeStep;
    }
}
