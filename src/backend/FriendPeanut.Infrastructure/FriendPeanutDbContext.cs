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

namespace FriendPeanut.Infrastructure;

public class FriendPeanutDbContext : DbContext
{
    public FriendPeanutDbContext(DbContextOptions<FriendPeanutDbContext> options) : base(options) { }

    // Identity
    public DbSet<AppUser> AppUsers => Set<AppUser>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<AuthSession> AuthSessions => Set<AuthSession>();

    // Master Data
    public DbSet<Unit> Units => Set<Unit>();
    public DbSet<ItemCategory> ItemCategories => Set<ItemCategory>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<CostCenter> CostCenters => Set<CostCenter>();
    public DbSet<Lot> Lots => Set<Lot>();

    // Inventory
    public DbSet<StockDocument> StockDocuments => Set<StockDocument>();
    public DbSet<StockBalance> StockBalances => Set<StockBalance>();

    // Agriculture
    public DbSet<AgriSeason> AgriSeasons => Set<AgriSeason>();
    public DbSet<AgriWorkUnit> AgriWorkUnits => Set<AgriWorkUnit>();
    public DbSet<AgriStage> AgriStages => Set<AgriStage>();
    public DbSet<HarvestReceipt> HarvestReceipts => Set<HarvestReceipt>();

    // Production
    public DbSet<ProductionOrder> ProductionOrders => Set<ProductionOrder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("friend_peanut");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FriendPeanutDbContext).Assembly);

        // Prevent shadow properties for many-to-many relationships
        modelBuilder.Entity<UserRole>().HasKey(ur => new { ur.UserId, ur.RoleId });
        modelBuilder.Entity<RolePermission>().HasKey(rp => new { rp.RoleId, rp.PermissionId });
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<Entity>())
        {
            if (entry.State == EntityState.Modified)
            {
                entry.Property(nameof(Entity.Version)).CurrentValue = ((long?)entry.Property(nameof(Entity.Version)).CurrentValue ?? 0) + 1;;
            }
        }
        return await base.SaveChangesAsync(cancellationToken);
    }
}




