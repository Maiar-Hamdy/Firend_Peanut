namespace FriendPeanut.Application.Ports.Identity;

/// <summary>
/// One append-only security audit record (DATA §3 <c>audit_events</c>).
/// Carries no secrets by construction: no password, OTP, token, or proof
/// field exists on this type.
/// </summary>
public sealed record SecurityAuditEvent(
    DateTimeOffset OccurredAtUtc,
    Guid? ActorUserId,
    string Action,
    string? Target,
    string? TraceId);
