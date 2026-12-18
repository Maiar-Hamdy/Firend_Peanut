namespace FriendPeanut.Domain.Support;

/// <summary>
/// Durable outbox message (PLT-04; DATA §3 <c>outbox_messages</c>). Written
/// in the same transaction as the business change, published at-least-once
/// by a leased worker. Delivery is a refresh hint, never authoritative data.
/// </summary>
public sealed class OutboxMessage
{
    private OutboxMessage()
    {
    }

    public OutboxMessage(
        Guid id,
        string eventType,
        int schemaVersion,
        string resourceType,
        Guid resourceId,
        string resourceVersion,
        string payloadJson,
        DateTimeOffset occurredAtUtc,
        DateTimeOffset availableAtUtc)
    {
        Id = id;
        EventType = eventType;
        SchemaVersion = schemaVersion;
        ResourceType = resourceType;
        ResourceId = resourceId;
        ResourceVersion = resourceVersion;
        PayloadJson = payloadJson;
        OccurredAtUtc = occurredAtUtc;
        AvailableAtUtc = availableAtUtc;
    }

    public Guid Id { get; private set; }

    public string EventType { get; private set; } = string.Empty;

    public int SchemaVersion { get; private set; }

    public string ResourceType { get; private set; } = string.Empty;

    public Guid ResourceId { get; private set; }

    /// <summary>Aggregate version as decimal string (CONVENTIONS §3).</summary>
    public string ResourceVersion { get; private set; } = string.Empty;

    public string PayloadJson { get; private set; } = string.Empty;

    public DateTimeOffset OccurredAtUtc { get; private set; }

    public DateTimeOffset AvailableAtUtc { get; private set; }

    public DateTimeOffset? LeaseExpiresAtUtc { get; private set; }

    public string? LeaseOwner { get; private set; }

    public int AttemptCount { get; private set; }

    public DateTimeOffset? DeadLetteredAtUtc { get; private set; }

    public bool IsDueAt(DateTimeOffset nowUtc) =>
        DeadLetteredAtUtc is null &&
        AvailableAtUtc <= nowUtc &&
        (LeaseExpiresAtUtc is null || LeaseExpiresAtUtc <= nowUtc);

    public void Claim(string leaseOwner, DateTimeOffset leaseExpiresAtUtc)
    {
        LeaseOwner = leaseOwner;
        LeaseExpiresAtUtc = leaseExpiresAtUtc;
    }

    public void ReleaseLease()
    {
        LeaseOwner = null;
        LeaseExpiresAtUtc = null;
    }

    /// <summary>Records a failed publish attempt with bounded exponential backoff; dead-letters at the attempt cap.</summary>
    public void RecordFailure(DateTimeOffset nowUtc, int maxAttempts)
    {
        AttemptCount++;
        ReleaseLease();
        if (AttemptCount >= maxAttempts)
        {
            DeadLetteredAtUtc = nowUtc;
            return;
        }

        var backoffSeconds = Math.Min(60, 1 << Math.Min(AttemptCount, 6));
        AvailableAtUtc = nowUtc.AddSeconds(backoffSeconds);
    }
}
