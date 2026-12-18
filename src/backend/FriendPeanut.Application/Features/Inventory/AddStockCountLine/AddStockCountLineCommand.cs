using System;

namespace FriendPeanut.Application.Features.Inventory.AddStockCountLine;

public record AddStockCountLineCommand(Guid StockCountId, Guid ItemId, decimal CountedQuantity);
