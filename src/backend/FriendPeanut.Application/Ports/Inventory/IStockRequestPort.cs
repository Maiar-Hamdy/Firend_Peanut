using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Ports.Inventory;

public class StockRequest
{
    public required string IdempotencyKey { get; init; }
    public required Guid ItemId { get; init; }
    public required Guid WarehouseId { get; init; }
    public decimal Quantity { get; init; }
    public required string Reason { get; init; }
}

public class StockRequestResult
{
    public bool Success { get; init; }
    public required string TransactionId { get; init; }
    public string? ErrorMessage { get; init; }
}

public interface IStockRequestPort
{
    Task<StockRequestResult> RequestStockAsync(StockRequest request, CancellationToken ct);
}
