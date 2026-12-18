using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Domain.Abstractions;

public interface IItemRepository : IRepository<Item>
{
    Task<Item?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<bool> IsCodeUniqueAsync(string code, CancellationToken cancellationToken = default);
}
