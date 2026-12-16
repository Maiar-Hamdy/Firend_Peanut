namespace FriendPeanut.Application.Common.Transactions;

/// <summary>Commits all changes tracked during one operation in a single transaction.</summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Commits atomically. Throws <see cref="ConcurrencyConflictException"/>
    /// when the commit loses an optimistic-concurrency race; in that case
    /// nothing from the attempt (including its audit rows) is persisted.
    /// </summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Discards all not-yet-committed tracked changes so the operation can be
    /// retried against freshly read state.
    /// </summary>
    void ResetChangeTracker();
}
