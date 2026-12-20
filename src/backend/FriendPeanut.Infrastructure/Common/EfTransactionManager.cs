using Microsoft.EntityFrameworkCore.Storage;
using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Infrastructure.Common;

public class EfTransactionManager : ITransactionManager
{
    private readonly FriendPeanutDbContext _context;

    public EfTransactionManager(FriendPeanutDbContext context)
    {
        _context = context;
    }

    public async Task<IApplicationTransaction> BeginTransactionAsync(IsolationLevel isolationLevel, CancellationToken ct)
    {
        var transaction = await _context.Database.BeginTransactionAsync(isolationLevel, ct);
        return new EfApplicationTransaction(transaction);
    }
}

public class EfApplicationTransaction : IApplicationTransaction
{
    private readonly IDbContextTransaction _transaction;

    public EfApplicationTransaction(IDbContextTransaction transaction)
    {
        _transaction = transaction;
    }

    public async Task CommitAsync(CancellationToken ct) => await _transaction.CommitAsync(ct);
    public async Task RollbackAsync(CancellationToken ct) => await _transaction.RollbackAsync(ct);
    public async ValueTask DisposeAsync() => await _transaction.DisposeAsync();
}

