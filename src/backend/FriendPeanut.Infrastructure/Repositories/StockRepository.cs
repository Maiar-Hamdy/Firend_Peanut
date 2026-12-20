using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Repositories;
using FriendPeanut.Infrastructure.Persistence;

namespace FriendPeanut.Infrastructure.Repositories
{
    public class StockRepository : IStockRepository
    {
        private readonly FriendPeanutDbContext _context;

        public StockRepository(FriendPeanutDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public async Task<StockDocument?> GetByIdWithLinesAsync(Guid documentId, CancellationToken ct)
        {
            return await _context.Set<StockDocument>()
                .Include(d => d.Lines)
                .FirstOrDefaultAsync(d => d.Id == documentId, ct);
        }

        public async Task<decimal> GetBalanceAsync(Guid itemId, Guid warehouseId, string lotNumber, CancellationToken ct)
        {
            // حساب الرصيد من Ledger (Append-only source of truth)
            var entries = await _context.Set<StockLedgerEntry>()
                .Where(e => e.ItemId == itemId && e.WarehouseId == warehouseId && e.LotNumber == lotNumber)
                .OrderBy(e => e.OccurredAtUtc)
                .ToListAsync(ct);

            return entries.Sum(e => e.Quantity);
        }

        public async Task AddAsync(StockDocument document, CancellationToken ct)
        {
            await _context.Set<StockDocument>().AddAsync(document, ct);
        }

        public async Task UpdateAsync(StockDocument document, CancellationToken ct)
        {
            _context.Set<StockDocument>().Update(document);
            await Task.CompletedTask;
        }

        public async Task AddLedgerEntryAsync(StockLedgerEntry entry, CancellationToken ct)
        {
            await _context.Set<StockLedgerEntry>().AddAsync(entry, ct);
        }

        public async Task<bool> HasReversalAsync(Guid originalDocumentId, CancellationToken ct)
        {
            return await _context.Set<StockDocument>()
                .AnyAsync(d => d.ReferenceId == originalDocumentId && 
                              d.ReferenceType.StartsWith("REVERSAL"), ct);
        }

        public async Task LockStockKeysAsync(
            IReadOnlyList<(Guid ItemId, Guid WarehouseId, string LotNumber)> keys,
            CancellationToken ct)
        {
            // Transaction-scoped advisory locks: released automatically on commit/rollback, no schema needed.
            // Other providers (in-memory tests) have no concurrent writers to serialize.
            if (_context.Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) != true)
                return;

            foreach (var (itemId, warehouseId, lotNumber) in keys)
            {
                var lockKey = $"stock:{itemId:N}:{warehouseId:N}:{lotNumber}";
                await _context.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))", ct);
            }
        }

        public async Task<IEnumerable<StockDocument>> GetDocumentsByReferenceAsync(Guid referenceId, CancellationToken ct)
        {
            return await _context.Set<StockDocument>()
                .Include(d => d.Lines)
                .Where(d => d.ReferenceId == referenceId)
                .ToListAsync(ct);
        }
    }
}
