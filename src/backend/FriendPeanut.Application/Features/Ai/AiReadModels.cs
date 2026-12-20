using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Ai;

public interface IAiReadStore
{
    Task<IReadOnlyList<PartyBalanceRow>> GetDebtorsAsync(int take, CancellationToken ct);
    Task<IReadOnlyList<PartyBalanceRow>> GetCreditorsAsync(int take, CancellationToken ct);
    Task<PartySummaryRow?> GetPartySummaryByCodeAsync(string partyCode, CancellationToken ct);
    Task<SalesSummaryRow> GetSalesSummaryAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken ct);
    Task<PurchasesSummaryRow> GetPurchasesSummaryAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken ct);
    Task<IReadOnlyList<OverdueInvoiceRow>> GetOverdueInvoicesAsync(DateTime asOfUtc, int take, CancellationToken ct);
    Task<IReadOnlyList<OpenOrderRow>> GetOpenOrdersAsync(int take, CancellationToken ct);
    Task<IReadOnlyList<StockByWarehouseRow>> GetStockByWarehouseAsync(Guid? warehouseId, CancellationToken ct);
    Task<ItemBalanceRow?> GetItemBalanceAsync(Guid itemId, Guid? warehouseId, CancellationToken ct);
    Task<IReadOnlyList<CashBalanceRow>> GetCashBalancesAsync(bool? agriculturalOnly, CancellationToken ct);
    Task<LossSummaryRow> GetLossSummaryAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken ct);
    Task<IReadOnlyList<ContractorDueRow>> GetContractorDuesAsync(int take, CancellationToken ct);
    Task<AgriculturalCashRow> GetAgriCashAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken ct);
    Task<HarvestSummaryRow> GetHarvestSummaryAsync(Guid? seasonId, CancellationToken ct);
}

public interface IAiAuthorization
{
    Task<bool> CanUseAiAsync(Guid userId, CancellationToken ct);
}

public sealed record PartyBalanceRow(Guid PartyId, string PartyCode, string PartyName, decimal Balance, string Currency, DateTime AsOfDate);
public sealed record PartySummaryRow(Guid PartyId, string Code, string Name, string NameAr, string Type, bool IsActive, decimal? Balance, string? Currency, decimal? CreditLimit);
public sealed record SalesSummaryRow(int InvoiceCount, decimal TotalAmount, decimal AllocatedAmount, decimal OutstandingAmount, DateTime? FromUtc, DateTime? ToUtc);
public sealed record PurchasesSummaryRow(int InvoiceCount, decimal TotalAmount, decimal AllocatedAmount, decimal OutstandingAmount, DateTime? FromUtc, DateTime? ToUtc);
public sealed record OverdueInvoiceRow(Guid DocumentId, string DocumentNumber, Guid PartyId, string? PartyName, DateTime DocumentDateUtc, decimal TotalAmount, decimal OutstandingAmount, int DaysPastDue);
public sealed record OpenOrderRow(Guid DocumentId, string DocumentNumber, string Type, string Status, Guid PartyId, DateTime DocumentDateUtc, decimal TotalAmount);
public sealed record StockByWarehouseRow(Guid WarehouseId, string WarehouseName, Guid ItemId, string ItemName, decimal Quantity, string Unit);
public sealed record ItemBalanceRow(Guid ItemId, string? ItemName, decimal OnHandQuantity, decimal ReservedQuantity, decimal AvailableQuantity, string Unit, int LocationCount);
public sealed record CashBalanceRow(Guid AccountId, string Code, string Name, string Kind, bool IsAgricultural, decimal PostedTotal, string Currency);
public sealed record LossSummaryRow(decimal TotalLossAmount, int LossCount, DateTime? FromUtc, DateTime? ToUtc, string Source);
public sealed record ContractorDueRow(Guid ContractorId, Guid StatementId, decimal TotalWorkValue, decimal TotalPaid, decimal DueAmount);
public sealed record AgriculturalCashRow(decimal TotalAgriculturalExpenses, int ExpenseCount, DateTime? FromUtc, DateTime? ToUtc);
public sealed record HarvestSummaryRow(int RecordCount, decimal TotalQuantity, IReadOnlyList<HarvestSeasonRow> BySeason);
public sealed record HarvestSeasonRow(string Season, decimal TotalQuantity, string Unit, int RecordCount);
