namespace FriendPeanut.Application.Features.Auth;

/// <summary>
/// Typed AUTH-01 security configuration, bound from the
/// <c>Authentication:Login</c> section.
///
/// DECISION_PENDING boundary (IDENTITY_PROTOCOL I-1): the specifications
/// require rate limits and lockout but fix **no numeric values**. This type
/// therefore has no defaults — <see cref="Validate"/> fails startup until a
/// deployment supplies values, rather than running on invented or insecure
/// temporary numbers. Owner: Emad (S0 configuration), Yousef security review.
/// </summary>
public sealed class AuthLoginOptions
{
    public const string SectionName = "Authentication:Login";

    /// <summary>Consecutive failed credential checks that trigger a lockout.</summary>
    public int MaxFailedAccessAttempts { get; init; }

    /// <summary>How long an account stays locked out once triggered.</summary>
    public TimeSpan LockoutDuration { get; init; }

    /// <summary>Rate-limiter permit limit for the login endpoint within <see cref="RateLimitWindow"/>.</summary>
    public int RateLimitPermitLimit { get; init; }

    /// <summary>Rate-limiter fixed window for the login endpoint.</summary>
    public TimeSpan RateLimitWindow { get; init; }

    public void Validate()
    {
        var problems = new List<string>();
        if (MaxFailedAccessAttempts <= 0)
        {
            problems.Add($"{SectionName}:MaxFailedAccessAttempts must be a positive value supplied by deployment configuration.");
        }

        if (LockoutDuration <= TimeSpan.Zero)
        {
            problems.Add($"{SectionName}:LockoutDuration must be a positive value supplied by deployment configuration.");
        }

        if (RateLimitPermitLimit <= 0)
        {
            problems.Add($"{SectionName}:RateLimitPermitLimit must be a positive value supplied by deployment configuration.");
        }

        if (RateLimitWindow <= TimeSpan.Zero)
        {
            problems.Add($"{SectionName}:RateLimitWindow must be a positive value supplied by deployment configuration.");
        }

        if (problems.Count > 0)
        {
            throw new InvalidOperationException(
                "Invalid AUTH-01 login configuration. " + string.Join(" ", problems));
        }
    }
}
