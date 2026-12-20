using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Contracts.Platform;

public interface IIdempotencyStore
{
    Task<bool> ExistsAsync(string key, CancellationToken ct);
    Task SaveAsync(string key, string resultPayload, CancellationToken ct);
    Task<string?> GetResultAsync(string key, CancellationToken ct);
}
