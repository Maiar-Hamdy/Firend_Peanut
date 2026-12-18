namespace FriendPeanut.Application.Ports.Identity;

/// <summary>Database reachability probe for readiness checks (OPS-03). Implemented in Infrastructure; the Api never touches EF types.</summary>
public interface IDatabaseReadinessCheck
{
    Task<bool> CanConnectAsync(CancellationToken cancellationToken);
}
