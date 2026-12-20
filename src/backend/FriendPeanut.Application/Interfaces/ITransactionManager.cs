using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Interfaces;

public interface ITransactionManager
{
    Task<IApplicationTransaction> BeginTransactionAsync(IsolationLevel isolationLevel, CancellationToken ct);
}

public interface IApplicationTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct);
    Task RollbackAsync(CancellationToken ct);
}
