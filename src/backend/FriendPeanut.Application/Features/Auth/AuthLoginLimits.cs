namespace FriendPeanut.Application.Features.Auth;

/// <summary>
/// Login input bounds. <see cref="MaxNormalizedLoginLength"/> mirrors the
/// persistence constraints exactly: <c>users.normalized_login varchar(256)</c>
/// (unique) and <c>audit_events.target varchar(256)</c> (DATA §3; EF
/// configurations in Infrastructure). The API rejects overlong logins with
/// 400 before invoking the handler; the handler additionally truncates the
/// audit target defensively so no code path can overflow the column.
/// </summary>
public static class AuthLoginLimits
{
    public const int MaxNormalizedLoginLength = 256;
}
