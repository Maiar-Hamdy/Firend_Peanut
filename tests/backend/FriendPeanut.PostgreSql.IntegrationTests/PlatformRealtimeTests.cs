using FriendPeanut.Infrastructure.Repositories;
using FriendPeanut.Domain.Abstractions;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FriendPeanut.Application.Features.Support;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Support;
using FriendPeanut.Infrastructure.Persistence;
using FriendPeanut.Infrastructure.Time;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FriendPeanut.PostgreSql.IntegrationTests;

/// <summary>
/// PLT-04 realtime verification against real PostgreSQL: outbox claim/
/// publish/delete, failure backoff + dead-letter, and hub authorization on
/// the real negotiate endpoint. Live websocket client delivery is exercised
/// through the dispatch/publisher seam (fake transport capture); the
/// Flutter SignalR client remains Ayman-owned.
/// </summary>
public class PlatformRealtimeTests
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
            Environment.SetEnvironmentVariable("Support__Telemetry__MaxBatchEvents", "100");
            Environment.SetEnvironmentVariable("Support__Telemetry__MaxBundleEvents", "100");
            Environment.SetEnvironmentVariable("Realtime__Outbox__PollingInterval", "00:00:01");
            Environment.SetEnvironmentVariable("Realtime__Outbox__BatchSize", "10");
            Environment.SetEnvironmentVariable("Realtime__Outbox__LeaseDuration", "00:01:00");
            Environment.SetEnvironmentVariable("Realtime__Outbox__MaxAttempts", "5");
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

    private static OutboxOptions TestOptions() => new()
    {
        PollingInterval = TimeSpan.FromSeconds(1),
        BatchSize = 10,
        LeaseDuration = TimeSpan.FromMinutes(1),
        MaxAttempts = 5,
    };

    private sealed class CapturingPublisher(bool fail = false) : IRealtimePublisher
    {
        public List<OutboxMessage> Published { get; } = [];

        public Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken)
        {
            if (fail)
            {
                throw new InvalidOperationException("simulated transport failure");
            }

            Published.Add(message);
            return Task.CompletedTask;
        }
    }

    private static async Task<Guid> SeedOutboxAsync(Guid resourceId, int attemptCount = 0)
    {
        var message = new OutboxMessage(
            Guid.NewGuid(),
            "StockBalanceChanged",
            1,
            "Warehouse",
            resourceId,
            "42",
            """{"refreshRequired":true}""",
            DateTimeOffset.UtcNow.AddMinutes(-1),
            DateTimeOffset.UtcNow.AddMinutes(-1));
        await using var context = TestDb.CreateMigratorContext();
        context.OutboxMessages.Add(message);
        await context.SaveChangesAsync();
        if (attemptCount > 0)
        {
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE outbox_messages SET attempt_count = {attemptCount} WHERE id = {message.Id}");
        }

        return message.Id;
    }

    private static async Task DeleteOutboxAsync(Guid id)
    {
        await using var context = TestDb.CreateMigratorContext();
        await context.OutboxMessages.Where(m => m.Id == id).ExecuteDeleteAsync();
    }

    [Fact]
    public async Task Dispatch_publishes_due_message_and_deletes_it()
    {
        var warehouseId = Guid.NewGuid();
        var messageId = await SeedOutboxAsync(warehouseId);
        try
        {
            await using var app = TestDb.CreateAppContext();
            var publisher = new CapturingPublisher();
            var dispatch = new OutboxDispatchService(
                new EfOutboxStore(app), publisher, new EfUnitOfWork(app), new SystemClock(), TestOptions());

            var delivered = await dispatch.DispatchBatchAsync("test-lease", default);

            Assert.Equal(1, delivered);
            var published = Assert.Single(publisher.Published);
            Assert.Equal(messageId, published.Id);
            Assert.Equal("StockBalanceChanged", published.EventType);

            await using var verify = TestDb.CreateMigratorContext();
            Assert.False(await verify.OutboxMessages.AnyAsync(m => m.Id == messageId));
        }
        finally
        {
            await DeleteOutboxAsync(messageId);
        }
    }

    [Fact]
    public async Task Failing_publisher_records_attempt_with_backoff_and_dead_letters_at_cap()
    {
        var warehouseId = Guid.NewGuid();
        var messageId = await SeedOutboxAsync(warehouseId, attemptCount: 4);
        try
        {
            await using var app = TestDb.CreateAppContext();
            var dispatch = new OutboxDispatchService(
                new EfOutboxStore(app), new CapturingPublisher(fail: true),
                new EfUnitOfWork(app), new SystemClock(), TestOptions());

            var delivered = await dispatch.DispatchBatchAsync("test-lease", default);

            Assert.Equal(0, delivered);
            await using var verify = TestDb.CreateMigratorContext();
            var row = await verify.OutboxMessages.AsNoTracking().SingleAsync(m => m.Id == messageId);
            Assert.Equal(5, row.AttemptCount);
            Assert.NotNull(row.DeadLetteredAtUtc);
        }
        finally
        {
            await DeleteOutboxAsync(messageId);
        }
    }

    [Fact]
    public async Task Hub_negotiate_requires_authentication()
    {
        var (userId, login) = await TestDb.SeedUserAsync("correct-password");
        try
        {
            await using var factory = new Factory();
            var client = factory.CreateClient();

            var anonymous = await client.PostAsync("/hubs/v1/changes/negotiate?negotiateVersion=1", null);
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

            using var loginContent = JsonContent.Create(new { login, password = "correct-password", deviceProof = "test-proof" });
            var loginResponse = await client.PostAsync("/api/v1/auth/login", loginContent);
            Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
            using var loginJson = System.Text.Json.JsonDocument.Parse(await loginResponse.Content.ReadAsStringAsync());
            var accessToken = loginJson.RootElement.GetProperty("accessToken").GetString()!;

            using var negotiate = new HttpRequestMessage(HttpMethod.Post, "/hubs/v1/changes/negotiate?negotiateVersion=1");
            negotiate.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            var authorized = await client.SendAsync(negotiate);
            Assert.Equal(HttpStatusCode.OK, authorized.StatusCode);
            Assert.Contains("connectionId", await authorized.Content.ReadAsStringAsync());
        }
        finally
        {
            await TestDb.CleanupAsync(userId);
        }
    }
}
