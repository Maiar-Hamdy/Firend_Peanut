using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.DTOs.Stock;

namespace FriendPeanut.Application.Contracts.Stock;

/// <summary>
/// CONTRACT-002: Stock Facts Provider Interface
/// Handoff to: Mohamed (AI Runtime)
/// 
/// Purpose:
/// - Read-only access to stock facts for AI tools
/// - Source-backed data (no hallucination)
/// - Preserves units, currencies, ownership, pending/denied states
/// - Permission-scoped (user scope enforced)
/// 
/// RED LINES ENFORCED:
/// - No direct database access for the model
/// - No arbitrary SQL/URL
/// - No write tools
/// - All facts are source-backed
/// </summary>
public interface IStockFactsProvider
{
    /// <summary>
    /// Gets current stock balance for an item in a warehouse.
    /// Returns null if no stock exists (not zero).
    /// </summary>
    Task<StockBalanceDto?> GetBalanceAsync(
        Guid itemId,
        Guid warehouseId,
        Guid userId,
        CancellationToken ct);
    
    /// <summary>
    /// Gets stock balances for multiple items (batch query).
    /// </summary>
    Task<IReadOnlyList<StockBalanceDto>> GetBalancesAsync(
        IReadOnlyList<Guid> itemIds,
        Guid warehouseId,
        Guid userId,
        CancellationToken ct);
    
    /// <summary>
    /// Gets ledger history for an item (immutable, source-backed).
    /// </summary>
    Task<IReadOnlyList<StockLedgerEntryDto>> GetLedgerHistoryAsync(
        Guid itemId,
        Guid warehouseId,
        Guid userId,
        int limit,
        CancellationToken ct);
    
    /// <summary>
    /// Gets a stock document with its lines (read-only).
    /// </summary>
    Task<StockDocumentDto?> GetDocumentAsync(
        Guid documentId,
        Guid userId,
        CancellationToken ct);
}