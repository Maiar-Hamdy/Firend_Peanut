using FriendPeanut.Domain.Identity;

namespace FriendPeanut.Domain.Abstractions;

public interface IUserRepository : IRepository<AppUser>
{
    Task<AppUser?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default);
    Task<bool> IsUsernameUniqueAsync(string username, CancellationToken cancellationToken = default);
    Task<bool> IsSlotNoAvailableAsync(short slotNo, CancellationToken cancellationToken = default);
}
