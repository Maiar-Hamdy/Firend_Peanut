using FriendPeanut.Domain.Identity;

namespace FriendPeanut.Domain.Abstractions;

public interface ISessionRepository : IRepository<AuthSession>
{
    Task<AuthSession?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);
    Task RevokeAllUserSessionsAsync(Guid userId, CancellationToken cancellationToken = default);
}
