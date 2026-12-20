using FriendPeanut.Infrastructure;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Common;
using FriendPeanut.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Infrastructure.Repositories;

public class Repository<T> : IRepository<T> where T : AggregateRoot
{
    protected readonly FriendPeanutDbContext _dbContext;
    protected readonly DbSet<T> _dbSet;

    public Repository(FriendPeanutDbContext dbContext)
    {
        _dbContext = dbContext;
        _dbSet = dbContext.Set<T>();
    }

    public async Task<T> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await _dbSet.FindAsync(new object[] { id }, cancellationToken);
        return entity ?? throw new InvalidOperationException($"Entity of type {typeof(T).Name} with id {id} not found.");
    }

    public async Task<IEnumerable<T>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _dbSet.ToListAsync(cancellationToken);
    }

    public async Task AddAsync(T entity, CancellationToken cancellationToken)
    {
        await _dbSet.AddAsync(entity, cancellationToken);
    }

    public Task UpdateAsync(T entity, CancellationToken cancellationToken)
    {
        _dbSet.Update(entity);
        return Task.CompletedTask;
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await _dbSet.FindAsync(new object[] { id }, cancellationToken);
        if (entity != null)
        {
            _dbSet.Remove(entity);
        }
    }
}

