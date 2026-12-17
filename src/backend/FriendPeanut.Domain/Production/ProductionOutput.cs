using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Production;

public class ProductionOutput : Entity
{
    public Guid ProductionOrderId { get; set; }
    public Guid ItemId { get; set; }
    public decimal Quantity { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Public parameterless constructor
    public ProductionOutput() { }

    // Constructor with parameters
    public ProductionOutput(Guid productionOrderId, Guid itemId, decimal quantity)
    {
        ProductionOrderId = productionOrderId;
        ItemId = itemId;
        Quantity = quantity;
        CreatedAt = DateTime.UtcNow;
    }
}
