using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Infrastructure.Repositories;

public class StockBalanceRepository : IStockBalanceRepository
{
    private readonly FriendPeanutDbContext _dbContext;

    public StockBalanceRepository(FriendPeanutDbContext dbContext) => _dbContext = dbContext;

    public async Task<StockBalance?> GetByItemWarehouseLotAsync(
        Guid itemId, Guid warehouseId, Guid? lotId, CancellationToken ct = default)
    {
        return await _dbContext.StockBalances
            .FirstOrDefaultAsync(b =>
                b.ItemId == itemId &&
                b.WarehouseId == warehouseId &&
                b.LotId == lotId, ct);
    }

    public async Task<IReadOnlyList<StockBalance>> GetByItemIdAsync(
        Guid itemId, CancellationToken ct = default)
    {
        return await _dbContext.StockBalances
            .Where(b => b.ItemId == itemId)
            .ToListAsync(ct);
    }

    /// <summary>
    /// Row-level locking using PostgreSQL FOR UPDATE.
    /// Prevents concurrent modifications to the same balance record.
    /// </summary>
    public async Task LockBalanceForUpdateAsync(
        Guid itemId, Guid warehouseId, Guid? lotId, CancellationToken ct = default)
    {
        // Execute raw SQL for row-level lock
        await _dbContext.Database.ExecuteSqlRawAsync(
            @"SELECT 1 FROM friend_peanut.""StockBalances"" 
              WHERE ""ItemId"" = {0} AND ""WarehouseId"" = {1} AND (""LotId"" = {2} OR (""LotId"" IS NULL AND {2} IS NULL))
              FOR UPDATE",
            new object[] { itemId, warehouseId, (object?)lotId ?? DBNull.Value },
            ct);
    }

    public async Task AddAsync(StockBalance balance, CancellationToken ct = default)
    {
        await _dbContext.StockBalances.AddAsync(balance, ct);
    }

    public void Update(StockBalance balance)
    {
        _dbContext.StockBalances.Update(balance);
    }
}
