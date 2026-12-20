using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Contracts.Platform;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Infrastructure.Idempotency;

public class IdempotencyRecord
{
    public string Key { get; set; } = string.Empty;
    public string ResultPayload { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class EfIdempotencyStore : IIdempotencyStore
{
    private readonly FriendPeanutDbContext _context;

    public EfIdempotencyStore(FriendPeanutDbContext context)
    {
        _context = context;
    }

    public async Task<bool> ExistsAsync(string key, CancellationToken ct)
    {
        return await _context.Set<IdempotencyRecord>().AnyAsync(x => x.Key == key, ct);
    }

    public async Task SaveAsync(string key, string resultPayload, CancellationToken ct)
    {
        var record = new IdempotencyRecord { Key = key, ResultPayload = resultPayload };
        _context.Set<IdempotencyRecord>().Add(record);
        await _context.SaveChangesAsync(ct);
    }

    public async Task<string?> GetResultAsync(string key, CancellationToken ct)
    {
        var record = await _context.Set<IdempotencyRecord>().FirstOrDefaultAsync(x => x.Key == key, ct);
        return record?.ResultPayload;
    }
}
