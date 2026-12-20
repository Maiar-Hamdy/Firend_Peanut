using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Events;

/// <summary>
/// Domain event raised when a stock balance changes.
/// Used for audit trails, notifications, and triggering other business processes.
/// </summary>
public class StockBalanceChangedEvent : IDomainEvent
{
    public Guid EventId { get; }
    public DateTimeOffset OccurredAt { get; }
    public Guid ItemId { get; }
    public Guid WarehouseId { get; }
    public Guid? LotId { get; }
    public decimal PreviousQuantity { get; }
    public decimal NewQuantity { get; }
    public decimal ChangeAmount { get; }
    public string Reason { get; }
    public Guid ChangedBy { get; }

    public StockBalanceChangedEvent(
        Guid itemId, Guid warehouseId, Guid? lotId,
        decimal previousQuantity, decimal newQuantity,
        string reason, Guid changedBy)
    {
        EventId = Guid.NewGuid();
        OccurredAt = DateTimeOffset.UtcNow;
        ItemId = itemId;
        WarehouseId = warehouseId;
        LotId = lotId;
        PreviousQuantity = previousQuantity;
        NewQuantity = newQuantity;
        ChangeAmount = newQuantity - previousQuantity;
        Reason = reason;
        ChangedBy = changedBy;
    }
}
