using System;
using System.Collections.Generic;
using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Common.Exceptions;

namespace FriendPeanut.Domain.Inventory;

public enum StockCountStatus { Draft, InProgress, Completed, Cancelled }

public class StockCountLine : Entity
{
    public Guid StockCountId { get; private set; }
    public Guid ItemId { get; private set; }
    public decimal CountedQuantity { get; private set; }
    public DateTime RecordedAtUtc { get; private set; }

    private StockCountLine() { }

    public StockCountLine(Guid id, Guid stockCountId, Guid itemId, decimal countedQuantity) : base(id)
    {
        if (itemId == Guid.Empty)
            throw new DomainException("ItemId is required.");
        if (countedQuantity < 0)
            throw new DomainException("CountedQuantity cannot be negative.");

        StockCountId = stockCountId;
        ItemId = itemId;
        CountedQuantity = countedQuantity;
        RecordedAtUtc = DateTime.UtcNow;
    }
}

public class StockCount : AggregateRoot
{
    public Guid WarehouseId { get; set; }
    public DateTime CountDate { get; set; }
    public StockCountStatus Status { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public virtual ICollection<StockCountLine> Lines { get; set; } = new List<StockCountLine>();

    public StockCount() { }
    public StockCount(Guid id) : base(id) { }

    public StockCountLine AddLine(Guid itemId, decimal countedQuantity)
    {
        if (Status == StockCountStatus.Completed || Status == StockCountStatus.Cancelled)
            throw new DomainException($"Cannot add lines to a stock count in status '{Status}'.");

        var line = new StockCountLine(Guid.NewGuid(), Id, itemId, countedQuantity);
        Lines.Add(line);
        if (Status == StockCountStatus.Draft)
            Status = StockCountStatus.InProgress;
        return line;
    }

    public void Complete()
    {
        if (Status == StockCountStatus.Completed)
            throw new DomainException("Stock count is already completed.");
        if (Status == StockCountStatus.Cancelled)
            throw new DomainException("Cancelled stock count cannot be completed.");
        Status = StockCountStatus.Completed;
    }
}
