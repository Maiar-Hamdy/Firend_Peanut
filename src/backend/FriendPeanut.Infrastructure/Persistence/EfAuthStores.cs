using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Infrastructure.Persistence;

/// <summary>
/// EF-backed account store. Returns the tracked entity so security-state
/// changes are persisted by the shared <see cref="IUnitOfWork"/>.
/// </summary>
public sealed class EfUserAccountStore(FriendPeanutDbContext dbContext) : IUserAccountStore
{
    public Task<User?> FindByNormalizedLoginAsync(string normalizedLogin, CancellationToken cancellationToken) =>
        dbContext.Users.FirstOrDefaultAsync(user => user.NormalizedLogin == normalizedLogin, cancellationToken);

    public Task<User?> FindByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.Users.FirstOrDefaultAsync(user => user.Id == userId, cancellationToken);
}

/// <summary>Appends audit rows (DATA §3); never updates or deletes them.</summary>
public sealed class EfAuditRecorder(FriendPeanutDbContext dbContext) : IAuditRecorder
{
    public void Record(SecurityAuditEvent auditEvent)
    {
        dbContext.AuditEvents.Add(new AuditEventRecord(
            Guid.NewGuid(),
            auditEvent.OccurredAtUtc,
            auditEvent.ActorUserId,
            auditEvent.Action,
            auditEvent.Target,
            auditEvent.TraceId));
    }
}

/// <summary>
/// Single-transaction commit for one operation's changes. EF concurrency
/// conflicts are translated to the application-level
/// <see cref="ConcurrencyConflictException"/> so persistence exception types
/// never leak into Application/API code.
/// </summary>
public sealed class EfUnitOfWork(FriendPeanutDbContext dbContext) : IUnitOfWork
{
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyConflictException(
                "The account security state changed concurrently; the operation must be retried against fresh state.",
                exception);
        }
    }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.Database.CommitTransactionAsync(cancellationToken);
    }

    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.Database.RollbackTransactionAsync(cancellationToken);
    }

    public void ResetChangeTracker() => dbContext.ChangeTracker.Clear();
}