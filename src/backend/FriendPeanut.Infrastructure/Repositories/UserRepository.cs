using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Identity;

namespace FriendPeanut.Infrastructure.Repositories;

public class UserRepository : Repository<AppUser>, IUserRepository
{

    public UserRepository(FriendPeanutDbContext dbContext) : base(dbContext) { }

    public async Task<AppUser?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        return await _dbContext.AppUsers.FirstOrDefaultAsync(u => u.Username == username, cancellationToken);
    }

    public async Task<bool> IsUsernameUniqueAsync(string username, CancellationToken cancellationToken = default)
    {
        return !await _dbContext.AppUsers.AnyAsync(u => u.Username == username, cancellationToken);
    }

    public async Task<bool> IsSlotNoAvailableAsync(short slotNo, CancellationToken cancellationToken = default)
    {
        return !await _dbContext.AppUsers.AnyAsync(u => u.SlotNo == slotNo, cancellationToken);
    }
}


