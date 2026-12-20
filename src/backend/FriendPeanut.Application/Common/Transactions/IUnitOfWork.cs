using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Common.Transactions;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
    void ResetChangeTracker();

    /// <summary>True when a transaction is already open, so callers can join it instead of nesting.</summary>
    bool HasActiveTransaction => false;
}