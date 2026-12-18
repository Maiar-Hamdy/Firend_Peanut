using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Contracts.Stock;

/// <summary>
/// CONTRACT-001: Stock Posting Kernel Interface
/// Handoff to: Mayar (Finance)
/// 
/// Purpose:
/// - The ONLY way to mutate stock balances
/// - All changes flow through atomic transactions
/// - Ledger entries are immutable
/// - Reversals create linked entries (never modify originals)
/// 
/// RED LINES ENFORCED:
/// - No direct balance modification
/// - No issue > available (even if receipt exists in same operation)
/// - No modifying/deleting posted history
/// - Decimal precision preserved (0.750 L stays 0.750 L)
/// 
/// Integration Pattern for Mayar:
/// Mayar's financial participant can be invoked within the same
/// transaction scope as stock posting, ensuring atomic trade-stock-finance.
/// </summary>
public interface IStockPostingKernel
{
    /// <summary>
    /// Posts an approved stock document atomically.
    /// Creates immutable ledger entries and updates balances.
    /// </summary>
    /// <param name="documentId">The approved document to post</param>
    /// <param name="postedBy">User ID performing the action</param>
    /// <param name="idempotencyKey">Idempotency key (per Team Guide §04)</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>Posting result with ledger entry IDs</returns>
    Task<StockPostingResult> PostDocumentAsync(
        Guid documentId,
        Guid postedBy,
        string idempotencyKey,
        CancellationToken ct);
    
    /// <summary>
    /// Reverses a posted stock document.
    /// Creates new linked reversal entries (originals remain unchanged).
    /// </summary>
    Task<StockPostingResult> ReverseDocumentAsync(
        Guid documentId,
        Guid reversedBy,
        string reason,
        string idempotencyKey,
        CancellationToken ct);
}

/// <summary>
/// Result of a stock posting operation
/// </summary>
public record StockPostingResult(
    string DocumentId,
    string Status,
    IReadOnlyList<string> LedgerEntryIds,
    string PostedAtUtc,
    string IdempotencyKey
);