using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Infrastructure.Repositories;

public class DocumentRepository : IDocumentRepository
{
    public Task<Document?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => throw new NotImplementedException("TODO: Implement DocumentRepository");

    public Task<IReadOnlyList<Document>> ListAsync(Expression<Func<Document, bool>> predicate, CancellationToken cancellationToken = default)
        => throw new NotImplementedException("TODO: Implement DocumentRepository");

    public Task AddAsync(Document entity, CancellationToken cancellationToken = default)
        => throw new NotImplementedException("TODO: Implement DocumentRepository");

    public void Update(Document entity)
        => throw new NotImplementedException("TODO: Implement DocumentRepository");

    public void Delete(Document entity)
        => throw new NotImplementedException("TODO: Implement DocumentRepository");

    public Task<bool> IsDocumentNoUniqueAsync(string documentNo, CancellationToken cancellationToken = default)
        => throw new NotImplementedException("TODO: Implement DocumentRepository");
}
