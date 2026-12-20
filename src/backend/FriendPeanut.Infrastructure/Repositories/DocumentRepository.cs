using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Infrastructure.Persistence;

namespace FriendPeanut.Infrastructure.Repositories;

public class DocumentRepository : IDocumentRepository, IRepository<Document>
{
    protected readonly FriendPeanutDbContext _dbContext;
    protected readonly DbSet<Document> _dbSet;

    public DocumentRepository(FriendPeanutDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _dbSet = _dbContext.Set<Document>();
    }
    public async Task<Document> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await _dbSet.FindAsync(new object[] { id }, cancellationToken);
        return entity ?? throw new InvalidOperationException($"Document with id {id} not found.");
    }

    public async Task<bool> IsDocumentNoUniqueAsync(string documentNo, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(documentNo))
        {
            return true;
        }
        return !await _dbSet.AnyAsync(d => d.DocumentNo == documentNo, ct);
    }

    public async Task<IEnumerable<Document>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _dbSet.ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Document entity, CancellationToken cancellationToken)
    {
        await _dbSet.AddAsync(entity, cancellationToken);
    }

    public Task UpdateAsync(Document entity, CancellationToken cancellationToken)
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
    }}

