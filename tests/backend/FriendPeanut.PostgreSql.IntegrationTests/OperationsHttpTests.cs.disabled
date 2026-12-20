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
/// OPS-03/05/06/07 HTTP integration tests against real PostgreSQL:
/// health probes, capacity snapshot, import stagingâ†’validationâ†’reconcileâ†’
/// acceptâ†’cutover-ready flow, operator-attested backup/drill records, and
/// the fail-closed extraction boundary.
/// </summary>
public class OperationsHttpTests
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

    [Fact]
    public async Task Health_live_and_ready_reflect_database()
    {
        await using var factory = new Factory();
        var client = factory.CreateClient();

        var live = await client.GetAsync("/health/live");
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        Assert.Contains("live", await live.Content.ReadAsStringAsync());

        var ready = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
        Assert.Contains("ready", await ready.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Capacity_snapshot_reports_measured_database_size_and_counts()
    {
        var (supportId, supportLogin) = await TestDb.SeedUserAsync(
            "support-password", profile: AccessProfile.TechnicalSupport, assignProfileRole: true);
        try
        {
            await using var factory = new Factory();
            var client = factory.CreateClient();
            var token = await LoginAsync(client, supportLogin, "support-password");

            var response = await client.SendAsync(Authed(HttpMethod.Get, "/api/v1/support/capacity", token));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadAsStringAsync();
            Assert.Contains("databaseSizeBytes", body);
            Assert.Contains("\"users\":", body);
        }
        finally
        {
            await TestDb.CleanupAsync(supportId);
        }
    }

    [Fact]
    public async Task Capacity_store_query_succeeds_directly_without_http_masking()
    {
        await using var app = TestDb.CreateAppContext();
        var store = new FriendPeanut.Infrastructure.Persistence.EfSupportReadStore(app);

        var snapshot = await store.GetCapacitySnapshotAsync(default);

        Assert.True(snapshot.DatabaseSizeBytes > 0);
        Assert.Contains("users", snapshot.TableRowCounts.Keys);
    }

    [Fact]
    public async Task Import_flow_stages_validates_reconciles_accepts_and_marks_cutover_ready()
    {
        var (adminId, adminLogin) = await TestDb.SeedUserAsync(
            "admin-password", profile: AccessProfile.BusinessAdmin, assignProfileRole: true);
        var (userId, login) = await TestDb.SeedUserAsync("correct-password");
        Guid? batchId = null;
        try
        {
            await using var factory = new Factory();
            var client = factory.CreateClient();
            var adminToken = await LoginAsync(client, adminLogin, "admin-password");
            var userToken = await LoginAsync(client, login, "correct-password");

            // Non-admin cannot create import batches.
            var forbiddenCreate = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/admin/import/batches", userToken, new
            {
                sourceName = "legacy-2026",
                sourceFingerprint = "fp-test",
            }));
            Assert.Equal(HttpStatusCode.Forbidden, forbiddenCreate.StatusCode);

            var create = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/admin/import/batches", adminToken, new
            {
                sourceName = "legacy-2026",
                sourceFingerprint = "fp-test-" + Guid.NewGuid(),
            }));
            Assert.Equal(HttpStatusCode.OK, create.StatusCode);
            using (var createJson = System.Text.Json.JsonDocument.Parse(await create.Content.ReadAsStringAsync()))
            {
                batchId = createJson.RootElement.GetProperty("batchId").GetGuid();
            }

            var stage = await client.SendAsync(Authed(
                HttpMethod.Post, $"/api/v1/admin/import/batches/{batchId}/rows", adminToken, new
                {
                    rows = new[]
                    {
                        new { entityType = "stock.opening", sourceKey = "k1", payloadJson = """{"quantity":"1.500"}""" },
                        new { entityType = "stock.opening", sourceKey = "k1", payloadJson = """{"quantity":"1.500"}""" },
                        new { entityType = "stock.opening", sourceKey = "k2", payloadJson = """{"quantity":"1.500"}""" },
                        new { entityType = "stock.opening", sourceKey = "k3", payloadJson = "not-json" },
                    },
                }));
            Assert.Equal(HttpStatusCode.OK, stage.StatusCode);
            var stageBody = await stage.Content.ReadAsStringAsync();
            Assert.Contains("\"accepted\":3", stageBody);
            Assert.Contains("\"duplicates\":1", stageBody);

            var validate = await client.SendAsync(Authed(
                HttpMethod.Post, $"/api/v1/admin/import/batches/{batchId}/validate", adminToken));
            Assert.Equal(HttpStatusCode.OK, validate.StatusCode);
            Assert.Contains("\"valid\":2", await validate.Content.ReadAsStringAsync());

            var mismatch = await client.SendAsync(Authed(
                HttpMethod.Post, $"/api/v1/admin/import/batches/{batchId}/reconcile", adminToken, new
                {
                    expectedTotals = new Dictionary<string, string> { ["stock.opening"] = "9.999" },
                }));
            Assert.Equal(HttpStatusCode.OK, mismatch.StatusCode);
            Assert.Contains("\"discrepancyCount\":1", await mismatch.Content.ReadAsStringAsync());

            // Acceptance is gated on a clean reconciliation.
            var blockedAccept = await client.SendAsync(Authed(
                HttpMethod.Post, $"/api/v1/admin/import/batches/{batchId}/accept", adminToken));
            Assert.Equal(HttpStatusCode.Conflict, blockedAccept.StatusCode);

            var clean = await client.SendAsync(Authed(
                HttpMethod.Post, $"/api/v1/admin/import/batches/{batchId}/reconcile", adminToken, new
                {
                    expectedTotals = new Dictionary<string, string> { ["stock.opening"] = "3.000" },
                }));
            Assert.Equal(HttpStatusCode.OK, clean.StatusCode);
            Assert.Contains("\"discrepancyCount\":0", await clean.Content.ReadAsStringAsync());

            var accept = await client.SendAsync(Authed(
                HttpMethod.Post, $"/api/v1/admin/import/batches/{batchId}/accept", adminToken));
            Assert.Equal(HttpStatusCode.NoContent, accept.StatusCode);

            var cutover = await client.SendAsync(Authed(
                HttpMethod.Post, $"/api/v1/admin/import/batches/{batchId}/cutover-ready", adminToken));
            Assert.Equal(HttpStatusCode.NoContent, cutover.StatusCode);

            var view = await client.SendAsync(Authed(
                HttpMethod.Get, $"/api/v1/admin/import/batches/{batchId}", adminToken));
            Assert.Equal(HttpStatusCode.OK, view.StatusCode);
            var viewBody = await view.Content.ReadAsStringAsync();
            Assert.Contains("CutoverReady", viewBody);
            Assert.Contains("\"validRows\":2", viewBody);
            Assert.Contains("\"invalidRows\":1", viewBody);

            // Extraction execution is unavailable (fail-closed), not simulated.
            var extract = await client.SendAsync(Authed(
                HttpMethod.Post, $"/api/v1/admin/import/batches/{batchId}/extract", adminToken, new
                {
                    sourcePath = "C:\\missing-legacy.mdb",
                }));
            Assert.Equal(HttpStatusCode.ServiceUnavailable, extract.StatusCode);
        }
        finally
        {
            await TestDb.CleanupAsync(adminId);
            await TestDb.CleanupAsync(userId);
        }
    }

    [Fact]
    public async Task Backup_and_restore_drill_records_persist_with_measurements()
    {
        var (supportId, supportLogin) = await TestDb.SeedUserAsync(
            "support-password", profile: AccessProfile.TechnicalSupport, assignProfileRole: true);
        var marker = "it-" + Guid.NewGuid();
        try
        {
            await using var factory = new Factory();
            var client = factory.CreateClient();
            var token = await LoginAsync(client, supportLogin, "support-password");

            var backup = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/support/backups", token, new
            {
                status = marker,
                artifactReference = "verify://local-artifact",
                sizeBytes = 12345,
                error = (string?)null,
                startedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-2),
                completedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-1),
            }));
            Assert.Equal(HttpStatusCode.NoContent, backup.StatusCode);

            var drill = await client.SendAsync(Authed(HttpMethod.Post, "/api/v1/support/restore-drills", token, new
            {
                status = marker,
                detail = "isolated drill",
                startedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-2),
                completedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-1),
                measuredDurationSeconds = 42,
                measuredRpoMinutes = 5.5m,
            }));
            Assert.Equal(HttpStatusCode.NoContent, drill.StatusCode);

            var backups = await client.SendAsync(Authed(HttpMethod.Get, "/api/v1/support/backups", token));
            Assert.Contains(marker, await backups.Content.ReadAsStringAsync());

            var drills = await client.SendAsync(Authed(HttpMethod.Get, "/api/v1/support/restore-drills", token));
            var drillsBody = await drills.Content.ReadAsStringAsync();
            Assert.Contains(marker, drillsBody);
            Assert.Contains("42", drillsBody);
        }
        finally
        {
            await using var migrator = TestDb.CreateMigratorContext();
            await migrator.BackupRuns.Where(b => b.Status.StartsWith("it-")).ExecuteDeleteAsync();
            await migrator.RestoreDrills.Where(d => d.Status.StartsWith("it-")).ExecuteDeleteAsync();
            await TestDb.CleanupAsync(supportId);
        }
    }
}
