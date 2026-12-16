using FriendPeanut.Application.Features.Support;
using FriendPeanut.Domain.Support;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Infrastructure.Persistence;

/// <summary>
/// EF outbox store (PLT-04). Claiming uses <c>FOR UPDATE SKIP LOCKED</c> so
/// multiple publishers never take the same row; the lease commit happens in
/// the caller's unit of work immediately after claiming.
/// </summary>
public sealed class EfOutboxStore(FriendPeanutDbContext dbContext) : IOutboxStore
{
    public void Add(OutboxMessage message) => dbContext.OutboxMessages.Add(message);

    public async Task<IReadOnlyList<OutboxMessage>> ClaimDueBatchAsync(
        string leaseOwner,
        DateTimeOffset nowUtc,
        TimeSpan leaseDuration,
        int batchSize,
        CancellationToken cancellationToken)
    {
        var ids = await dbContext.Database
            .SqlQuery<Guid>($"""
                SELECT id FROM outbox_messages
                WHERE dead_lettered_at_utc IS NULL
                  AND available_at_utc <= {nowUtc}
                  AND (lease_expires_at_utc IS NULL OR lease_expires_at_utc <= {nowUtc})
                ORDER BY occurred_at_utc, id
                FOR UPDATE SKIP LOCKED
                LIMIT {batchSize}
                """)
            .ToListAsync(cancellationToken);
        if (ids.Count == 0)
        {
            return [];
        }

        var messages = await dbContext.OutboxMessages
            .Where(m => ids.Contains(m.Id))
            .ToListAsync(cancellationToken);
        var byId = messages.ToDictionary(m => m.Id);
        var ordered = ids.Select(id => byId[id]).ToArray();
        foreach (var message in ordered)
        {
            message.Claim(leaseOwner, nowUtc + leaseDuration);
        }

        return ordered;
    }

    public void Delete(OutboxMessage message) => dbContext.OutboxMessages.Remove(message);
}
