using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;
using FriendPeanut.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Infrastructure.Repositories;

/// <summary>EF-backed identity account reads (DATA §3 users).</summary>
public sealed class UserAccountStore(FriendPeanutDbContext db) : IUserAccountStore
{
    public Task<User?> FindByIdAsync(Guid userId, CancellationToken cancellationToken)
        => db.Set<User>().AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);

    public Task<User?> FindByNormalizedLoginAsync(string normalizedLogin, CancellationToken cancellationToken)
        => db.Set<User>().AsNoTracking()
            .SingleOrDefaultAsync(u => u.NormalizedLogin == normalizedLogin, cancellationToken);
}
