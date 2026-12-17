using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Inventory;

public class StockDocumentLine : Entity
{
    public Guid StockDocumentId { get; set; }
    public Guid ItemId { get; set; }
    public decimal Quantity { get; set; }

    public StockDocumentLine() { }

    public StockDocumentLine(Guid stockDocumentId, Guid itemId, decimal quantity)
    {
        StockDocumentId = stockDocumentId;
        ItemId = itemId;
        Quantity = quantity;
    }
}
