using System.Security.Claims;
using FriendPeanut.Api.Auth;
using FriendPeanut.Api.Middleware;
using FriendPeanut.Application.Features.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace FriendPeanut.Api.Controllers;

/// <summary>
/// Server-owned Identity, session rotation, logout, and protected bootstrap endpoints
/// (AUTH-01, AUTH-03, PLT-03).
/// </summary>
[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(
    LoginHandler loginHandler,
    RefreshSessionHandler refreshSessionHandler,
    LogoutHandlers logoutHandlers,
    BootstrapHandler bootstrapHandler) : ControllerBase
{
    public sealed record RefreshRequest(string? RefreshToken, string? DeviceProof);

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Login) || string.IsNullOrEmpty(request.Password))
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid Request",
                detail: "Login and password are required.",
                type: "urn:friendpeanut:problem:validation-error");
        }

        var result = await loginHandler.LoginAsync(request, GetCorrelationId(), ct);
        return result.Outcome switch
        {
            LoginOutcome.Succeeded when result.Tokens is not null => Ok(result.Tokens),
            LoginOutcome.MfaChallengeRequired => StatusCode(StatusCodes.Status403Forbidden, new
            {
                outcome = "MfaChallengeRequired",
                code = "MFA_CHALLENGE_REQUIRED",
                detail = "Multi-factor authentication challenge is required (AUTH-02)."
            }),
            _ => Unauthorized(new
            {
                type = "urn:friendpeanut:problem:authentication-failed",
                title = "Authentication Failed",
                status = StatusCodes.Status401Unauthorized,
                detail = "Invalid credentials or account unavailable.",
                code = "AUTH_FAILED",
                traceId = HttpContext.TraceIdentifier
            })
        };
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request, CancellationToken ct)
    {
        var result = await refreshSessionHandler.RefreshAsync(
            new RefreshSessionHandler.Request(request?.RefreshToken, request?.DeviceProof),
            GetCorrelationId(),
            ct);

        if (result.Outcome == LoginOutcome.Succeeded && result.Tokens is not null)
        {
            return Ok(result.Tokens);
        }

        return Unauthorized(new
        {
            type = "urn:friendpeanut:problem:refresh-failed",
            title = "Session Refresh Failed",
            status = StatusCodes.Status401Unauthorized,
            detail = "The refresh token is invalid, expired, or has been revoked.",
            code = "REFRESH_FAILED",
            traceId = HttpContext.TraceIdentifier
        });
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        if (!TryGetCaller(out var userId, out var sessionId))
            return Unauthorized();

        await logoutHandlers.LogoutAsync(userId, sessionId, GetCorrelationId(), ct);
        return NoContent();
    }

    [HttpPost("logout-all")]
    [Authorize]
    public async Task<IActionResult> LogoutAll(CancellationToken ct)
    {
        if (!TryGetCaller(out var userId, out _))
            return Unauthorized();

        await logoutHandlers.LogoutAllAsync(userId, GetCorrelationId(), ct);
        return NoContent();
    }

    [HttpGet("me/bootstrap")]
    [HttpGet("/api/v1/me/bootstrap")]
    [Authorize]
    public async Task<IActionResult> GetBootstrap(CancellationToken ct)
    {
        if (!TryGetCaller(out var userId, out var sessionId))
            return Unauthorized();

        var response = await bootstrapHandler.GetAsync(userId, sessionId, ct);
        return response is null ? Unauthorized() : Ok(response);
    }

    private bool TryGetCaller(out Guid userId, out Guid sessionId)
    {
        userId = Guid.Empty;
        sessionId = Guid.Empty;

        var uidRaw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var sidRaw = User.FindFirstValue(AccessTokenAuthenticationMiddleware.SessionIdClaim);
        return Guid.TryParse(uidRaw, out userId) && userId != Guid.Empty &&
               Guid.TryParse(sidRaw, out sessionId) && sessionId != Guid.Empty;
    }

    private string GetCorrelationId() =>
        HttpContext.Items.TryGetValue(CorrelationIdMiddleware.ItemKey, out var value)
            ? value?.ToString() ?? HttpContext.TraceIdentifier
            : HttpContext.TraceIdentifier;
}
