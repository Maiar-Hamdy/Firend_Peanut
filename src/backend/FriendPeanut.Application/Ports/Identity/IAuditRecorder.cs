namespace FriendPeanut.Application.Ports.Identity;

/// <summary>Appends to the protected audit store within the current unit of work.</summary>
public interface IAuditRecorder
{
    void Record(SecurityAuditEvent auditEvent);
}
