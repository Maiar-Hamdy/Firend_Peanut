using FriendPeanut.Infrastructure.Repositories;
using FriendPeanut.Domain.Abstractions;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FriendPeanut.Application.Features.Support;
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
/// SUP-01..12 HTTP integration tests against real PostgreSQL. Covers the
/// unblocked control plane; execution-dependent requirements assert their
/// explicit blocked states (step-up 403, capability unsupported, preview
/// conflict) instead of simulated success.
/// </summary>
public class SupportHttpTests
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
            Environment.SetEnvironmentVariable("Support__Telemetry__MaxBatchEvents", "3");
            Environment.SetEnvironmentVariable("Support__Telemetry__MaxBundleEvents", "50");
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

    private static async Task<string> LoginAsync(HttpClient client, string login, string password)
    {
        using var content = JsonContent.Create(new { login, password, deviceProof = "test-proof" });
        var response = await client.PostAsync("/api/v1/auth/login", content);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("accessToken").GetString()!;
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

    private static object Event(long sequence, string traceId, Dictionary<string, string>? properties = null) => new
    {
        streamId = "stream-1",
        sequence,
        sessionId = (Guid?)null,
        appVersion = "1.0.0",
        platform = "windows",
        component = "test-component",
        level = "Information",
        eventCode = "test.event",
        message = "hello",
        properties,
        traceId,
        clientOccurredAtUtc = DateTimeOffset.UtcNow,
    };

    [Fact]
    public async Task Fleet_overview_and_heartbeat_flow()
    {
        var (userId, login) = await TestDb.SeedUserAsync("correct-password");
        var (supportId, supportLogin) = await TestDb.SeedUserAsync(
            "support-password", profile: AccessProfile.TechnicalSupport, assignProfileRole: true);
        var deviceId = await TestDb.SeedApprovedDeviceAsync(userId);
        try
        {
            await using var factory = new Factory();
            var client = factory.CreateClient();
            var userToken = await LoginAsync(client, login, "correct-password");
            var supportToken = await LoginAsync(client, supportLogin, "support-password");

            // Heartbeat for own approved device.
            var heartbeat = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/devices/heartbeats", userToken, new
            {
                deviceId,
                appVersion = "1.0.0",
                agentVersion = "1.0.0",
                clientObservedAtUtc = DateTimeOffset.UtcNow,
            }));
            Assert.Equal(HttpStatusCode.NoContent, heartbeat.StatusCode);

            // Normal user cannot read the fleet (403); support can, with last-seen.
            var forbidden = await client.SendAsync(Authed(HttpMethod.Get, "/api/v1/support/devices", userToken));
            Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

            var fleet = await client.SendAsync(Authed(HttpMethod.Get, "/api/v1/support/devices", supportToken));
            Assert.Equal(HttpStatusCode.OK, fleet.StatusCode);
            var fleetBody = await fleet.Content.ReadAsStringAsync();
            Assert.Contains(deviceId.ToString(), fleetBody);

            var overview = await client.SendAsync(Authed(HttpMethod.Get, "/api/v1/support/overview", supportToken));
            Assert.Equal(HttpStatusCode.OK, overview.StatusCode);
            Assert.Contains("devicesTotal", await overview.Content.ReadAsStringAsync());
        }
        finally
        {
            await TestDb.CleanupAsync(userId);
            await TestDb.CleanupAsync(supportId);
        }
    }

    [Fact]
    public async Task Telemetry_dedup_ack_gap_and_secret_redaction()
    {
        var (userId, login) = await TestDb.SeedUserAsync("correct-password");
        var deviceId = await TestDb.SeedApprovedDeviceAsync(userId);
        var traceId = "it-trace-" + Guid.NewGuid();
        try
        {
            await using var factory = new Factory();
            var client = factory.CreateClient();
            var token = await LoginAsync(client, login, "correct-password");

            var batch = new
            {
                deviceId,
                events = new[]
                {
                    Event(1, traceId, new Dictionary<string, string> { ["password"] = "hunter2-secret", ["note"] = "ok" }),
                    Event(2, traceId),
                    Event(4, traceId),
                },
            };
            var first = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/telemetry/batches", token, batch));
            Assert.Equal(HttpStatusCode.OK, first.StatusCode);
            var firstBody = await first.Content.ReadAsStringAsync();
            Assert.Contains("\"accepted\":3", firstBody);
            Assert.Contains("\"highestContiguousSequence\":2", firstBody);
            Assert.Contains("3", firstBody); // missing sequence 3 is visible

            // Reposting sequence 2 is a duplicate, not a second stored event.
            var repost = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/telemetry/batches", token, new
            {
                deviceId,
                events = new[] { Event(2, traceId) },
            }));
            Assert.Equal(HttpStatusCode.OK, repost.StatusCode);
            Assert.Contains("\"duplicates\":1", await repost.Content.ReadAsStringAsync());

            // The secret property never reached storage.
            await using var migrator = TestDb.CreateMigratorContext();
            var stored = await migrator.ClientLogEvents.AsNoTracking().SingleAsync(e => e.Sequence == 1 && e.DeviceId == deviceId);
            Assert.NotNull(stored.PropertiesJson);
            Assert.DoesNotContain("hunter2-secret", stored.PropertiesJson);
            Assert.DoesNotContain("password", stored.PropertiesJson);
            Assert.Contains("ok", stored.PropertiesJson);
        }
        finally
        {
            await TestDb.CleanupAsync(userId);
        }
    }

    [Fact]
    public async Task Telemetry_batch_over_limit_is_400_and_other_users_device_is_403()
    {
        var (userId, login) = await TestDb.SeedUserAsync("correct-password");
        var (otherId, otherLogin) = await TestDb.SeedUserAsync("correct-password");
        var deviceId = await TestDb.SeedApprovedDeviceAsync(userId);
        try
        {
            await using var factory = new Factory();
            var client = factory.CreateClient();
            var token = await LoginAsync(client, login, "correct-password");
            var otherToken = await LoginAsync(client, otherLogin, "correct-password");

            var tooLarge = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/telemetry/batches", token, new
            {
                deviceId,
                events = new[] { Event(1, "t"), Event(2, "t"), Event(3, "t"), Event(4, "t") },
            }));
            Assert.Equal(HttpStatusCode.BadRequest, tooLarge.StatusCode);

            var foreign = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/telemetry/batches", otherToken, new
            {
                deviceId,
                events = new[] { Event(1, "t") },
            }));
            Assert.Equal(HttpStatusCode.Forbidden, foreign.StatusCode);
        }
        finally
        {
            await TestDb.CleanupAsync(userId);
            await TestDb.CleanupAsync(otherId);
        }
    }

    [Fact]
    public async Task Logs_cursor_pagination_and_diagnostic_bundle()
    {
        var (userId, login) = await TestDb.SeedUserAsync("correct-password");
        var (supportId, supportLogin) = await TestDb.SeedUserAsync(
            "support-password", profile: AccessProfile.TechnicalSupport, assignProfileRole: true);
        var deviceId = await TestDb.SeedApprovedDeviceAsync(userId);
        var traceId = "it-logs-" + Guid.NewGuid();
        try
        {
            await using var factory = new Factory();
            var client = factory.CreateClient();
            var token = await LoginAsync(client, login, "correct-password");
            var supportToken = await LoginAsync(client, supportLogin, "support-password");

            foreach (var batch in new[]
            {
                new { deviceId, events = new[] { Event(1, traceId), Event(2, traceId), Event(3, traceId) } },
                new { deviceId, events = new[] { Event(4, traceId) } },
            })
            {
                var ingest = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/telemetry/batches", token, batch));
                Assert.Equal(HttpStatusCode.OK, ingest.StatusCode);
            }

            var page1 = await client.SendAsync(Authed(
                HttpMethod.Get, $"/api/v1/support/logs?traceId={traceId}&pageSize=2", supportToken));
            Assert.Equal(HttpStatusCode.OK, page1.StatusCode);
            using var page1Json = System.Text.Json.JsonDocument.Parse(await page1.Content.ReadAsStringAsync());
            var page1Ids = page1Json.RootElement.GetProperty("events").EnumerateArray()
                .Select(e => e.GetProperty("id").GetGuid()).ToArray();
            Assert.Equal(2, page1Ids.Length);
            var cursor = page1Json.RootElement.GetProperty("nextCursor").GetString();
            Assert.False(string.IsNullOrWhiteSpace(cursor));

            var page2 = await client.SendAsync(Authed(
                HttpMethod.Get, $"/api/v1/support/logs?traceId={traceId}&pageSize=2&cursor={cursor}", supportToken));
            Assert.Equal(HttpStatusCode.OK, page2.StatusCode);
            using var page2Json = System.Text.Json.JsonDocument.Parse(await page2.Content.ReadAsStringAsync());
            var page2Ids = page2Json.RootElement.GetProperty("events").EnumerateArray()
                .Select(e => e.GetProperty("id").GetGuid()).ToArray();
            Assert.NotEmpty(page2Ids);
            Assert.Empty(page1Ids.Intersect(page2Ids));

            var bundle = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/support/diagnostic-bundles", supportToken, new
            {
                deviceId = (Guid?)deviceId,
                traceId,
                component = (string?)null,
                level = (string?)null,
                fromUtc = (DateTimeOffset?)null,
                toUtc = (DateTimeOffset?)null,
            }));
            Assert.Equal(HttpStatusCode.OK, bundle.StatusCode);
            var bundleBody = await bundle.Content.ReadAsStringAsync();
            Assert.Contains("test.event", bundleBody);
            Assert.Contains("\"eventCount\":4", bundleBody);
        }
        finally
        {
            await TestDb.CleanupAsync(userId);
            await TestDb.CleanupAsync(supportId);
        }
    }

    [Fact]
    public async Task Preview_conflict_success_and_operations_require_step_up()
    {
        var (supportId, supportLogin) = await TestDb.SeedUserAsync(
            "support-password", profile: AccessProfile.TechnicalSupport, assignProfileRole: true);
        var assetId = await TestDb.SeedAssetAsync("v1");
        try
        {
            await using var factory = new Factory();
            var client = factory.CreateClient();
            var supportToken = await LoginAsync(client, supportLogin, "support-password");

            var targets = await client.SendAsync(Authed(HttpMethod.Get, "/api/v1/support/network/targets", supportToken));
            Assert.Equal(HttpStatusCode.OK, targets.StatusCode);
            Assert.Contains(assetId.ToString(), await targets.Content.ReadAsStringAsync());

            var capabilities = await client.SendAsync(Authed(
                HttpMethod.Get, $"/api/v1/support/network/targets/{assetId}/capabilities", supportToken));
            Assert.Equal(HttpStatusCode.OK, capabilities.StatusCode);

            var stalePreview = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/support/network/change-previews", supportToken, new
            {
                targetAssetId = assetId,
                expectedObservedVersion = "v0",
                desiredConfiguration = new Dictionary<string, string> { ["dns"] = "1.1.1.1" },
            }));
            Assert.Equal(HttpStatusCode.Conflict, stalePreview.StatusCode);

            var preview = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/support/network/change-previews", supportToken, new
            {
                targetAssetId = assetId,
                expectedObservedVersion = "v1",
                desiredConfiguration = new Dictionary<string, string> { ["dns"] = "1.1.1.1" },
            }));
            Assert.Equal(HttpStatusCode.OK, preview.StatusCode);
            Assert.Contains("planHash", await preview.Content.ReadAsStringAsync());

            // Step-up MFA (AUTH-02) is blocked: privileged submission fails closed.
            var operation = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/support/operations", supportToken, new
            {
                operationType = "network.change",
                targetAssetId = assetId,
                planId = (Guid?)null,
                parameters = new Dictionary<string, string>(),
                reason = "verification",
            }));
            Assert.Equal(HttpStatusCode.Forbidden, operation.StatusCode);
            Assert.Contains("STEP_UP_REQUIRED", await operation.Content.ReadAsStringAsync());

            // VPN surface is explicitly unsupported (provider pending, Yousef).
            var vpn = await client.SendAsync(Authed(HttpMethod.Get, "/api/v1/support/vpn/devices", supportToken));
            Assert.Equal(HttpStatusCode.OK, vpn.StatusCode);
            Assert.Contains("\"supported\":false", await vpn.Content.ReadAsStringAsync());

            var backups = await client.SendAsync(Authed(HttpMethod.Get, "/api/v1/support/backups", supportToken));
            Assert.Equal(HttpStatusCode.OK, backups.StatusCode);

            var cancelMissing = await client.SendAsync(Authed(
                HttpMethod.Post, $"/api/v1/support/operations/{Guid.NewGuid()}/cancel", supportToken));
            Assert.Equal(HttpStatusCode.NotFound, cancelMissing.StatusCode);
        }
        finally
        {
            await TestDb.CleanupAsync(supportId);
            await TestDb.CleanupAssetAsync(assetId);
        }
    }
}
