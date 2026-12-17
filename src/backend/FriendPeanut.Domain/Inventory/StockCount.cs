using System;
using System.Collections.Generic;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Inventory;

public enum StockCountStatus { Draft, InProgress, Completed, Cancelled }

public class StockCount : AggregateRoot
{
    public Guid WarehouseId { get; set; }
    public DateTime CountDate { get; set; }
    public StockCountStatus Status { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
