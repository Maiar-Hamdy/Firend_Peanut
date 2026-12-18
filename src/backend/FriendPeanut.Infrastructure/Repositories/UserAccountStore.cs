using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;

namespace FriendPeanut.Infrastructure.Repositories;

public class UserAccountStore : IUserAccountStore
{
    public Task<User?> FindByIdAsync(Guid userId, CancellationToken cancellationToken = default)
        => throw new NotImplementedException("TODO: Implement UserAccountStore");

    public Task<User?> FindByUsernameAsync(string username, CancellationToken cancellationToken = default)
        => throw new NotImplementedException("TODO: Implement UserAccountStore");

    public Task<User?> FindByNormalizedLoginAsync(string normalizedLogin, CancellationToken cancellationToken = default)
        => throw new NotImplementedException("TODO: Implement UserAccountStore");

    public Task CreateAsync(User user, CancellationToken cancellationToken = default)
        => throw new NotImplementedException("TODO: Implement UserAccountStore");

    public Task UpdateAsync(User user, CancellationToken cancellationToken = default)
        => throw new NotImplementedException("TODO: Implement UserAccountStore");
}
