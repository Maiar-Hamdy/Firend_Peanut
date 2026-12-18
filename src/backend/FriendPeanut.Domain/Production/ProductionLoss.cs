using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Production;

public class ProductionLoss : AggregateRoot
{
    public Guid ProductionOrderId { get; set; }
    public Guid ItemId { get; set; }
    public decimal Quantity { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
}
