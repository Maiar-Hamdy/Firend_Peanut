using System.Net;
using FriendPeanut.Api.ProblemDetails;
using FriendPeanut.Api.RateLimiting;
using FriendPeanut.Application.Features.Auth;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace FriendPeanut.Application.Tests;

/// <summary>
/// HTTP-level tests for audit fixes D3 (rate-limiter partitioning) and D5
/// (safe exception handling), using a bare TestServer host. The X-Test-Client-Ip
/// header is a test-only harness device that sets Connection.RemoteIpAddress
/// directly; production code never reads that header (no forwarded-header trust).
/// </summary>
public class ApiSecurityTests
{
    private static AuthLoginOptions TestOptions() => new()
    {
        MaxFailedAccessAttempts = 3,
        LockoutDuration = TimeSpan.FromMinutes(15),
        RateLimitPermitLimit = 2,
        RateLimitWindow = TimeSpan.FromMinutes(1),
    };

    [Fact]
    public async Task Rate_limiter_partitions_by_client_ip_and_returns_429()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions());
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            var loginOptions = TestOptions();
            options.AddPolicy("auth-login", httpContext => LoginRateLimiterPolicy.GetPartition(httpContext, loginOptions));
        });

        await using var app = builder.Build();
        app.Use(async (context, next) =>
        {
            if (context.Request.Headers.TryGetValue("X-Test-Client-Ip", out var header))
            {
                context.Connection.RemoteIpAddress =
                    header.ToString() == "none"
                        ? null
                        : IPAddress.Parse(header.ToString());
            }

            await next();
        });
        app.UseRateLimiter();
        app.MapGet("/ping", () => Results.Ok("ok")).RequireRateLimiting("auth-login");
        await app.StartAsync();

        var client = app.GetTestServer().CreateClient();

        async Task<HttpStatusCode> Get(string clientIp)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/ping");
            request.Headers.Add("X-Test-Client-Ip", clientIp);
            return (await client.SendAsync(request)).StatusCode;
        }

        // Client A: two permits, third is rejected.
        Assert.Equal(HttpStatusCode.OK, await Get("10.0.0.1"));
        Assert.Equal(HttpStatusCode.OK, await Get("10.0.0.1"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await Get("10.0.0.1"));

        // Client B has an independent partition.
        Assert.Equal(HttpStatusCode.OK, await Get("10.0.0.2"));

        // Missing remote IP falls into the shared "unknown" bucket safely.
        Assert.Equal(HttpStatusCode.OK, await Get("none"));
        Assert.Equal(HttpStatusCode.OK, await Get("none"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await Get("none"));

        await app.StopAsync();
    }

    [Fact]
    public async Task Unhandled_exception_returns_generic_problem_details_without_internals()
    {
        var builder = WebApplication.CreateBuilder(
            new WebApplicationOptions { EnvironmentName = Environments.Production });
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();

        await using var app = builder.Build();
        app.UseSafeExceptionHandling();
        app.MapGet("/throw", () =>
        {
            throw new InvalidOperationException("sensitive-internal-detail-xyz");
        });
        app.MapGet("/ok", () => Results.Ok("ok"));
        await app.StartAsync();

        var client = app.GetTestServer().CreateClient();

        var response = await client.GetAsync("/throw");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains("INTERNAL_ERROR", body);
        Assert.Contains("Internal server error", body);
        Assert.DoesNotContain("sensitive-internal-detail-xyz", body);
        Assert.DoesNotContain("InvalidOperationException", body);

        // Expected pipeline behavior is unaffected.
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/ok")).StatusCode);

        await app.StopAsync();
    }
}
