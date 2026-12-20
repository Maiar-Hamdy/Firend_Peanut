using System.Net;
using System.Threading.RateLimiting;
using FriendPeanut.Application.Features.Auth;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;

namespace FriendPeanut.Api.RateLimiting;

/// <summary>
/// AUTH-01 login rate-limit partitioning (D3). Each remote client IP gets an
/// independent fixed-window partition so one source cannot exhaust the quota
/// for everyone. The key is the connection's remote IP only — forwarded
/// headers are never trusted (no trusted-proxy configuration exists in this
/// project). A missing remote IP falls into a single shared "unknown"
/// bucket, which stays safe. Permit/window values come from validated
/// deployment options (OPEN I-1).
/// </summary>
public static class LoginRateLimiterPolicy
{
    public static RateLimitPartition<string> GetPartition(HttpContext httpContext, AuthLoginOptions options) =>
        RateLimitPartition.GetFixedWindowLimiter(
            PartitionKeyFor(httpContext.Connection.RemoteIpAddress),
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = options.RateLimitPermitLimit,
                Window = options.RateLimitWindow,
                QueueLimit = 0,
            });

    public static string PartitionKeyFor(IPAddress? remoteIp) =>
        remoteIp?.ToString() ?? "unknown";
}
