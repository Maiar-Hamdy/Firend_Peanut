using FriendPeanut.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace FriendPeanut.Api.Controllers;

/// <summary>
/// Operational liveness and readiness probes (Backend Standards §14 & §15; PLT-05).
/// Returns HTTP 503 when dependencies are unavailable and never leaks raw
/// exception messages to callers.
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/v1/health")]
public sealed class HealthController(
    FriendPeanutDbContext dbContext,
    ILogger<HealthController> logger) : ControllerBase
{
    [HttpGet]
    public Task<IActionResult> Check(CancellationToken ct) => CheckReadiness(ct);

    [HttpGet("live")]
    [HttpGet("/healthz")]
    public IActionResult Live() => Ok(new
    {
        status = "healthy",
        timestamp = DateTimeOffset.UtcNow,
        version = "2.0.0"
    });

    [HttpGet("ready")]
    public async Task<IActionResult> CheckReadiness(CancellationToken ct)
    {
        try
        {
            var canConnect = await dbContext.Database.CanConnectAsync(ct);
            var payload = new
            {
                status = canConnect ? "healthy" : "unhealthy",
                timestamp = DateTimeOffset.UtcNow,
                database = canConnect ? "connected" : "disconnected",
                version = "2.0.0"
            };

            return canConnect
                ? Ok(payload)
                : StatusCode(StatusCodes.Status503ServiceUnavailable, payload);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Database readiness check failed.");
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new
            {
                status = "unhealthy",
                timestamp = DateTimeOffset.UtcNow,
                database = "unreachable",
                version = "2.0.0"
            });
        }
    }
}
