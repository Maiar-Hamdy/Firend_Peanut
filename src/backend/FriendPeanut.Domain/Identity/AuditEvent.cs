using System;
using FriendPeanut.Domain.Common;

namespace FriendPeanut.Domain.Identity;

public class AuditEvent : AggregateRoot
{
    public string EventType { get; private set; } = null!;
    public string EntityType { get; private set; } = null!;
    public string EntityId { get; private set; } = null!;
    public string? OldValues { get; private set; }
    public string? NewValues { get; private set; }
    public DateTime Timestamp { get; private set; }
    public string? UserId { get; private set; }
    public string? UserName { get; private set; }

    private AuditEvent() { }

    public AuditEvent(Guid id, string eventType, string entityType, string entityId, DateTime timestamp) : base(id)
    {
        EventType = eventType;
        EntityType = entityType;
        EntityId = entityId;
        Timestamp = timestamp;
    }

    public void SetValues(string? oldValues, string? newValues)
    {
        OldValues = oldValues;
        NewValues = newValues;
    }

    public void SetUser(string? userId, string? userName)
    {
        UserId = userId;
        UserName = userName;
    }
}
