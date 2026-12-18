using System;

namespace FriendPeanut.Application.Features.Inventory.AdjustStock;

public record AdjustStockCommand(
    Guid ItemId,
    Guid WarehouseId,
    Guid? LotId,
    decimal AdjustmentAmount,
    Guid AdjustedBy,
    string? Reason = null
);
