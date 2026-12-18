using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Inventory;

namespace FriendPeanut.Domain.Repositories
{
    public interface IStockRepository
    {
        Task<StockDocument?> GetByIdWithLinesAsync(Guid documentId, CancellationToken ct);
        Task<decimal> GetBalanceAsync(Guid itemId, Guid warehouseId, string lotNumber, CancellationToken ct);
        Task AddAsync(StockDocument document, CancellationToken ct);
        Task UpdateAsync(StockDocument document, CancellationToken ct);
        Task AddLedgerEntryAsync(StockLedgerEntry entry, CancellationToken ct);
        Task<bool> HasReversalAsync(Guid originalDocumentId, CancellationToken ct);
    }
}
