namespace FriendPeanut.Domain.Identity;

/// <summary>
/// One login session family (AUTH-03; DATA §3 <c>sessions</c>). Only hashes
/// of tokens are ever stored. The access token is opaque and short-lived;
/// validation additionally requires the user's current security version to
/// match <see cref="SecurityVersionAtIssue"/> so deactivation, password
/// reset, and profile changes take effect immediately (BACKEND §5).
/// </summary>
public sealed class UserSession
{
    private UserSession()
    {
    }

    public UserSession(
        Guid id,
        Guid userId,
        Guid tokenFamilyId,
        string accessTokenHash,
        DateTimeOffset accessExpiresAtUtc,
        DateTimeOffset refreshExpiresAtUtc,
        long securityVersionAtIssue,
        DateTimeOffset createdAtUtc,
        Guid? deviceId = null)
    {
        Id = id;
        UserId = userId;
        TokenFamilyId = tokenFamilyId;
        AccessTokenHash = accessTokenHash;
        AccessExpiresAtUtc = accessExpiresAtUtc;
        RefreshExpiresAtUtc = refreshExpiresAtUtc;
        SecurityVersionAtIssue = securityVersionAtIssue;
        CreatedAtUtc = createdAtUtc;
        DeviceId = deviceId;
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    /// <summary>Set when a validated device proof identified the device (AUTH-06); null until then.</summary>
    public Guid? DeviceId { get; private set; }

    public Guid TokenFamilyId { get; private set; }

    public string AccessTokenHash { get; private set; } = string.Empty;

    public DateTimeOffset AccessExpiresAtUtc { get; private set; }

    public DateTimeOffset RefreshExpiresAtUtc { get; private set; }

    public long SecurityVersionAtIssue { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset? RevokedAtUtc { get; private set; }

    public bool IsRevoked => RevokedAtUtc is not null;

    public bool IsAccessExpiredAt(DateTimeOffset nowUtc) => AccessExpiresAtUtc <= nowUtc;

    /// <summary>Rotation replaces the access token and slides both expiries within the same family.</summary>
    public void ReplaceAccessToken(string newAccessTokenHash, DateTimeOffset newAccessExpiresAtUtc, DateTimeOffset newRefreshExpiresAtUtc)
    {
        AccessTokenHash = newAccessTokenHash;
        AccessExpiresAtUtc = newAccessExpiresAtUtc;
        RefreshExpiresAtUtc = newRefreshExpiresAtUtc;
    }

    public void Revoke(DateTimeOffset nowUtc) => RevokedAtUtc ??= nowUtc;
}
