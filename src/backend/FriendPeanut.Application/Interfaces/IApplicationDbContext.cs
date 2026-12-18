using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using FriendPeanut.Domain.MasterData;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Production;
using FriendPeanut.Domain.Agriculture;
using FriendPeanut.Domain.PurchasesAndSales;
using FriendPeanut.Domain.Finance;

namespace FriendPeanut.Application.Interfaces;

public interface IApplicationDbContext
{
    DbSet<Item> Items { get; }
    DbSet<Warehouse> Warehouses { get; }
    DbSet<Lot> Lots { get; }
    DbSet<CostCenter> CostCenters { get; }
    DbSet<StockCount> StockCounts { get; }
    DbSet<StockDocument> StockDocuments { get; }
    DbSet<ProductionOrder> ProductionOrders { get; }
    DbSet<AgriculturalSeason> AgriculturalSeasons { get; }
    DbSet<AgriculturalCost> AgriculturalCosts { get; }
    DbSet<PurchaseDocument> PurchaseDocuments { get; }
    DbSet<SalesDocument> SalesDocuments { get; }
    DbSet<CashBankAccount> CashBankAccounts { get; }
    DbSet<Expense> Expenses { get; }
    DbSet<JournalEntry> JournalEntries { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
    DbSet<StockBalance> StockBalances { get; }
}

