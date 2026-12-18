using System;

namespace FriendPeanut.Application.Features.Inventory.FinalizeStockCount;

public record FinalizeStockCountCommand(
    Guid StockCountId,
    Guid FinalizedBy,
    bool GenerateAdjustmentDocument
);
