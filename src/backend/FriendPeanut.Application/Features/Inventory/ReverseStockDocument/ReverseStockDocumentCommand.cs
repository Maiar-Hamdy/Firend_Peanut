using System;

namespace FriendPeanut.Application.Features.Inventory.ReverseStockDocument;

public record ReverseStockDocumentCommand(
    Guid OriginalDocumentId,
    string Reason,
    Guid ReversedBy
);
