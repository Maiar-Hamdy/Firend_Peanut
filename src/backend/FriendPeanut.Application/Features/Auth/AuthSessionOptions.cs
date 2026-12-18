namespace FriendPeanut.Application.Features.Auth;

/// <summary>
/// Typed AUTH-03 session configuration, bound from <c>Authentication:Session</c>.
/// DECISION_PENDING boundary (O-2): token/session lifetimes are S0-reviewed
/// operational policy with **no specified values** — hence no defaults;
/// <see cref="Validate"/> fails startup until deployment supplies them.
/// Owner: Emad (design), Yousef review.
/// </summary>
public sealed class AuthSessionOptions
{
    public const string SectionName = "Authentication:Session";

    public TimeSpan AccessTokenLifetime { get; init; }

    public TimeSpan RefreshTokenLifetime { get; init; }

    public void Validate()
    {
        var problems = new List<string>();
        if (AccessTokenLifetime <= TimeSpan.Zero)
        {
            problems.Add($"{SectionName}:AccessTokenLifetime must be a positive value supplied by deployment configuration.");
        }

        if (RefreshTokenLifetime <= TimeSpan.Zero)
        {
            problems.Add($"{SectionName}:RefreshTokenLifetime must be a positive value supplied by deployment configuration.");
        }

        if (problems.Count > 0)
        {
            throw new InvalidOperationException(
                "Invalid AUTH-03 session configuration. " + string.Join(" ", problems));
        }
    }
}

/// <summary>
/// Typed AUTH-06 enrollment configuration (<c>Authentication:Devices</c>).
/// Enrollment lifetime is likewise unspecified ("short-lived", API §3) —
/// deployment-supplied, startup-validated, no default.
/// </summary>
public sealed class AuthDeviceOptions
{
    public const string SectionName = "Authentication:Devices";

    public TimeSpan EnrollmentLifetime { get; init; }

    public void Validate()
    {
        if (EnrollmentLifetime <= TimeSpan.Zero)
        {
            throw new InvalidOperationException(
                $"Invalid AUTH-06 device configuration. {SectionName}:EnrollmentLifetime must be a positive value supplied by deployment configuration.");
        }
    }
}
