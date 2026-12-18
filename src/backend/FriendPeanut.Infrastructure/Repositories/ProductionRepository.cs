using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using FriendPeanut.Domain.Production;
using FriendPeanut.Domain.Repositories;
using FriendPeanut.Infrastructure.Persistence;

namespace FriendPeanut.Infrastructure.Repositories
{
    public class ProductionRepository : IProductionRepository
    {
        private readonly FriendPeanutDbContext _context;

        public ProductionRepository(FriendPeanutDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public async Task<RunDefinition?> GetRunDefinitionAsync(Guid id, CancellationToken ct)
            => await _context.Set<RunDefinition>().FirstOrDefaultAsync(r => r.Id == id, ct);
    }
}
