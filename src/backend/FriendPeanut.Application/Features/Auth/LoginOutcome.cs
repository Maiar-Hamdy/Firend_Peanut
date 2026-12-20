namespace FriendPeanut.Application.Features.Auth;

/// <summary>
/// Result of an AUTH-01 credential check. Deliberately carries no token or
/// session: session/token issuance is AUTH-03 and MFA challenge creation is
/// AUTH-02 — neither is implemented by AUTH-01, and a failed or incomplete
/// authentication must never issue either.
/// </summary>
public enum LoginOutcome
{
    /// <summary>Credentials, account status, lockout and device gate passed. No session/token is issued by AUTH-01.</summary>
    Succeeded,

    /// <summary>
    /// Credentials passed but the account has MFA enrolled. The challenge
    /// step is AUTH-02; AUTH-01 stops here without issuing a session.
    /// </summary>
    MfaChallengeRequired,

    /// <summary>
    /// Generic failure: unknown account, wrong password, disabled account,
    /// active lockout, or invalid device proof are indistinguishable to the
    /// caller (AT-AUTH-01 generic-response requirement).
    /// </summary>
    Failed,
}
