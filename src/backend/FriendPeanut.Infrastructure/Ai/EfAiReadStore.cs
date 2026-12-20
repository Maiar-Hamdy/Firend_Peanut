using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Features.Ai;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Finance;
using FriendPeanut.Domain.Trade;
using FriendPeanut.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Infrastructure.Ai;

public sealed class AiAuthorization : IAiAuthorization
{
    private readonly IAuthorizationStore _authorizationStore;
    private readonly IUserAccountStore _userAccountStore;

    public AiAuthorization(IAuthorizationStore authorizationStore, IUserAccountStore userAccountStore)
    {
        _authorizationStore = authorizationStore;
        _userAccountStore = userAccountStore;
    }

    public async Task<bool> CanUseAiAsync(Guid userId, CancellationToken ct)
    {
        if (userId == Guid.Empty) return false;
        var user = await _userAccountStore.FindByIdAsync(userId, ct);
        if (user is null) return false;
        if (!user.IsActive) return false;

        var roleIds = await _authorizationStore.GetRoleIdsAsync(userId, ct);
        var unrestricted = await _authorizationStore.GetUnrestrictedPermissionNamesAsync(userId, roleIds, ct);
        if (unrestricted.Contains(PermissionCatalog.AiUse, StringComparer.Ordinal)) return true;

        var grants = await _authorizationStore.GetGrantsAsync(userId, roleIds, ct);
        return grants.Any(g => string.Equals(g.PermissionName, PermissionCatalog.AiUse, StringComparison.Ordinal));
    }
}

public sealed class EfAiReadStore : IAiReadStore
{
    private readonly FriendPeanutDbContext _db;

    public EfAiReadStore(FriendPeanutDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<PartyBalanceRow>> GetDebtorsAsync(int take, CancellationToken ct)
    {
        var q =
            from pb in _db.PartyBalances.AsNoTracking()
            join p in _db.Parties.AsNoTracking() on pb.PartyId equals p.Id into parties
            from p in parties.DefaultIfEmpty()
            where pb.Balance > 0
            orderby pb.Balance descending
            select new PartyBalanceRow(pb.PartyId, p != null ? p.Code : "", p != null ? p.Name : "(unknown)", pb.Balance, pb.Currency, pb.AsOfDate);
        return await q.Take(take).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<PartyBalanceRow>> GetCreditorsAsync(int take, CancellationToken ct)
    {
        var q =
            from pb in _db.PartyBalances.AsNoTracking()
            join p in _db.Parties.AsNoTracking() on pb.PartyId equals p.Id into parties
            from p in parties.DefaultIfEmpty()
            where pb.Balance < 0
            orderby pb.Balance ascending
            select new PartyBalanceRow(pb.PartyId, p != null ? p.Code : "", p != null ? p.Name : "(unknown)", pb.Balance, pb.Currency, pb.AsOfDate);
        return await q.Take(take).ToListAsync(ct);
    }

    public async Task<PartySummaryRow?> GetPartySummaryByCodeAsync(string partyCode, CancellationToken ct)
    {
        var normalized = partyCode.Trim().ToUpperInvariant();
        var party = await _db.Parties.AsNoTracking()
            .Where(p => p.Code.ToUpper() == normalized)
            .Select(p => new { p.Id, p.Code, p.Name, p.NameAr, Type = p.Type.ToString(), p.IsActive })
            .FirstOrDefaultAsync(ct);
        if (party is null) return null;

        var bal = await _db.PartyBalances.AsNoTracking()
            .Where(b => b.PartyId == party.Id)
            .OrderByDescending(b => b.AsOfDate)
            .Select(b => new { b.Balance, b.Currency })
            .FirstOrDefaultAsync(ct);

        var profile = await _db.PartyFinancialProfiles.AsNoTracking()
            .Where(p => p.PartyId == party.Id)
            .Select(p => new { p.CreditLimit })
            .FirstOrDefaultAsync(ct);

        return new PartySummaryRow(party.Id, party.Code, party.Name, party.NameAr, party.Type, party.IsActive, bal?.Balance, bal?.Currency, profile?.CreditLimit);
    }

    public async Task<SalesSummaryRow> GetSalesSummaryAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken ct)
    {
        var q = _db.TradeDocuments.AsNoTracking().Where(d => d.Type == TradeDocumentType.SalesInvoice);
        if (fromUtc.HasValue) q = q.Where(d => d.DocumentDateUtc >= fromUtc.Value);
        if (toUtc.HasValue) q = q.Where(d => d.DocumentDateUtc <= toUtc.Value);
        var rows = await q.Select(d => new { d.TotalAmount, d.AllocatedAmount }).ToListAsync(ct);
        var total = rows.Sum(x => x.TotalAmount);
        var allocated = rows.Sum(x => x.AllocatedAmount);
        return new SalesSummaryRow(rows.Count, total, allocated, total - allocated, fromUtc, toUtc);
    }

    public async Task<PurchasesSummaryRow> GetPurchasesSummaryAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken ct)
    {
        var q = _db.TradeDocuments.AsNoTracking().Where(d => d.Type == TradeDocumentType.PurchaseInvoice);
        if (fromUtc.HasValue) q = q.Where(d => d.DocumentDateUtc >= fromUtc.Value);
        if (toUtc.HasValue) q = q.Where(d => d.DocumentDateUtc <= toUtc.Value);
        var rows = await q.Select(d => new { d.TotalAmount, d.AllocatedAmount }).ToListAsync(ct);
        var total = rows.Sum(x => x.TotalAmount);
        var allocated = rows.Sum(x => x.AllocatedAmount);
        return new PurchasesSummaryRow(rows.Count, total, allocated, total - allocated, fromUtc, toUtc);
    }

    public async Task<IReadOnlyList<OverdueInvoiceRow>> GetOverdueInvoicesAsync(DateTime asOfUtc, int take, CancellationToken ct)
    {
        var q =
            from d in _db.TradeDocuments.AsNoTracking()
            join p in _db.Parties.AsNoTracking() on d.PartyId equals p.Id into parties
            from p in parties.DefaultIfEmpty()
            where d.Type == TradeDocumentType.SalesInvoice
                  && d.Status == TradeDocumentStatus.Posted
                  && d.DocumentDateUtc < asOfUtc
                  && (d.TotalAmount - d.AllocatedAmount) > 0
            orderby d.DocumentDateUtc ascending
            select new
            {
                d.Id,
                d.DocumentNumber,
                d.PartyId,
                PartyName = p != null ? p.Name : null,
                d.DocumentDateUtc,
                d.TotalAmount,
                Outstanding = d.TotalAmount - d.AllocatedAmount
            };
        var rows = await q.Take(take).ToListAsync(ct);
        return rows.Select(r => new OverdueInvoiceRow(r.Id, r.DocumentNumber, r.PartyId, r.PartyName, r.DocumentDateUtc, r.TotalAmount, r.Outstanding, Math.Max(0, (int)(asOfUtc.Date - r.DocumentDateUtc.Date).TotalDays))).ToList();
    }

    public async Task<IReadOnlyList<OpenOrderRow>> GetOpenOrdersAsync(int take, CancellationToken ct)
    {
        return await _db.TradeDocuments.AsNoTracking()
            .Where(d => d.Status == TradeDocumentStatus.Draft || d.Status == TradeDocumentStatus.Submitted || d.Status == TradeDocumentStatus.Approved)
            .OrderByDescending(d => d.DocumentDateUtc)
            .Take(take)
            .Select(d => new OpenOrderRow(d.Id, d.DocumentNumber, d.Type.ToString(), d.Status.ToString(), d.PartyId, d.DocumentDateUtc, d.TotalAmount))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<StockByWarehouseRow>> GetStockByWarehouseAsync(Guid? warehouseId, CancellationToken ct)
    {
        var q =
            from sb in _db.StockBalances.AsNoTracking()
            join w in _db.Warehouses.AsNoTracking() on sb.WarehouseId equals w.Id into whs
            from w in whs.DefaultIfEmpty()
            join i in _db.Items.AsNoTracking() on sb.ItemId equals i.Id into items
            from i in items.DefaultIfEmpty()
            select new { sb, w, i };
        if (warehouseId.HasValue) q = q.Where(x => x.sb.WarehouseId == warehouseId.Value);

        var rows = await q.ToListAsync(ct);
        return rows.Select(x => new StockByWarehouseRow(
            x.sb.WarehouseId,
            x.w != null ? x.w.NameAr : "(unknown warehouse)",
            x.sb.ItemId,
            x.i != null ? x.i.Name : "(unknown item)",
            x.sb.OnHandQuantity.Value,
            x.sb.OnHandQuantity.UnitCode)).ToList();
    }

    public async Task<ItemBalanceRow?> GetItemBalanceAsync(Guid itemId, Guid? warehouseId, CancellationToken ct)
    {
        var q = _db.StockBalances.AsNoTracking().Where(x => x.ItemId == itemId);
        if (warehouseId.HasValue) q = q.Where(x => x.WarehouseId == warehouseId.Value);
        var rows = await q.ToListAsync(ct);
        if (rows.Count == 0) return null;

        var itemName = await _db.Items.AsNoTracking().Where(i => i.Id == itemId).Select(i => i.Name).FirstOrDefaultAsync(ct);
        var onHand = rows.Sum(x => x.OnHandQuantity.Value);
        var reserved = rows.Sum(x => x.ReservedQuantity.Value);
        var unit = rows.First().OnHandQuantity.UnitCode;
        return new ItemBalanceRow(itemId, itemName, onHand, reserved, Math.Max(0, onHand - reserved), unit, rows.Count);
    }

    public async Task<IReadOnlyList<CashBalanceRow>> GetCashBalancesAsync(bool? agriculturalOnly, CancellationToken ct)
    {
        var accounts =
            from a in _db.CashBankAccounts.AsNoTracking()
            join ledger in _db.Accounts.AsNoTracking() on a.LedgerAccountId equals ledger.Id into ledgers
            from ledger in ledgers.DefaultIfEmpty()
            where a.IsActive
            select new
            {
                a.Id,
                a.Code,
                a.NameAr,
                a.AccountKind,
                a.IsAgricultural,
                a.LedgerAccountId,
                Currency = ledger != null ? ledger.CurrencyCode : "UNKNOWN"
            };
        if (agriculturalOnly.HasValue) accounts = accounts.Where(a => a.IsAgricultural == agriculturalOnly.Value);
        var accountList = await accounts.ToListAsync(ct);
        if (accountList.Count == 0) return Array.Empty<CashBalanceRow>();

        var ledgerIds = accountList.Select(a => a.LedgerAccountId).Distinct().ToList();
        // Posted totals from POSTED journal lines. Cash/bank nature is usually debit-normal; return net (debit - credit).
        var totals = await
            (from line in _db.JournalLines.AsNoTracking()
             join journal in _db.JournalEntries.AsNoTracking() on line.JournalEntryId equals journal.Id
             where ledgerIds.Contains(line.AccountId) && journal.Status == JournalStatus.Posted
             group line by line.AccountId into grouped
             select new { AccountId = grouped.Key, Net = grouped.Sum(x => x.Debit - x.Credit) })
            .ToListAsync(ct);
        var map = totals.ToDictionary(x => x.AccountId, x => x.Net);

        return accountList.Select(a => new CashBalanceRow(
            a.Id,
            a.Code,
            a.NameAr,
            a.AccountKind,
            a.IsAgricultural,
            map.TryGetValue(a.LedgerAccountId, out var net) ? net : 0m,
            a.Currency)).ToList();
    }

    public async Task<LossSummaryRow> GetLossSummaryAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken ct)
    {
        // Current schema has ProductionOrder.ProductionLoss/ProductionCost as domain objects without persisted monetary totals exposed in DbContext.
        // We report unavailable rather than fabricating numbers.
        // Keep params in response via caller; also avoid unused warnings.
        await Task.CompletedTask;
        return new LossSummaryRow(0m, 0, fromUtc, toUtc, "unavailable");
    }

    public async Task<IReadOnlyList<ContractorDueRow>> GetContractorDuesAsync(int take, CancellationToken ct)
    {
        return await _db.ContractorStatements.AsNoTracking()
            .OrderByDescending(s => s.TotalWorkValue - s.TotalPaid)
            .Take(take)
            .Select(s => new ContractorDueRow(s.ContractorId, s.Id, s.TotalWorkValue, s.TotalPaid, s.TotalWorkValue - s.TotalPaid))
            .ToListAsync(ct);
    }

    public async Task<AgriculturalCashRow> GetAgriCashAsync(DateTime? fromUtc, DateTime? toUtc, CancellationToken ct)
    {
        var q = _db.Expenses.AsNoTracking().Where(e => e.AgriculturalPayoutId != null);
        if (fromUtc.HasValue) q = q.Where(e => e.ExpenseDateUtc >= fromUtc.Value);
        if (toUtc.HasValue) q = q.Where(e => e.ExpenseDateUtc <= toUtc.Value);
        var rows = await q.Select(e => e.Amount).ToListAsync(ct);
        return new AgriculturalCashRow(rows.Sum(), rows.Count, fromUtc, toUtc);
    }

    public async Task<HarvestSummaryRow> GetHarvestSummaryAsync(Guid? seasonId, CancellationToken ct)
    {
        var q = _db.AgriculturalRecords.AsNoTracking().AsQueryable();
        // AgriculturalRecord has Season string and WorkUnitId; no seasonId FK. seasonId is accepted but cannot be mapped faithfully.
        // We keep it in response at caller level. If seasonId was provided, return unavailable-style empty with note via the tool.
        var rows = await q.Select(r => new { r.Season, r.Quantity, r.Unit }).ToListAsync(ct);
        var bySeason = rows.GroupBy(r => new { r.Season, r.Unit })
            .Select(g => new HarvestSeasonRow(g.Key.Season, g.Sum(x => x.Quantity), g.Key.Unit, g.Count()))
            .OrderByDescending(x => x.TotalQuantity)
            .ToList();
        return new HarvestSummaryRow(rows.Count, rows.Sum(x => x.Quantity), bySeason);
    }
}
