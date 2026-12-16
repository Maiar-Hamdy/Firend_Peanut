using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using FriendPeanut.Domain.Common;
using FriendPeanut.Domain.Identity;
using FriendPeanut.Domain.MasterData;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Agriculture;
using FriendPeanut.Domain.Production;
using FriendPeanut.Domain.Finance;
using FriendPeanut.Domain.PurchasesAndSales;

namespace FriendPeanut.Infrastructure;

public class FriendPeanutDbContext : DbContext
{
    public FriendPeanutDbContext(DbContextOptions<FriendPeanutDbContext> options) : base(options) { }

    // Identity
    public DbSet<AppUser> AppUsers => Set<AppUser>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<AuthSession> AuthSessions => Set<AuthSession>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    // Master Data
    public DbSet<Item> Items => Set<Item>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<Lot> Lots => Set<Lot>();

    // Inventory
    public DbSet<StockDocument> StockDocuments => Set<StockDocument>();
    public DbSet<StockBalance> StockBalances => Set<StockBalance>();

    // Agriculture
    public DbSet<AgriSeason> AgriSeasons => Set<AgriSeason>();
    public DbSet<AgriWorkUnit> AgriWorkUnits => Set<AgriWorkUnit>();
    public DbSet<AgriStage> AgriStages => Set<AgriStage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("friend_peanut");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FriendPeanutDbContext).Assembly);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<Entity>())
        {
            if (entry.State == EntityState.Modified)
            {
                entry.Property(nameof(Entity.Version)).CurrentValue = (long)entry.Property(nameof(Entity.Version)).CurrentValue + 1;
            }
        }
        return await base.SaveChangesAsync(cancellationToken);
    }
}
