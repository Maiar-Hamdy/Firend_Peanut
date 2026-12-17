using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.MasterData;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Production;
using FriendPeanut.Domain.Agriculture;
using FriendPeanut.Domain.PurchasesAndSales;

namespace FriendPeanut.Application.Common;

public interface IApplicationDbContext
{
    // Master Data
    IQueryable<Item> Items { get; }
    IQueryable<Warehouse> Warehouses { get; }
    IQueryable<Lot> Lots { get; }
    IQueryable<CostCenter> CostCenters { get; }
    
    // Inventory
    IQueryable<StockCount> StockCounts { get; }
    IQueryable<StockDocument> StockDocuments { get; }
    
    // Production
    IQueryable<ProductionOrder> ProductionOrders { get; }
    
    // Agriculture & Finance
    IQueryable<AgriculturalSeason> AgriculturalSeasons { get; }
    IQueryable<AgriculturalCost> AgriculturalCosts { get; }
    IQueryable<PurchaseDocument> PurchaseDocuments { get; }
    IQueryable<SalesDocument> SalesDocuments { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
