using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Infrastructure.Repositories;

public class StockBalanceRepository : Repository<StockBalance>, IStockBalanceRepository
{
    public StockBalanceRepository(FriendPeanutDbContext context) : base(context) { }

    public async Task<StockBalance?> GetByItemWarehouseLotAsync(Guid itemId, Guid warehouseId, Guid lotId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .FirstOrDefaultAsync(b => b.ItemId == itemId && b.WarehouseId == warehouseId && b.LotId == lotId, cancellationToken);
    }

    public async Task LockBalanceForUpdateAsync(Guid itemId, Guid warehouseId, Guid lotId, CancellationToken cancellationToken = default)
    {
        // Execute raw SQL to acquire a row-level lock in PostgreSQL (FOR UPDATE)
        // This prevents race conditions during concurrent stock adjustments
        var sql = @"
            SELECT 1 FROM friend_peanut.stock_balances 
            WHERE item_id = {0} AND warehouse_id = {1} AND lot_id = {2} 
            FOR UPDATE";
            
        await _context.Database.ExecuteSqlRawAsync(sql, itemId, warehouseId, lotId, cancellationToken);
    }
}
