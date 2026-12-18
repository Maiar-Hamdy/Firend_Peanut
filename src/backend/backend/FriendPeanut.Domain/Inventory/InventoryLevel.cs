using FriendPeanut.Domain.Common;
using System;

namespace FriendPeanut.Domain.Inventory;

public class InventoryLevel : AggregateRoot
{
    public Guid WarehouseId { get; private set; }
    public Guid ItemId { get; private set; }
    public decimal Quantity { get; private set; }
    public string Unit { get; private set; } = null!;

    private InventoryLevel() { }
    public InventoryLevel(Guid id, Guid warehouseId, Guid itemId, decimal quantity, string unit) : base(id)
    {
        WarehouseId = warehouseId; ItemId = itemId; Quantity = quantity; Unit = unit;
    }
}
