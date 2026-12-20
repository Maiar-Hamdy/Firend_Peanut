using System.Text.Json;
using FriendPeanut.Api.Hubs;
using FriendPeanut.Application.Features.Support;
using FriendPeanut.Domain.Support;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Hosting;

namespace FriendPeanut.Api.BackgroundServices;

/// <summary>
/// SignalR transport for <see cref="IRealtimePublisher"/>: sends the
/// CONVENTIONS §9 envelope to the resource group named by the message.
/// </summary>
public sealed class SignalRRealtimePublisher(IHubContext<ChangesHub> hubContext) : IRealtimePublisher
{
    public async Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken)
    {
        var envelope = new
        {
            eventId = message.Id,
            type = message.EventType,
            schemaVersion = message.SchemaVersion,
            resourceType = message.ResourceType,
            resourceId = message.ResourceId,
            resourceVersion = message.ResourceVersion,
            occurredAtUtc = message.OccurredAtUtc,
            payload = JsonDocument.Parse(message.PayloadJson).RootElement.Clone(),
        };

        await hubContext.Clients.Group(ChangesHub.GroupNameFor(message))
            .SendAsync(message.EventType, envelope, cancellationToken);
    }
}

/// <summary>
/// PLT-04 hosted publisher loop: resolves the dispatch service per cycle in
/// a fresh scope, claims leased batches, publishes, and backs off on
/// failures. Lease expiry recovers crashed workers (PostgreSQL-side).
/// </summary>
public sealed class OutboxPublisherService(
    IServiceScopeFactory scopeFactory,
    OutboxOptions options,
    ILogger<OutboxPublisherService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var leaseOwner = $"{Environment.MachineName}:{Environment.ProcessId}";
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var dispatch = scope.ServiceProvider.GetRequiredService<OutboxDispatchService>();
                await dispatch.DispatchBatchAsync(leaseOwner, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                // Type name only — never log exception messages that may
                // contain connection details.
                logger.LogWarning("Outbox dispatch cycle failed ({ErrorType}).", exception.GetType().Name);
            }

            await Task.Delay(options.PollingInterval, stoppingToken);
        }
    }
}
