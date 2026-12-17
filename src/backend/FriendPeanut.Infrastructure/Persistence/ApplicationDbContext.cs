using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.MasterData;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Production;
using FriendPeanut.Domain.Agriculture;
using FriendPeanut.Domain.PurchasesAndSales;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext, IApplicationDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    // Master Data - DbSet<T> implements IQueryable<T>
    public DbSet<Item> Items { get; set; }
    public DbSet<Warehouse> Warehouses { get; set; }
    public DbSet<Lot> Lots { get; set; }
    public DbSet<CostCenter> CostCenters { get; set; }
    
    // Inventory
    public DbSet<StockCount> StockCounts { get; set; }
    public DbSet<StockDocument> StockDocuments { get; set; }
    
    // Production
    public DbSet<ProductionOrder> ProductionOrders { get; set; }
    
    // Agriculture & Finance
    public DbSet<AgriculturalSeason> AgriculturalSeasons { get; set; }
    public DbSet<AgriculturalCost> AgriculturalCosts { get; set; }
    public DbSet<PurchaseDocument> PurchaseDocuments { get; set; }
    public DbSet<SalesDocument> SalesDocuments { get; set; }

    // Explicit interface implementation for IQueryable<T>
    IQueryable<Item> IApplicationDbContext.Items => Items;
    IQueryable<Warehouse> IApplicationDbContext.Warehouses => Warehouses;
    IQueryable<Lot> IApplicationDbContext.Lots => Lots;
    IQueryable<CostCenter> IApplicationDbContext.CostCenters => CostCenters;
    IQueryable<StockCount> IApplicationDbContext.StockCounts => StockCounts;
    IQueryable<StockDocument> IApplicationDbContext.StockDocuments => StockDocuments;
    IQueryable<ProductionOrder> IApplicationDbContext.ProductionOrders => ProductionOrders;
    IQueryable<AgriculturalSeason> IApplicationDbContext.AgriculturalSeasons => AgriculturalSeasons;
    IQueryable<AgriculturalCost> IApplicationDbContext.AgriculturalCosts => AgriculturalCosts;
    IQueryable<PurchaseDocument> IApplicationDbContext.PurchaseDocuments => PurchaseDocuments;
    IQueryable<SalesDocument> IApplicationDbContext.SalesDocuments => SalesDocuments;

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return base.SaveChangesAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
