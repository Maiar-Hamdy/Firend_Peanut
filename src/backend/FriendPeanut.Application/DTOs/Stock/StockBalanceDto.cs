using System;

namespace FriendPeanut.Application.DTOs.Stock;

/// <summary>
/// DTO-001: Stock Balance DTO for UI consumption
/// 
/// RED LINE ENFORCED:
/// - All decimal quantities are serialized as STRINGS (e.g., "0.750")
/// - No rounding to integers (0.750 L stays 0.750 L)
/// - Preserves 4 decimal places per Team Guide §04 data contracts
/// </summary>
public record StockBalanceDto(
    string ItemId,
    string ItemCode,
    string ItemName,
    string WarehouseId,
    string WarehouseName,
    string QuantityOnHand,      // Decimal as string: "100.000"
    string QuantityReserved,    // Decimal as string: "10.000"
    string QuantityAvailable,   // Decimal as string: "90.000"
    string UnitCode,
    string UnitName,
    string LastUpdatedUtc       // ISO-8601 UTC
);