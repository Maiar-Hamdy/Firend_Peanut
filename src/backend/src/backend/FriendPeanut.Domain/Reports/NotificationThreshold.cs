using FriendPeanut.Domain.Common;
using System;

namespace FriendPeanut.Domain.Reports;

public class NotificationThreshold : AggregateRoot
{
    public string RuleName { get; private set; } = null!;
    public string ResourceType { get; private set; } = null!;
    public decimal ThresholdValue { get; private set; }
    public int FloodPreventionWindowMinutes { get; private set; }
    public bool IsActive { get; private set; }

    private NotificationThreshold() { }
    public NotificationThreshold(Guid id, string ruleName, string resourceType, decimal thresholdValue, int floodWindow) : base(id)
    {
        RuleName = ruleName; ResourceType = resourceType; ThresholdValue = thresholdValue;
        FloodPreventionWindowMinutes = floodWindow; IsActive = true;
    }
}

public class NotificationLog : AggregateRoot
{
    public string RuleName { get; private set; } = null!;
    public Guid ResourceId { get; private set; }
    public Guid RecipientId { get; private set; }
    public decimal TriggerValue { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    private NotificationLog() { }
    public NotificationLog(Guid id, string ruleName, Guid resourceId, Guid recipientId, decimal triggerValue) : base(id)
    {
        RuleName = ruleName; ResourceId = resourceId; RecipientId = recipientId;
        TriggerValue = triggerValue; CreatedAtUtc = DateTime.UtcNow;
    }
}
