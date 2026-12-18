namespace FriendPeanut.Domain.Identity;

/// <summary>
/// Identity account aggregate (AUTH-01 subset of DATA §3 <c>users</c>).
/// Account active status, MFA state, lockout state, device approval, session
/// state and remote eligibility are separate states (BACKEND §5); this type
/// carries only the AUTH-01-relevant ones. Lockout thresholds are supplied by
/// the caller from configuration — they are never hardcoded here.
/// </summary>
public sealed class User
{
    private User()
    {
    }

    public User(
        Guid id,
        string normalizedLogin,
        string passwordHash,
        bool isActive = true,
        bool mfaEnabled = false,
        AccessProfile accessProfile = AccessProfile.BusinessUser,
        string? displayName = null,
        bool remoteEligible = false)
    {
        if (string.IsNullOrWhiteSpace(normalizedLogin))
        {
            throw new ArgumentException("Normalized login is required.", nameof(normalizedLogin));
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new ArgumentException("Password hash is required.", nameof(passwordHash));
        }

        Id = id;
        NormalizedLogin = normalizedLogin;
        PasswordHash = passwordHash;
        IsActive = isActive;
        MfaEnabled = mfaEnabled;
        AccessProfile = accessProfile;
        DisplayName = displayName;
        RemoteEligible = remoteEligible;
        SecurityVersion = 1;
    }

    public Guid Id { get; private set; }

    public string NormalizedLogin { get; private set; } = string.Empty;

    /// <summary>Hashed credential material only; plaintext is never stored.</summary>
    public string PasswordHash { get; private set; } = string.Empty;

    public bool IsActive { get; private set; }

    public bool MfaEnabled { get; private set; }

    public AccessProfile AccessProfile { get; private set; }

    public string? DisplayName { get; private set; }

    /// <summary>
    /// AUTH-07 eligibility flag: remote use is allowed only for individually
    /// designated people (plus approved device + VPN evidence, evaluated
    /// separately). Default <c>false</c> — nobody is remote-eligible implicitly.
    /// </summary>
    public bool RemoteEligible { get; private set; }

    public int AccessFailedCount { get; private set; }

    public DateTimeOffset? LockoutEndUtc { get; private set; }

    /// <summary>Authorization/security version (DATA §3); bumped when security-relevant state changes.</summary>
    public long SecurityVersion { get; private set; }

    /// <summary>
    /// Optimistic-concurrency token (DATA §1: <c>version bigint</c>).
    /// Manually incremented by every security-state mutation below (a plain
    /// PostgreSQL bigint has no database-side generation; EF enforces the
    /// original value in each UPDATE's WHERE clause).
    /// </summary>
    public long Version { get; private set; }

    public bool IsLockedOutAt(DateTimeOffset nowUtc) =>
        LockoutEndUtc is { } lockoutEndUtc && lockoutEndUtc > nowUtc;

    /// <returns><c>true</c> when this failure triggered a lockout.</returns>
    public bool RegisterFailedAccess(DateTimeOffset nowUtc, int maxFailedAttempts, TimeSpan lockoutDuration)
    {
        if (maxFailedAttempts <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxFailedAttempts));
        }

        if (lockoutDuration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(lockoutDuration));
        }

        AccessFailedCount++;
        Version++;
        if (AccessFailedCount < maxFailedAttempts)
        {
            return false;
        }

        LockoutEndUtc = nowUtc + lockoutDuration;
        AccessFailedCount = 0;
        SecurityVersion++;
        return true;
    }

    public void RegisterSuccessfulAccess()
    {
        AccessFailedCount = 0;
        LockoutEndUtc = null;
        Version++;
    }

    public void SetMfaEnabled(bool enabled)
    {
        MfaEnabled = enabled;
        SecurityVersion++;
        Version++;
    }

    /// <summary>Activation change bumps the security version, invalidating existing sessions (AUTH-03 validation).</summary>
    public void SetActive(bool isActive)
    {
        IsActive = isActive;
        SecurityVersion++;
        Version++;
    }

    public void SetRemoteEligible(bool remoteEligible)
    {
        RemoteEligible = remoteEligible;
        Version++;
    }

    public void SetAccessProfile(AccessProfile accessProfile)
    {
        AccessProfile = accessProfile;
        SecurityVersion++;
        Version++;
    }
}
