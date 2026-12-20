using FriendPeanut.Infrastructure;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly FriendPeanutDbContext _dbContext;

    public UnitOfWork(FriendPeanutDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        await _dbContext.Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        await _dbContext.Database.CommitTransactionAsync(cancellationToken);
    }

    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        await _dbContext.Database.RollbackTransactionAsync(cancellationToken);
    }

    public void ResetChangeTracker()
    {
        _dbContext.ChangeTracker.Clear();
    }
}
