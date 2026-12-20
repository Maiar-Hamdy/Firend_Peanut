using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Contracts.Platform;

/// <summary>
/// CONTRACT-005: Transaction Context Interface
/// Handoff to: Emad (Platform)
/// 
/// Purpose:
/// - Provides transaction scope for atomic operations
/// - Used by Mayar to wrap stock + finance in single transaction
/// - Supports rollback on any participant failure
/// </summary>
public interface ITransactionContext
{
    /// <summary>
    /// Begins a new transaction scope.
    /// </summary>
    Task<ITransactionScope> BeginScopeAsync(CancellationToken ct);
}

/// <summary>
/// Transaction scope — must be disposed (commit) or rolled back
/// </summary>
public interface ITransactionScope : IAsyncDisposable
{
    /// <summary>
    /// Commits the transaction.
    /// </summary>
    Task CommitAsync(CancellationToken ct);
    
    /// <summary>
    /// Rolls back the transaction.
    /// </summary>
    Task RollbackAsync(CancellationToken ct);
}