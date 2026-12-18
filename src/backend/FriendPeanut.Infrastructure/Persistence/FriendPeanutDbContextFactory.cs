using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FriendPeanut.Infrastructure.Persistence;

/// <summary>
/// Design-time factory used only by EF tooling (migration generation).
/// Contains no credentials and never connects: model building is offline.
/// Runtime registration always uses the configured connection string.
/// </summary>
public sealed class FriendPeanutDbContextFactory : IDesignTimeDbContextFactory<FriendPeanutDbContext>
{
    public FriendPeanutDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<FriendPeanutDbContext>();
        optionsBuilder.UseNpgsql("Host=localhost;Database=friendpeanut_design_time");
        return new FriendPeanutDbContext(optionsBuilder.Options);
    }
}
