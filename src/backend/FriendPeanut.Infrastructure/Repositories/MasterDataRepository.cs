using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using FriendPeanut.Domain.MasterData;
using FriendPeanut.Domain.Production;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Repositories;
using FriendPeanut.Infrastructure.Persistence;

namespace FriendPeanut.Infrastructure.Repositories
{
    /// <summary>
    /// Repository implementation for Master Data entities
    /// </summary>
    public class MasterDataRepository : IMasterDataRepository
    {
        private readonly FriendPeanutDbContext _context;

        public MasterDataRepository(FriendPeanutDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        // =========================================================================
        // Items
        // =========================================================================
        public async Task<Item?> GetItemByIdAsync(Guid id, CancellationToken ct)
            => await _context.Set<Item>().FirstOrDefaultAsync(i => i.Id == id, ct);

        public async Task<Item?> GetItemByCodeAsync(string code, CancellationToken ct)
            => await _context.Set<Item>().FirstOrDefaultAsync(i => i.Code == code, ct);

        public async Task<IEnumerable<Item>> SearchItemsAsync(string? query, int page, int pageSize, CancellationToken ct)
        {
            var q = _context.Set<Item>().AsQueryable();
            if (!string.IsNullOrWhiteSpace(query))
                q = q.Where(i => i.Name.Contains(query) || i.Code.Contains(query));
            return await q.OrderBy(i => i.Code).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        }

        public async Task<IEnumerable<Item>> SearchItemsByAliasAsync(string aliasName, CancellationToken ct)
        {
            return await _context.Set<ItemAlias>()
                .Where(a => a.AliasName.Contains(aliasName))
                .Join(_context.Set<Item>(), a => a.ItemId, i => i.Id, (a, i) => i)
                .ToListAsync(ct);
        }

        public async Task<bool> ItemHasMovementHistoryAsync(Guid itemId, CancellationToken ct)
            => await _context.Set<StockLedgerEntry>().AnyAsync(e => e.ItemId == itemId, ct);

        public async Task AddItemAsync(Item item, CancellationToken ct)
            => await _context.Set<Item>().AddAsync(item, ct);

        public Task UpdateItemAsync(Item item, CancellationToken ct)
        {
            _context.Set<Item>().Update(item);
            return Task.CompletedTask;
        }

        // =========================================================================
        // Categories
        // =========================================================================
        public async Task<ItemCategory?> GetCategoryByIdAsync(Guid id, CancellationToken ct)
            => await _context.Set<ItemCategory>().FirstOrDefaultAsync(c => c.Id == id, ct);

        public async Task<IEnumerable<ItemCategory>> GetAllCategoriesAsync(CancellationToken ct)
            => await _context.Set<ItemCategory>().ToListAsync(ct);

        public async Task<bool> CategoryHasChildrenAsync(Guid categoryId, CancellationToken ct)
            => await _context.Set<ItemCategory>().AnyAsync(c => c.ParentId == categoryId, ct);

        public async Task<bool> CategoryHasItemsAsync(Guid categoryId, CancellationToken ct)
            => await _context.Set<Item>().AnyAsync(i => i.CategoryId == categoryId, ct);

        public async Task AddCategoryAsync(ItemCategory category, CancellationToken ct)
            => await _context.Set<ItemCategory>().AddAsync(category, ct);

        public Task DeleteCategoryAsync(Guid id, CancellationToken ct)
        {
            var category = _context.Set<ItemCategory>().FirstOrDefault(c => c.Id == id);
            if (category != null) _context.Set<ItemCategory>().Remove(category);
            return Task.CompletedTask;
        }

        // =========================================================================
        // Warehouses, Factories & Runs
        // =========================================================================
        public async Task<RunDefinition?> GetRunDefinitionAsync(Guid id, CancellationToken ct)
            => await _context.Set<RunDefinition>().FirstOrDefaultAsync(r => r.Id == id, ct);

        public async Task<Warehouse?> GetWarehouseByIdAsync(Guid id, CancellationToken ct)
            => await _context.Set<Warehouse>().FirstOrDefaultAsync(w => w.Id == id, ct);

        public async Task<Factory?> GetFactoryByIdAsync(Guid id, CancellationToken ct)
            => await _context.Set<Factory>().FirstOrDefaultAsync(f => f.Id == id, ct);

        // =========================================================================
        // Units Conversion (MD-09)
        // =========================================================================
        public async Task<UnitConversionRule?> GetConversionRuleAsync(string fromUnit, string toUnit, CancellationToken ct)
            => await _context.Set<UnitConversionRule>()
                .FirstOrDefaultAsync(r => r.FromUnit == fromUnit.ToUpperInvariant() && r.ToUnit == toUnit.ToUpperInvariant(), ct);

        // =========================================================================
        // Parties (MD-11)
        // =========================================================================
        public async Task<Party?> GetPartyByIdAsync(Guid id, CancellationToken ct)
            => await _context.Set<Party>().FirstOrDefaultAsync(p => p.Id == id, ct);

        public async Task AddPartyAsync(Party party, CancellationToken ct)
            => await _context.Set<Party>().AddAsync(party, ct);

        public Task UpdatePartyAsync(Party party, CancellationToken ct)
        {
            _context.Set<Party>().Update(party);
            return Task.CompletedTask;
        }

        // =========================================================================
        // Cost Centers (MD-12)
        // =========================================================================
        public async Task<CostCenter?> GetCostCenterByIdAsync(Guid id, CancellationToken ct)
            => await _context.Set<CostCenter>().FirstOrDefaultAsync(c => c.Id == id, ct);

        public async Task AddCostCenterAsync(CostCenter cc, CancellationToken ct)
            => await _context.Set<CostCenter>().AddAsync(cc, ct);

        // =========================================================================
        // Lots (MD-13)
        // =========================================================================
        public async Task<Lot?> GetLotByIdAsync(Guid id, CancellationToken ct)
            => await _context.Set<Lot>().FirstOrDefaultAsync(l => l.Id == id, ct);

        public async Task AddLotAsync(Lot lot, CancellationToken ct)
            => await _context.Set<Lot>().AddAsync(lot, ct);

        public async Task<IEnumerable<Lot>> GetLotsByItemIdAsync(Guid itemId, CancellationToken ct)
            => await _context.Set<Lot>().Where(l => l.ItemId == itemId).ToListAsync(ct);
    }
}
