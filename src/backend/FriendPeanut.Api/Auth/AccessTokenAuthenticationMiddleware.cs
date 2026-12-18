using System.Security.Claims;
using FriendPeanut.Application.Features.Auth;
using Microsoft.AspNetCore.Http;

namespace FriendPeanut.Api.Auth;

/// <summary>
/// Validates an opaque bearer access token against current server state
/// (AUTH-03) and populates <c>HttpContext.User</c> on success. Missing or
/// invalid tokens simply leave the request unauthenticated — protected
/// endpoints then answer with the generic 401. The public login endpoint is
/// unaffected. Forwarded headers are never consulted for identity.
/// </summary>
public sealed class AccessTokenAuthenticationMiddleware(RequestDelegate next)
{
    public const string SessionIdItemKey = "SessionId";
    public const string SessionIdClaim = "session_id";
    public const string DeviceIdClaim = "device_id";

    public async Task InvokeAsync(HttpContext httpContext)
    {
        var header = httpContext.Request.Headers.Authorization.ToString();
        var token = header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? header["Bearer ".Length..].Trim()
            // WebSocket upgrades cannot set headers; SignalR clients pass the
            // token as the access_token query string (hub paths only).
            : httpContext.Request.Path.StartsWithSegments("/hubs")
                ? httpContext.Request.Query["access_token"].ToString()
                : null;
        if (!string.IsNullOrWhiteSpace(token))
        {
            var validator = httpContext.RequestServices.GetRequiredService<AccessTokenValidator>();
            var session = await validator.ValidateAsync(token, httpContext.RequestAborted);
            if (session is not null)
            {
                var claims = new List<Claim>
                {
                    new(ClaimTypes.NameIdentifier, session.UserId.ToString()),
                    new(SessionIdClaim, session.SessionId.ToString()),
                };
                if (session.DeviceId is { } deviceId)
                {
                    claims.Add(new Claim(DeviceIdClaim, deviceId.ToString()));
                }

                httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "FriendPeanutOpaque"));
                httpContext.Items[SessionIdItemKey] = session.SessionId;
            }
        }

        // Hub paths are never anonymous: negotiate/connect without a valid
        // principal is rejected here (the hub also aborts as defense in depth).
        if (httpContext.Request.Path.StartsWithSegments("/hubs") &&
            httpContext.User.Identity?.IsAuthenticated != true)
        {
            httpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        await next(httpContext);
    }
}
