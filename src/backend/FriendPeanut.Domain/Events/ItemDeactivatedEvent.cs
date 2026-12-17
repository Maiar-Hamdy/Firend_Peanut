using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Events;

public class ItemDeactivatedEvent : IDomainEvent
{
    public Guid EventId { get; }
    public DateTimeOffset OccurredAt { get; }
    public Guid ItemId { get; }
    public string ItemCode { get; }
    public Guid DeactivatedBy { get; }

    public ItemDeactivatedEvent(Guid itemId, string itemCode, Guid deactivatedBy)
    {
        EventId = Guid.NewGuid();
        OccurredAt = DateTimeOffset.UtcNow;
        ItemId = itemId;
        ItemCode = itemCode;
        DeactivatedBy = deactivatedBy;
    }
}
