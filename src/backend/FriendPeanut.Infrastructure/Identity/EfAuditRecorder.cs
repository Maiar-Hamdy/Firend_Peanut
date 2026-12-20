using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Infrastructure.Persistence;

namespace FriendPeanut.Infrastructure.Identity;

/// <summary>Appends security audit rows to the protected audit store.</summary>
public sealed class EfAuditRecorder(FriendPeanutDbContext db) : IAuditRecorder
{
    public void Record(SecurityAuditEvent auditEvent) => db.Set<AuditEventRecord>().Add(
        new AuditEventRecord(
            Guid.NewGuid(),
            auditEvent.OccurredAtUtc,
            auditEvent.ActorUserId,
            auditEvent.Action,
            auditEvent.Target,
            auditEvent.TraceId));
}
