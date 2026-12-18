using System;
using System.Collections.Generic;

namespace FriendPeanut.Application.DTOs.Stock;

/// <summary>
/// DTO-002: Stock Document DTO for UI consumption
/// Status flow: Draft → Submitted → Approved → Posted → (Reversed/Cancelled)
/// </summary>
public record StockDocumentDto(
    string Id,
    string DocumentNumber,
    string DocumentType,        // "Receipt" | "Issue" | "Transfer" | "Adjustment"
    string Status,              // "Draft" | "Submitted" | "Approved" | "Posted" | "Rejected" | "Cancelled"
    string WarehouseId,
    string WarehouseName,
    string DocumentDateUtc,     // ISO-8601 UTC
    IReadOnlyList<StockDocumentLineDto> Lines,
    string CreatedAtUtc,
    string CreatedByUserId,
    string? SubmittedAtUtc,
    string? ApprovedAtUtc,
    string? PostedAtUtc,
    string? RejectionReason,
    string? ReversalReason
);

public record StockDocumentLineDto(
    string Id,
    string ItemId,
    string ItemCode,
    string ItemName,
    string UnitId,
    string UnitCode,
    string Quantity,            // Decimal as string: "100.000"
    string? UnitCost,           // Decimal as string: "10.500"
    string? LotId,
    int LineNumber,
    string? Notes
);