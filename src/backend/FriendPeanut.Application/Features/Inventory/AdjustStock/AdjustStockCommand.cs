using System;

namespace FriendPeanut.Application.Features.Inventory.AdjustStock;

public record AdjustStockCommand(
    Guid ItemId,
    Guid LotId,
    Guid WarehouseId,
    decimal QuantityDelta,
    string Reason,
    bool AllowNegative,
    Guid CreatedBy
);
