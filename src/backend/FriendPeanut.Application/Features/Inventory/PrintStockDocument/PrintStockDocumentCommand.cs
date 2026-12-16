using System;

namespace FriendPeanut.Application.Features.Inventory.PrintStockDocument;

public record PrintStockDocumentCommand(Guid DocumentId, string Format);
