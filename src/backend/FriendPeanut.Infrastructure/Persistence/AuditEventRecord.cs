namespace FriendPeanut.Infrastructure.Persistence;

/// <summary>
/// EF entity for the append-only <c>audit_events</c> table (DATA §3).
/// Application code writes rows only through <c>IAuditRecorder</c>; updates
/// and deletes are denied by database privileges, not by convention alone.
/// </summary>
public sealed class AuditEventRecord
{
    private AuditEventRecord()
    {
    }

    public AuditEventRecord(
        Guid id,
        DateTimeOffset occurredAtUtc,
        Guid? actorUserId,
        string action,
        string? target,
        string? traceId)
    {
        Id = id;
        OccurredAtUtc = occurredAtUtc;
        ActorUserId = actorUserId;
        Action = action;
        Target = target;
        TraceId = traceId;
    }

    public Guid Id { get; private set; }

    public DateTimeOffset OccurredAtUtc { get; private set; }

    public Guid? ActorUserId { get; private set; }

    public string Action { get; private set; } = string.Empty;

    public string? Target { get; private set; }

    public string? TraceId { get; private set; }
}
