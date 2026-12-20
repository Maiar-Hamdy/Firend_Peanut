using FriendPeanut.Infrastructure.Repositories;
using FriendPeanut.Domain.Abstractions;
using System.Net;
using System.Net.Http.Json;
using FriendPeanut.Application.Features.Auth;
using FriendPeanut.Application.Ports.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FriendPeanut.PostgreSql.IntegrationTests;

/// <summary>
/// HTTP-level AUTH-01 tests against the real Api + real PostgreSQL
/// (runtime role). The only substituted service is the AUTH-06 device-proof
/// gate (still fail-closed in production; substituted here because AUTH-06
/// is unimplemented â€” see AI_WORK_STATE.md).
/// </summary>
public class LoginHttpTests
{
    private sealed class Factory(string connectionString, int ratePermitLimit = 100)
        : WebApplicationFactory<Program>
    {
        // Minimal-hosting CreateBuilder does not pick up ConfigureAppConfiguration
        // callbacks from the test host in this setup; environment variables are
        // read reliably by CreateBuilder, so set them before the host is built.
        // (xUnit runs tests within this class sequentially.)
        public new HttpClient CreateClient()
        {
            Environment.SetEnvironmentVariable("ConnectionStrings__PostgreSQL", connectionString);
            Environment.SetEnvironmentVariable("Authentication__Login__MaxFailedAccessAttempts", "5");
            Environment.SetEnvironmentVariable("Authentication__Login__LockoutDuration", "00:15:00");
            Environment.SetEnvironmentVariable("Authentication__Login__RateLimitPermitLimit", ratePermitLimit.ToString());
            Environment.SetEnvironmentVariable("Authentication__Login__RateLimitWindow", "00:01:00");
            Environment.SetEnvironmentVariable("Authentication__Session__AccessTokenLifetime", "00:15:00");
            Environment.SetEnvironmentVariable("Authentication__Session__RefreshTokenLifetime", "7.00:00:00");
            Environment.SetEnvironmentVariable("Authentication__Devices__EnrollmentLifetime", "1.00:00:00");
            Environment.SetEnvironmentVariable("Realtime__Outbox__PollingInterval", "00:00:01");
            Environment.SetEnvironmentVariable("Realtime__Outbox__BatchSize", "10");
            Environment.SetEnvironmentVariable("Realtime__Outbox__LeaseDuration", "00:01:00");
            Environment.SetEnvironmentVariable("Realtime__Outbox__MaxAttempts", "5");
            Environment.SetEnvironmentVariable("Support__Telemetry__MaxBatchEvents", "100");
            Environment.SetEnvironmentVariable("Support__Telemetry__MaxBundleEvents", "100");
            return base.CreateClient();
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Production");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IDeviceProofValidator>();
                services.AddSingleton<IDeviceProofValidator, AcceptAllDeviceProofValidator>();
            });
        }
    }

    private static async Task<HttpResponseMessage> PostLogin(HttpClient client, string login, string password)
    {
        using var content = JsonContent.Create(new { login, password, deviceProof = "test-proof" });
        return await client.PostAsync("/api/v1/auth/login", content);
    }

    [Fact]
    public async Task Wrong_password_and_unknown_account_return_identical_generic_401()
    {
        var (userId, login) = await TestDb.SeedUserAsync("correct-password");
        try
        {
            await using var factory = new Factory(TestDb.AppConnection);
            var client = factory.CreateClient();

            var wrong = await PostLogin(client, login, "wrong-password");
            var unknown = await PostLogin(client, "ghost-" + Guid.NewGuid() + "@example.com", "correct-password");

            Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);

            var wrongBody = await wrong.Content.ReadAsStringAsync();
            var unknownBody = await unknown.Content.ReadAsStringAsync();
            Assert.Contains("AUTHENTICATION_FAILED", wrongBody);
            Assert.Contains("AUTHENTICATION_FAILED", unknownBody);
            Assert.DoesNotContain("does not exist", wrongBody + unknownBody);
            Assert.DoesNotContain("disabled", wrongBody + unknownBody);
        }
        finally
        {
            await TestDb.CleanupAsync(userId);
        }
    }

    [Fact]
    public async Task Disabled_account_returns_same_generic_401()
    {
        var (userId, login) = await TestDb.SeedUserAsync("correct-password", isActive: false);
        try
        {
            await using var factory = new Factory(TestDb.AppConnection);
            var client = factory.CreateClient();

            var response = await PostLogin(client, login, "correct-password");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Contains("AUTHENTICATION_FAILED", await response.Content.ReadAsStringAsync());
        }
        finally
        {
            await TestDb.CleanupAsync(userId);
        }
    }

    [Fact]
    public async Task Correct_credentials_return_200_tokens_and_persist_hashed_session_and_success_audit()
    {
        var (userId, login) = await TestDb.SeedUserAsync("correct-password");
        try
        {
            await using var factory = new Factory(TestDb.AppConnection);
            var client = factory.CreateClient();

            var response = await PostLogin(client, login, "correct-password");
            var body = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            using var json = System.Text.Json.JsonDocument.Parse(body);
            var accessToken = json.RootElement.GetProperty("accessToken").GetString();
            var refreshToken = json.RootElement.GetProperty("refreshToken").GetString();
            Assert.False(string.IsNullOrWhiteSpace(accessToken));
            Assert.False(string.IsNullOrWhiteSpace(refreshToken));

            // Only SHA-256 hashes are persisted, never the plaintext tokens.
            await using var migrator = TestDb.CreateMigratorContext();
            var session = await migrator.Sessions.SingleAsync(s => s.UserId == userId);
            var generator = new Infrastructure.Identity.AuthTokenGenerator();
            Assert.Equal(generator.HashToken(accessToken!), session.AccessTokenHash);
            Assert.NotEqual(accessToken, session.AccessTokenHash);
            var storedRefreshHash = await migrator.RefreshTokens
                .Where(t => t.SessionId == session.Id)
                .Select(t => t.TokenHash)
                .SingleAsync();
            Assert.Equal(generator.HashToken(refreshToken!), storedRefreshHash);

            Assert.Equal(1, await TestDb.AuditCountAsync(userId, action: LoginHandler.ActionSucceeded));
        }
        finally
        {
            await TestDb.CleanupAsync(userId);
        }
    }

    [Fact]
    public async Task Empty_password_and_overlong_login_return_400()
    {
        await using var factory = new Factory(TestDb.AppConnection);
        var client = factory.CreateClient();

        var emptyPassword = await PostLogin(client, "someone@example.com", "");
        Assert.Equal(HttpStatusCode.BadRequest, emptyPassword.StatusCode);
        Assert.Contains("VALIDATION_FAILED", await emptyPassword.Content.ReadAsStringAsync());

        var overlong = await PostLogin(client, new string('a', 300), "correct-password");
        Assert.Equal(HttpStatusCode.BadRequest, overlong.StatusCode);
        Assert.Contains("VALIDATION_FAILED", await overlong.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Excessive_requests_are_rate_limited_with_429()
    {
        await using var factory = new Factory(TestDb.AppConnection, ratePermitLimit: 2);
        var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized,
            (await PostLogin(client, "nobody@example.com", "wrong-password")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await PostLogin(client, "nobody@example.com", "wrong-password")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests,
            (await PostLogin(client, "nobody@example.com", "wrong-password")).StatusCode);
    }

    [Fact]
    public async Task Database_failure_returns_generic_500_without_internals()
    {
        await using var factory = new Factory(TestDb.BadDatabaseConnection);
        var client = factory.CreateClient();

        var response = await PostLogin(client, "someone@example.com", "correct-password");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains("INTERNAL_ERROR", body);
        Assert.DoesNotContain("Npgsql", body);
        Assert.DoesNotContain("friendpeanut_missing_it", body);
        Assert.DoesNotContain("Host=", body);
    }
}
