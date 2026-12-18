namespace FriendPeanut.Domain.Identity;

/// <summary>
/// Device certificate fingerprint record (AUTH-06; DATA §3
/// <c>device_certificates</c>): public fingerprint + expiry only — private
/// key material never exists server-side.
/// </summary>
public sealed class DeviceCertificate
{
    private DeviceCertificate()
    {
    }

    public DeviceCertificate(Guid id, Guid deviceId, string publicFingerprint, DateTimeOffset expiresAtUtc, DateTimeOffset createdAtUtc)
    {
        Id = id;
        DeviceId = deviceId;
        PublicFingerprint = publicFingerprint;
        ExpiresAtUtc = expiresAtUtc;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid DeviceId { get; private set; }

    public string PublicFingerprint { get; private set; } = string.Empty;

    public DateTimeOffset ExpiresAtUtc { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset? RevokedAtUtc { get; private set; }

    public bool IsUsableAt(DateTimeOffset nowUtc) => RevokedAtUtc is null && ExpiresAtUtc > nowUtc;

    public void Revoke(DateTimeOffset nowUtc) => RevokedAtUtc ??= nowUtc;
}
