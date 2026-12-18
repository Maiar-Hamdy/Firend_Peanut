using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Infrastructure.Repositories;

public class ItemRepository : Repository<Item>, IItemRepository
{

    public ItemRepository(FriendPeanutDbContext dbContext) : base(dbContext) { }

    public async Task<Item?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Items.FirstOrDefaultAsync(i => i.Code == code, cancellationToken);
    }

    public async Task<bool> IsCodeUniqueAsync(string code, CancellationToken cancellationToken = default)
    {
        return !await _dbContext.Items.AnyAsync(i => i.Code == code, cancellationToken);
    }
}


