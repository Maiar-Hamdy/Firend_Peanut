using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Support;

namespace FriendPeanut.Application.Features.Support;

/// <summary>
/// Typed outbox polling configuration (<c>Realtime:Outbox</c>). Values are
/// deployment-supplied operational settings, startup-validated, no defaults.
/// </summary>
public sealed class OutboxOptions
{
    public const string SectionName = "Realtime:Outbox";

    public TimeSpan PollingInterval { get; init; }

    public int BatchSize { get; init; }

    public TimeSpan LeaseDuration { get; init; }

    public int MaxAttempts { get; init; }

    public void Validate()
    {
        if (PollingInterval <= TimeSpan.Zero || BatchSize <= 0 ||
            LeaseDuration <= TimeSpan.Zero || MaxAttempts <= 0)
        {
            throw new InvalidOperationException(
                $"Invalid realtime outbox configuration. {SectionName}:* values must be positive and supplied by deployment configuration.");
        }
    }
}

/// <summary>Persistence for the durable outbox (PLT-04). Claim uses SKIP LOCKED semantics in the EF store.</summary>
public interface IOutboxStore
{
    void Add(OutboxMessage message);

    Task<IReadOnlyList<OutboxMessage>> ClaimDueBatchAsync(
        string leaseOwner, DateTimeOffset nowUtc, TimeSpan leaseDuration, int batchSize, CancellationToken cancellationToken);

    void Delete(OutboxMessage message);
}

/// <summary>Transport boundary for realtime hints (SignalR in production).</summary>
public interface IRealtimePublisher
{
    Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken);
}

/// <summary>
/// PLT-04 dispatch loop body: claim a leased batch (committed first, so a
/// crash recovers via lease expiry), publish each hint outside the claim
/// transaction, then delete on success or record bounded-backoff failure.
/// At-least-once: a crash between publish and delete may republish once —
/// clients deduplicate by eventId (CONVENTIONS §9).
/// </summary>
public sealed class OutboxDispatchService(
    IOutboxStore outboxStore,
    IRealtimePublisher publisher,
    IUnitOfWork unitOfWork,
    IClock clock,
    OutboxOptions options)
{
    public async Task<int> DispatchBatchAsync(string leaseOwner, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var batch = await outboxStore.ClaimDueBatchAsync(
            leaseOwner, now, options.LeaseDuration, options.BatchSize, cancellationToken);
        if (batch.Count == 0)
        {
            return 0;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        var delivered = 0;
        foreach (var message in batch)
        {
            try
            {
                await publisher.PublishAsync(message, cancellationToken);
                outboxStore.Delete(message);
                delivered++;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                message.ReleaseLease();
                await unitOfWork.SaveChangesAsync(CancellationToken.None);
                throw;
            }
            catch (Exception)
            {
                message.RecordFailure(clock.UtcNow, options.MaxAttempts);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return delivered;
    }
}
