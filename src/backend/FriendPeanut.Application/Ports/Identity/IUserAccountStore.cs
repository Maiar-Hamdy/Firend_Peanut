using FriendPeanut.Domain.Identity;

namespace FriendPeanut.Application.Ports.Identity;

/// <summary>Reads/writes identity accounts (DATA §3 <c>users</c>, Emad-owned).</summary>
public interface IUserAccountStore
{
    Task<User?> FindByNormalizedLoginAsync(string normalizedLogin, CancellationToken cancellationToken);

    Task<User?> FindByIdAsync(Guid userId, CancellationToken cancellationToken);
}
