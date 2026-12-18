namespace FriendPeanut.Domain.Identity;

/// <summary>
/// One opaque refresh token in a session family (AUTH-03; DATA §3
/// <c>refresh_tokens</c>). Stored only as a hash. One-time rotation: a
/// successful refresh marks the presented token replaced; presenting a
/// replaced/revoked token is reuse and revokes the whole family.
/// </summary>
public sealed class RefreshToken
{
    private RefreshToken()
    {
    }

    public RefreshToken(
        Guid id,
        Guid sessionId,
        Guid tokenFamilyId,
        string tokenHash,
        DateTimeOffset createdAtUtc,
        DateTimeOffset expiresAtUtc)
    {
        Id = id;
        SessionId = sessionId;
        TokenFamilyId = tokenFamilyId;
        TokenHash = tokenHash;
        CreatedAtUtc = createdAtUtc;
        ExpiresAtUtc = expiresAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid SessionId { get; private set; }

    public Guid TokenFamilyId { get; private set; }

    public string TokenHash { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset ExpiresAtUtc { get; private set; }

    public DateTimeOffset? ReplacedAtUtc { get; private set; }

    public Guid? ReplacedById { get; private set; }

    public DateTimeOffset? RevokedAtUtc { get; private set; }

    public bool IsReuseCandidate => ReplacedAtUtc is not null || RevokedAtUtc is not null;

    public bool IsExpiredAt(DateTimeOffset nowUtc) => ExpiresAtUtc <= nowUtc;

    public void MarkReplaced(DateTimeOffset nowUtc, Guid replacedById)
    {
        ReplacedAtUtc = nowUtc;
        ReplacedById = replacedById;
    }

    public void Revoke(DateTimeOffset nowUtc) => RevokedAtUtc ??= nowUtc;
}
