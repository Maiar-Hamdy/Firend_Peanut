using FriendPeanut.Domain.Inventory;
namespace FriendPeanut.Domain.Abstractions;
public interface IStockBalanceRepository : IRepository<StockBalance> {
    Task<StockBalance?> GetByItemWarehouseLotAsync(Guid itemId, Guid warehouseId, Guid lotId, CancellationToken cancellationToken = default);
    Task LockBalanceForUpdateAsync(Guid itemId, Guid warehouseId, Guid lotId, CancellationToken cancellationToken = default);
}
