using System;

namespace FriendPeanut.Application.DTOs.Stock;

/// <summary>
/// DTO-003: Stock Ledger Entry DTO
/// 
/// RED LINE ENFORCED:
/// - Ledger entries are IMMUTABLE (read-only in UI)
/// - Reversals appear as separate entries with ReversalOfEntryId
/// - Posted history is NEVER modified
/// </summary>
public record StockLedgerEntryDto(
    string Id,
    string ItemId,
    string ItemCode,
    string WarehouseId,
    string WarehouseName,
    string StockDocumentId,
    string DocumentNumber,
    string MovementType,        // "In" | "Out"
    string Quantity,            // Decimal as string: "100.000"
    string? UnitCost,
    string PostedAtUtc,         // ISO-8601 UTC
    string PostedByUserId,
    string? ReversalOfEntryId,  // Non-null if this is a reversal
    string? ReversalReason,
    string Reference
);