using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Api.Common;
using FriendPeanut.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Api.Controllers;

/// <summary>
/// Health check endpoint for monitoring and load balancers.
/// </summary>
[ApiController]
[Route("api/v1/health")]
public class HealthController : ControllerBase
{
    private readonly FriendPeanutDbContext _dbContext;

    public HealthController(FriendPeanutDbContext dbContext) => _dbContext = dbContext;

    [HttpGet]
    public async Task<IActionResult> Check(CancellationToken ct)
    {
        try
        {
            var canConnect = await _dbContext.Database.CanConnectAsync(ct);
            var response = new
            {
                status = canConnect ? "healthy" : "degraded",
                timestamp = DateTime.UtcNow,
                database = canConnect ? "connected" : "disconnected",
                environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production",
                version = "2.0.0"
            };
            return Ok(response);
        }
        catch (Exception ex)
        {
            return Ok(new { status = "unhealthy", timestamp = DateTime.UtcNow, error = ex.Message });
        }
    }
}
