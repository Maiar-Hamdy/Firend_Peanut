using FriendPeanut.Application.Ports.Identity;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Infrastructure.Persistence;

/// <summary>EF-backed readiness probe: true only when the configured database answers.</summary>
public sealed class DatabaseReadinessCheck(FriendPeanutDbContext dbContext) : IDatabaseReadinessCheck
{
    public Task<bool> CanConnectAsync(CancellationToken cancellationToken) =>
        dbContext.Database.CanConnectAsync(cancellationToken);
}
