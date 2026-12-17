using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Domain.Abstractions;

public interface IStockBalanceRepository
{
    Task<StockBalance?> GetByItemWarehouseLotAsync(Guid itemId, Guid warehouseId, Guid? lotId, CancellationToken ct = default);
    Task<IReadOnlyList<StockBalance>> GetByItemIdAsync(Guid itemId, CancellationToken ct = default);
    Task LockBalanceForUpdateAsync(Guid itemId, Guid warehouseId, Guid? lotId, CancellationToken ct = default);
    Task AddAsync(StockBalance balance, CancellationToken ct = default);
    void Update(StockBalance balance);
}
