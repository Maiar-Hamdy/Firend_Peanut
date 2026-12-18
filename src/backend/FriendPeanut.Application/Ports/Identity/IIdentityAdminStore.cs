using FriendPeanut.Domain.Identity;

namespace FriendPeanut.Application.Ports.Identity;

/// <summary>Persistence operations behind user administration (AUTH-08).</summary>
public interface IIdentityAdminStore
{
    void AddUser(User user);

    Task<int> CountActiveUsersWithProfileAsync(AccessProfile profile, CancellationToken cancellationToken);

    Task AssignProfileRoleAsync(Guid userId, AccessProfile profile, CancellationToken cancellationToken);

    void AddGrant(ResourceGrant grant);

    Task<bool> RemoveGrantAsync(Guid grantId, CancellationToken cancellationToken);
}
