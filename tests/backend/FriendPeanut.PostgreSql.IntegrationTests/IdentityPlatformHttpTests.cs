using FriendPeanut.Infrastructure.Repositories;
using FriendPeanut.Domain.Abstractions;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FriendPeanut.PostgreSql.IntegrationTests;

/// <summary>
/// AUTH-03..08 HTTP integration tests against real PostgreSQL + the real Api.
/// Only the AUTH-06 device-proof gate is substituted (fail-closed in
/// production; mechanism OPEN I-4). AUTH-02 (MFA) is not implemented and no
/// test here claims it.
/// </summary>
public class IdentityPlatformHttpTests
{
    private sealed class Factory : WebApplicationFactory<Program>
    {
        public new HttpClient CreateClient()
        {
            Environment.SetEnvironmentVariable("ConnectionStrings__PostgreSQL", TestDb.AppConnection);
            Environment.SetEnvironmentVariable("Authentication__Login__MaxFailedAccessAttempts", "5");
            Environment.SetEnvironmentVariable("Authentication__Login__LockoutDuration", "00:15:00");
            Environment.SetEnvironmentVariable("Authentication__Login__RateLimitPermitLimit", "100");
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

    private static async Task<(string AccessToken, string RefreshToken)> LoginAsync(
        HttpClient client, string login, string password)
    {
        using var content = JsonContent.Create(new { login, password, deviceProof = "test-proof" });
        var response = await client.PostAsync("/api/v1/auth/login", content);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return (
            json.RootElement.GetProperty("accessToken").GetString()!,
            json.RootElement.GetProperty("refreshToken").GetString()!);
    }

    private static HttpRequestMessage Authed(HttpMethod method, string url, string accessToken, object? body = null)
    {
        var request = new HttpRequestMessage(method, url)
        {
            Headers = { Authorization = new AuthenticationHeaderValue("Bearer", accessToken) },
        };
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return request;
    }

    [Fact]
    public async Task Login_bootstrap_refresh_rotation_and_reuse_family_revocation()
    {
        var (userId, login) = await TestDb.SeedUserAsync("correct-password");
        var warehouseId = Guid.NewGuid();
        try
        {
            await TestDb.AddGrantAsync(userId, ResourceDimension.Warehouse, warehouseId, PermissionCatalog.StockView);

            await using var factory = new Factory();
            var client = factory.CreateClient();

            // Unauthenticated bootstrap is rejected.
            Assert.Equal(HttpStatusCode.Unauthorized,
                (await client.GetAsync("/api/v1/me/bootstrap")).StatusCode);

            var tokens = await LoginAsync(client, login, "correct-password");

            var bootstrap = await client.SendAsync(Authed(HttpMethod.Get, "/api/v1/me/bootstrap", tokens.AccessToken));
            Assert.Equal(HttpStatusCode.OK, bootstrap.StatusCode);
            var bootstrapBody = await bootstrap.Content.ReadAsStringAsync();
            Assert.Contains(warehouseId.ToString(), bootstrapBody);
            Assert.Contains("BusinessUser", bootstrapBody);
            Assert.Contains(PermissionCatalog.StockView, bootstrapBody);

            // Rotate: new pair issued.
            var refresh = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/auth/refresh", tokens.AccessToken,
                new { refreshToken = tokens.RefreshToken, deviceProof = "test-proof" }));
            Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
            using var refreshJson = System.Text.Json.JsonDocument.Parse(await refresh.Content.ReadAsStringAsync());
            var newAccess = refreshJson.RootElement.GetProperty("accessToken").GetString()!;
            var newRefresh = refreshJson.RootElement.GetProperty("refreshToken").GetString()!;
            Assert.NotEqual(tokens.RefreshToken, newRefresh);

            // Reuse of the rotated-out token revokes the whole family.
            var reuse = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/auth/refresh", tokens.AccessToken,
                new { refreshToken = tokens.RefreshToken, deviceProof = "test-proof" }));
            Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);

            var afterReuse = await client.SendAsync(Authed(HttpMethod.Get, "/api/v1/me/bootstrap", newAccess));
            Assert.Equal(HttpStatusCode.Unauthorized, afterReuse.StatusCode);
        }
        finally
        {
            await TestDb.CleanupAsync(userId);
        }
    }

    [Fact]
    public async Task Logout_revokes_access_token()
    {
        var (userId, login) = await TestDb.SeedUserAsync("correct-password");
        try
        {
            await using var factory = new Factory();
            var client = factory.CreateClient();
            var tokens = await LoginAsync(client, login, "correct-password");

            var logout = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/auth/logout", tokens.AccessToken));
            Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

            var bootstrap = await client.SendAsync(Authed(HttpMethod.Get, "/api/v1/me/bootstrap", tokens.AccessToken));
            Assert.Equal(HttpStatusCode.Unauthorized, bootstrap.StatusCode);
        }
        finally
        {
            await TestDb.CleanupAsync(userId);
        }
    }

    [Fact]
    public async Task Deactivation_invalidates_existing_access_token()
    {
        var (userId, login) = await TestDb.SeedUserAsync("correct-password");
        try
        {
            await using var factory = new Factory();
            var client = factory.CreateClient();
            var tokens = await LoginAsync(client, login, "correct-password");
            Assert.Equal(HttpStatusCode.OK,
                (await client.SendAsync(Authed(HttpMethod.Get, "/api/v1/me/bootstrap", tokens.AccessToken))).StatusCode);

            await using (var migrator = TestDb.CreateMigratorContext())
            {
                var user = await migrator.Users.SingleAsync(u => u.Id == userId);
                user.SetActive(false);
                await migrator.SaveChangesAsync();
            }

            var after = await client.SendAsync(Authed(HttpMethod.Get, "/api/v1/me/bootstrap", tokens.AccessToken));
            Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
        }
        finally
        {
            await TestDb.CleanupAsync(userId);
        }
    }

    [Fact]
    public async Task Admin_creates_user_grants_scope_and_last_owner_is_protected()
    {
        var (adminId, adminLogin) = await TestDb.SeedUserAsync(
            "admin-password", profile: AccessProfile.BusinessAdmin, assignProfileRole: true);
        Guid? createdUserId = null;
        try
        {
            await using var factory = new Factory();
            var client = factory.CreateClient();
            var adminTokens = await LoginAsync(client, adminLogin, "admin-password");
            var warehouseId = Guid.NewGuid();

            var newLogin = "created-" + Guid.NewGuid() + "@example.com";
            var create = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/admin/users", adminTokens.AccessToken, new
            {
                login = newLogin,
                password = "created-password",
                displayName = "Created User",
                accessProfile = (int)AccessProfile.BusinessUser,
                remoteEligible = false,
            }));
            Assert.Equal(HttpStatusCode.OK, create.StatusCode);
            using var createJson = System.Text.Json.JsonDocument.Parse(await create.Content.ReadAsStringAsync());
            createdUserId = createJson.RootElement.GetProperty("userId").GetGuid();

            // Duplicate login conflicts.
            var duplicate = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/admin/users", adminTokens.AccessToken, new
            {
                login = newLogin,
                password = "created-password",
                displayName = "Dup",
                accessProfile = (int)AccessProfile.BusinessUser,
                remoteEligible = false,
            }));
            Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

            // Grant a warehouse scope; the new user's bootstrap reflects it.
            var grant = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/admin/grants", adminTokens.AccessToken, new
            {
                userId = createdUserId.Value,
                roleId = (Guid?)null,
                dimension = "Warehouse",
                resourceId = warehouseId,
                permissionName = PermissionCatalog.StockView,
            }));
            Assert.Equal(HttpStatusCode.NoContent, grant.StatusCode);

            var userTokens = await LoginAsync(client, newLogin, "created-password");
            var bootstrap = await client.SendAsync(Authed(HttpMethod.Get, "/api/v1/me/bootstrap", userTokens.AccessToken));
            Assert.Equal(HttpStatusCode.OK, bootstrap.StatusCode);
            Assert.Contains(warehouseId.ToString(), await bootstrap.Content.ReadAsStringAsync());
            Assert.Contains("\"accessProfiles\":[\"BusinessUser\"]", await bootstrap.Content.ReadAsStringAsync());

            // Non-admin cannot administer.
            var forbidden = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/admin/users", userTokens.AccessToken, new
            {
                login = "evil-" + Guid.NewGuid() + "@example.com",
                password = "created-password",
                displayName = "Evil",
                accessProfile = (int)AccessProfile.BusinessUser,
                remoteEligible = false,
            }));
            Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

            // Sole BusinessAdmin cannot deactivate themselves.
            var deactivateSelf = await client.SendAsync(Authed(
                HttpMethod.Patch, $"/api/v1/admin/users/{adminId}", adminTokens.AccessToken, new { isActive = false }));
            Assert.Equal(HttpStatusCode.Conflict, deactivateSelf.StatusCode);
            Assert.Contains("LAST_OWNER_PROTECTED", await deactivateSelf.Content.ReadAsStringAsync());
        }
        finally
        {
            if (createdUserId is { } id)
            {
                await TestDb.CleanupAsync(id);
            }

            await TestDb.CleanupAsync(adminId);
        }
    }

    [Fact]
    public async Task Device_enrollment_lifecycle_request_approve_revoke()
    {
        var (userId, login) = await TestDb.SeedUserAsync("correct-password");
        var (supportId, supportLogin) = await TestDb.SeedUserAsync(
            "support-password", profile: AccessProfile.TechnicalSupport, assignProfileRole: true);
        try
        {
            await using var factory = new Factory();
            var client = factory.CreateClient();

            // Unauthenticated enrollment is rejected.
            var unauthenticated = await client.PostAsync("/api/v1/device-enrollments",
                JsonContent.Create(new { publicFingerprint = "fp-x", certificateExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(1), label = "PC" }));
            Assert.Equal(HttpStatusCode.Unauthorized, unauthenticated.StatusCode);

            var userTokens = await LoginAsync(client, login, "correct-password");
            var supportTokens = await LoginAsync(client, supportLogin, "support-password");

            var enroll = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/device-enrollments", userTokens.AccessToken, new
            {
                publicFingerprint = "fp-" + Guid.NewGuid(),
                certificateExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(30),
                label = "Front desk PC",
            }));
            Assert.Equal(HttpStatusCode.OK, enroll.StatusCode);
            using var enrollJson = System.Text.Json.JsonDocument.Parse(await enroll.Content.ReadAsStringAsync());
            var deviceId = enrollJson.RootElement.GetProperty("deviceId").GetGuid();

            // The requesting user cannot approve their own device; support can.
            var selfApprove = await client.SendAsync(
                Authed(HttpMethod.Post, $"/api/v1/support/devices/{deviceId}/approve", userTokens.AccessToken));
            Assert.Equal(HttpStatusCode.Forbidden, selfApprove.StatusCode);

            var approve = await client.SendAsync(
                Authed(HttpMethod.Post, $"/api/v1/support/devices/{deviceId}/approve", supportTokens.AccessToken));
            Assert.Equal(HttpStatusCode.NoContent, approve.StatusCode);

            // Second approval is not actionable.
            var approveAgain = await client.SendAsync(
                Authed(HttpMethod.Post, $"/api/v1/support/devices/{deviceId}/approve", supportTokens.AccessToken));
            Assert.Equal(HttpStatusCode.Conflict, approveAgain.StatusCode);

            var revoke = await client.SendAsync(
                Authed(HttpMethod.Post, $"/api/v1/support/devices/{deviceId}/revoke", supportTokens.AccessToken));
            Assert.Equal(HttpStatusCode.NoContent, revoke.StatusCode);

            await using var migrator = TestDb.CreateMigratorContext();
            var device = await migrator.Devices.AsNoTracking().SingleAsync(d => d.Id == deviceId);
            Assert.Equal(DeviceStatus.Revoked, device.Status);
        }
        finally
        {
            await TestDb.CleanupAsync(userId);
            await TestDb.CleanupAsync(supportId);
        }
    }
}
