using System;

namespace FriendPeanut.Application.Features.Inventory.ReverseStockDocument;

public record ReverseStockDocumentCommand(Guid OriginalDocumentId, Guid ReversedBy, string Reason);
