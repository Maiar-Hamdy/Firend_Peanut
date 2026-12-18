using System;

namespace FriendPeanut.Application.Features.Inventory.ReturnStock;

public record ReturnStockCommand(
    Guid OriginalDocumentId,
    Guid ItemId,
    Guid LotId,
    decimal QuantityBase,
    string Reason,
    Guid ReturnedBy
);
