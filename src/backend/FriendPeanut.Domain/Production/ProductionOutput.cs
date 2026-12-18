using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Production;

public class ProductionOutput : Entity
{
    public Guid ProductionOrderId { get; set; }
    public Guid ItemId { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid? LotId { get; set; }
    public decimal Quantity { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ProductionOutput() { }

    public ProductionOutput(Guid productionOrderId, Guid itemId, Guid warehouseId, Guid? lotId, decimal quantity)
    {
        ProductionOrderId = productionOrderId;
        ItemId = itemId;
        WarehouseId = warehouseId;
        LotId = lotId;
        Quantity = quantity;
        CreatedAt = DateTime.UtcNow;
    }
}
