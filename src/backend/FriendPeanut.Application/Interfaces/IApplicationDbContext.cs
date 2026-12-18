using FriendPeanut.Domain.Finance;
using FriendPeanut.Domain.Reports;
using FriendPeanut.Domain.Trade;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Agriculture;
using FriendPeanut.Domain.Identity;
using FriendPeanut.Domain.Production;
using Microsoft.EntityFrameworkCore;

using System;
using System.Threading;
using System.Threading.Tasks;

using FriendPeanut.Domain.MasterData;

using FriendPeanut.Domain.PurchasesAndSales;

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

    // Auto-generated DbSets for Mayar requirements
    DbSet<AccountingTemplate> AccountingTemplates { get; }
    DbSet<NotificationThreshold> NotificationThresholds { get; }
    DbSet<NotificationLog> NotificationLogs { get; }
    DbSet<QuantityDiscrepancyReview> QuantityDiscrepancyReviews { get; }
    DbSet<PartyBalance> PartyBalances { get; }
    DbSet<InventoryLevel> InventoryLevels { get; }
    DbSet<TradeDocument> TradeDocuments { get; }
    DbSet<AgriculturalRecord> AgriculturalRecords { get; }
    DbSet<ContractorStatement> ContractorStatements { get; }
    DbSet<UserResourceScope> UserResourceScopes { get; }
}

