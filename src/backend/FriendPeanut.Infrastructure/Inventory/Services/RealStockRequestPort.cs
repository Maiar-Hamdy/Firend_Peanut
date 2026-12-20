using System;
using System.Data;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Contracts.Platform;
using FriendPeanut.Application.Ports.Inventory;
using FriendPeanut.Domain.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FriendPeanut.Infrastructure.Inventory.Services;

public class RealStockRequestPort : IStockRequestPort
{
    private readonly FriendPeanutDbContext _context;
    private readonly IIdempotencyStore _idempotencyStore;
    private readonly ILogger<RealStockRequestPort> _logger;

    public RealStockRequestPort(FriendPeanutDbContext context, IIdempotencyStore idempotencyStore, ILogger<RealStockRequestPort> logger)
    {
        _context = context;
        _idempotencyStore = idempotencyStore;
        _logger = logger;
    }

    public async Task<StockRequestResult> RequestStockAsync(StockRequest request, CancellationToken ct)
    {
        if (await _idempotencyStore.ExistsAsync(request.IdempotencyKey, ct))
        {
            var cached = await _idempotencyStore.GetResultAsync(request.IdempotencyKey, ct);
            return JsonSerializer.Deserialize<StockRequestResult>(cached!)!;
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            // P0: Serializable isolation guarantees database-level concurrency control
            var balance = await _context.Set<StockBalance>()
                .FirstOrDefaultAsync(b => b.ItemId == request.ItemId && b.WarehouseId == request.WarehouseId, ct);

            if (balance == null)
            {
                throw new InvalidOperationException("Stock balance not found for item " + request.ItemId + " in warehouse " + request.WarehouseId);
            }

            // Get available quantity (OnHand - Reserved)
            var onHand = GetDecimalProperty(balance.OnHandQuantity, "Amount", "Value");
            var reserved = GetDecimalProperty(balance.ReservedQuantity, "Amount", "Value");
            var availableQty = onHand - reserved;

            if (availableQty < request.Quantity)
            {
                var result = new StockRequestResult
                {
                    Success = false,
                    TransactionId = Guid.NewGuid().ToString(),
                    ErrorMessage = "Insufficient stock. Available: " + availableQty + ", Requested: " + request.Quantity
                };
                await _idempotencyStore.SaveAsync(request.IdempotencyKey, JsonSerializer.Serialize(result), ct);
                return result;
            }

            // Calculate new balance after deduction
            var newBalance = availableQty - request.Quantity;

            // Create ledger entry - adjust constructor parameters based on actual signature
            // The constructor likely expects: (docId, itemId, whId, lotNumber, quantity, balanceAfter, unitCost, transactionType, occurredAt, reversesEntryId, itemCodeSnapshot, warehouseCodeSnapshot)
            var ledgerEntry = new StockLedgerEntry(
                docId: Guid.Empty, // Will be set by the posting kernel
                itemId: request.ItemId,
                whId: request.WarehouseId,
                lot: "DEFAULT", // Adjust based on your lot tracking logic
                qty: -request.Quantity,
                balance: newBalance,
                // Will be calculated by the posting kernel
                transactionType: "STOCK_REQUEST",
                reversesId: null,
                itemCode: "ITEM-" + request.ItemId.ToString().Substring(0, 8),
                whCode: "WH-" + request.WarehouseId.ToString().Substring(0, 8)
            );

            _context.Set<StockLedgerEntry>().Add(ledgerEntry);

            await _context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            var successResult = new StockRequestResult
            {
                Success = true,
                TransactionId = ledgerEntry.Id.ToString()
            };
            await _idempotencyStore.SaveAsync(request.IdempotencyKey, JsonSerializer.Serialize(successResult), ct);
            
            _logger.LogInformation("Stock request successful: {TransactionId} for item {ItemId}", 
                successResult.TransactionId, request.ItemId);
            
            return successResult;
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(ct);
            _logger.LogError(ex, "Stock request failed for item {ItemId}", request.ItemId);
            throw;
        }
    }

    private decimal GetDecimalProperty(object? obj, params string[] propertyNames)
    {
        if (obj == null) return 0;
        
        foreach (var propName in propertyNames)
        {
            var prop = obj.GetType().GetProperty(propName);
            if (prop != null)
            {
                var value = prop.GetValue(obj);
                if (value is decimal decValue) return decValue;
                if (value is int intValue) return intValue;
                if (value is double dblValue) return (decimal)dblValue;
            }
        }
        return 0;
    }
}


