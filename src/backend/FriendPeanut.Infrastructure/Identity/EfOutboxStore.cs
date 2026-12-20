using FriendPeanut.Application.Features.Support;
using FriendPeanut.Domain.Support;
using FriendPeanut.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Infrastructure.Identity;

/// <summary>
/// Durable outbox persistence. Claim uses PostgreSQL FOR UPDATE SKIP LOCKED so
/// multiple publisher instances never deliver the same leased row twice.
/// </summary>
public sealed class EfOutboxStore(FriendPeanutDbContext db) : IOutboxStore
{
    public void Add(OutboxMessage message) => db.OutboxMessages.Add(message);

    public void Delete(OutboxMessage message) => db.OutboxMessages.Remove(message);

    public async Task<IReadOnlyList<OutboxMessage>> ClaimDueBatchAsync(
        string leaseOwner, DateTimeOffset nowUtc, TimeSpan leaseDuration, int batchSize, CancellationToken cancellationToken)
    {
        var leaseExpiresAtUtc = nowUtc + leaseDuration;
        var messages = await db.OutboxMessages
            .FromSqlInterpolated($"""
                SELECT * FROM friend_peanut.outbox_messages
                WHERE dead_lettered_at_utc IS NULL
                  AND available_at_utc <= {nowUtc}
                  AND (lease_expires_at_utc IS NULL OR lease_expires_at_utc <= {nowUtc})
                ORDER BY available_at_utc, occurred_at_utc
                LIMIT {batchSize}
                FOR UPDATE SKIP LOCKED
                """)
            .ToListAsync(cancellationToken);

        foreach (var message in messages)
        {
            message.Claim(leaseOwner, leaseExpiresAtUtc);
        }

        return messages;
    }
}
