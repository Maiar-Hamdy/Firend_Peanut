using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Abstractions;

public interface IRepository<T> where T : AggregateRoot
{
    Task<T> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IEnumerable<T>> GetAllAsync(CancellationToken cancellationToken);
    Task AddAsync(T entity, CancellationToken cancellationToken);
    Task UpdateAsync(T entity, CancellationToken cancellationToken);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}

/// <summary>
/// Extension methods for backward compatibility with existing handlers.
/// </summary>
public static class RepositoryExtensions
{
    // ============ Update Overloads ============
    public static Task Update<T>(this IRepository<T> repo, T entity) where T : AggregateRoot
        => repo.UpdateAsync(entity, CancellationToken.None);

    public static Task Update<T>(this IRepository<T> repo, T entity, CancellationToken ct) where T : AggregateRoot
        => repo.UpdateAsync(entity, ct);

    // ============ ListAsync Overloads ============
    public static Task<IEnumerable<T>> ListAsync<T>(this IRepository<T> repo) where T : AggregateRoot
        => repo.GetAllAsync(CancellationToken.None);

    public static Task<IEnumerable<T>> ListAsync<T>(this IRepository<T> repo, CancellationToken ct) where T : AggregateRoot
        => repo.GetAllAsync(ct);

    // ListAsync with predicate (Func<T, bool>) - SINGLE VERSION to avoid ambiguity
    public static async Task<IEnumerable<T>> ListAsync<T>(this IRepository<T> repo, Func<T, bool> predicate, CancellationToken ct = default) where T : AggregateRoot
    {
        var all = await repo.GetAllAsync(ct);
        return all.Where(predicate);
    }
}
