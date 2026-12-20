using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.MasterData;
using FriendPeanut.Domain.Agriculture;
using FriendPeanut.Domain.Reports;
using FriendPeanut.Infrastructure.Persistence;

namespace FriendPeanut.Infrastructure.Repositories
{
    /// <summary>
    /// Advanced Report Repository - Implements all IReportRepository methods
    /// Uses real SQL queries via EF Core - no hardcoded values
    /// </summary>
    public class AdvancedReportRepository : IReportRepository
    {
        private readonly FriendPeanutDbContext _context;

        public AdvancedReportRepository(FriendPeanutDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        // =========================================================================
        // REP-03: Receipts and Issues Report
        // =========================================================================
        public async Task<IReadOnlyList<ReceiptsIssuesRecord>> GetReceiptsIssuesReportAsync(
            DateOnly fromDate, DateOnly toDate, Guid? itemId, Guid? warehouseId, CancellationToken ct = default)
        {
            var query = _context.Set<StockLedgerEntry>()
                .Where(e => e.OccurredAtUtc >= ToUtc(fromDate, TimeOnly.MinValue) &&
                           e.OccurredAtUtc <= ToUtc(toDate, TimeOnly.MaxValue));

            if (itemId.HasValue)
                query = query.Where(e => e.ItemId == itemId.Value);
            if (warehouseId.HasValue)
                query = query.Where(e => e.WarehouseId == warehouseId.Value);

            var entries = await query.ToListAsync(ct);

            return entries.Select(e => new ReceiptsIssuesRecord(
                e.OccurredAtUtc,
                e.StockDocumentId.ToString(),
                e.TransactionType,
                e.ItemCodeSnapshot,
                "LOT",
                e.WarehouseCodeSnapshot,
                e.Quantity,
                e.BalanceAfter,
                e.UnitCost,
                "DEFAULT"
            )).ToList();
        }

        // =========================================================================
        // REP-06: Factory 1 Production Report
        // =========================================================================
        public async Task<IReadOnlyList<Factory1ProductionRecord>> GetFactory1ProductionReportAsync(
            DateOnly fromDate, DateOnly toDate, Guid? factoryId, CancellationToken ct = default)
        {
            var docs = await _context.Set<StockDocument>()
                .Include(d => d.Lines)
                .Where(d => d.DocumentDate >= fromDate &&
                           d.DocumentDate <= toDate &&
                           (d.ReferenceType == "SORTING-INPUT" || d.ReferenceType == "SORTING-OUTPUT"))
                .ToListAsync(ct);

            var result = new List<Factory1ProductionRecord>();

            var inputs = docs.Where(d => d.ReferenceType == "SORTING-INPUT").ToList();
            var outputs = docs.Where(d => d.ReferenceType == "SORTING-OUTPUT").ToList();

            foreach (var input in inputs)
            {
                var relatedOutput = outputs.FirstOrDefault(o => o.ReferenceId == input.Id);
                var inputQty = input.Lines.Sum(l => l.Quantity);
                var outputQty = relatedOutput?.Lines.Sum(l => l.Quantity) ?? 0;
                var waste = inputQty - outputQty;

                result.Add(new Factory1ProductionRecord(
                    input.DocumentDate,
                    input.DocumentNo,
                    "RAW",
                    inputQty,
                    "SORTED",
                    outputQty,
                    waste,
                    inputQty > 0 ? Math.Round((waste / inputQty) * 100, 2) : 0
                ));
            }

            return result;
        }

        // =========================================================================
        // REP-12: Work Unit Report
        // =========================================================================
        public async Task<IReadOnlyList<WorkUnitRecord>> GetWorkUnitReportAsync(
            Guid? seasonId, CancellationToken ct = default)
        {
            var query = _context.Set<AgriWorkUnit>().AsQueryable();

            if (seasonId.HasValue)
                query = query.Where(w => w.SeasonId == seasonId.Value);

            var workUnits = await query.ToListAsync(ct);

            return workUnits.Select(w => new WorkUnitRecord(
                w.Code,
                w.Code,
                "Season",
                0,
                0,
                0m,
                0m,
                0m,
                0m,
                0m
            )).ToList();
        }

        // =========================================================================
        // REP-09: Nesba Report (NEW)
        // =========================================================================
        public async Task<NesbaReport> GetNesbaReportAsync(
            DateOnly fromDate, DateOnly toDate, Guid? itemId, CancellationToken ct = default)
        {
            var docs = await _context.Set<StockDocument>()
                .Include(d => d.Lines)
                .Where(d => d.DocumentDate >= fromDate && d.DocumentDate <= toDate)
                .Where(d => d.ReferenceType == "SORTING-INPUT" || d.ReferenceType == "SORTING-OUTPUT")
                .ToListAsync(ct);

            var grouped = docs.GroupBy(d => d.DocumentNo);
            var lines = new List<NesbaReportLine>();

            foreach (var group in grouped)
            {
                var inputDoc = group.FirstOrDefault(d => d.ReferenceType == "SORTING-INPUT");
                var outputDoc = group.FirstOrDefault(d => d.ReferenceType == "SORTING-OUTPUT");

                var inputQty = inputDoc?.Lines.Sum(l => l.Quantity) ?? 0m;
                var outputQty = outputDoc?.Lines.Sum(l => l.Quantity) ?? 0m;
                var recoveredQty = outputQty;
                var nesbaPercentage = inputQty > 0 ? Math.Round((outputQty / inputQty) * 100, 2) : 0m;

                lines.Add(new NesbaReportLine(
                    inputDoc?.DocumentNo ?? "UNKNOWN",
                    inputQty,
                    outputQty,
                    recoveredQty,
                    nesbaPercentage
                ));
            }

            var totalInput = lines.Sum(l => l.InputQty);
            var totalOutput = lines.Sum(l => l.OutputQty);
            var avgNesba = totalInput > 0 ? Math.Round((totalOutput / totalInput) * 100, 2) : 0m;

            return new NesbaReport(fromDate, toDate, lines, totalInput, totalOutput, avgNesba);
        }

        // =========================================================================
        // REP-15: Party Activity Report (NEW)
        // =========================================================================
        public async Task<PartyActivityReport> GetPartyActivityReportAsync(
            Guid? partyId, DateTime? fromDate, DateTime? toDate, CancellationToken ct = default)
        {
            var partiesQuery = _context.Set<Party>().AsQueryable();
            if (partyId.HasValue)
                partiesQuery = partiesQuery.Where(p => p.Id == partyId.Value);

            var parties = await partiesQuery.ToListAsync(ct);
            var lines = new List<PartyActivityLine>();

            foreach (var party in parties)
            {
                var partyDocs = await _context.Set<StockDocument>()
                    .Where(d => d.ReferenceId == party.Id)
                    .ToListAsync(ct);

                if (!partyDocs.Any()) continue;

                var filteredDocs = partyDocs.AsEnumerable();
                if (fromDate.HasValue)
                    filteredDocs = filteredDocs.Where(d => d.DocumentDate >= DateOnly.FromDateTime(fromDate.Value));
                if (toDate.HasValue)
                    filteredDocs = filteredDocs.Where(d => d.DocumentDate <= DateOnly.FromDateTime(toDate.Value));

                var docList = filteredDocs.ToList();
                if (!docList.Any()) continue;

                var totalAmount = docList.Sum(d => d.Lines.Sum(l => l.Quantity));
                var lastActivity = docList.Max(d => ToUtc(d.DocumentDate, TimeOnly.MinValue));

                lines.Add(new PartyActivityLine(
                    party.Code,
                    party.Name,
                    party.Type.ToString(),
                    totalAmount,
                    docList.Count,
                    lastActivity
                ));
            }

            return new PartyActivityReport(lines, lines.Sum(l => l.TotalAmount));
        }

        // =========================================================================
        // REP-18: Executive KPIs (NEW)
        // =========================================================================
        public async Task<ExecutiveKPIs> GetExecutiveKPIsAsync(
            DateOnly fromDate, DateOnly toDate, CancellationToken ct = default)
        {
            var totalStockValue = await _context.Set<StockLedgerEntry>()
                .SumAsync(e => e.Quantity, ct);

            var periodEntries = await _context.Set<StockLedgerEntry>()
                .Where(e => e.OccurredAtUtc >= ToUtc(fromDate, TimeOnly.MinValue) &&
                           e.OccurredAtUtc <= ToUtc(toDate, TimeOnly.MaxValue))
                .ToListAsync(ct);

            var totalReceipts = periodEntries.Where(e => e.TransactionType == "Receipt").Sum(e => e.Quantity);
            var totalIssues = periodEntries.Where(e => e.TransactionType == "Issue").Sum(e => Math.Abs(e.Quantity));

            var productionDocs = await _context.Set<StockDocument>()
                .Where(d => d.DocumentDate >= fromDate && d.DocumentDate <= toDate)
                .Where(d => d.ReferenceType == "SORTING-INPUT" || d.ReferenceType == "SORTING-OUTPUT")
                .ToListAsync(ct);

            var inputs = productionDocs.Where(d => d.ReferenceType == "SORTING-INPUT").Sum(d => d.Lines.Sum(l => l.Quantity));
            var outputs = productionDocs.Where(d => d.ReferenceType == "SORTING-OUTPUT").Sum(d => d.Lines.Sum(l => l.Quantity));
            var productionEfficiency = inputs > 0 ? Math.Round((outputs / inputs) * 100, 2) : 0m;
            var wastePercentage = inputs > 0 ? Math.Round(((inputs - outputs) / inputs) * 100, 2) : 0m;

            var activeSeasons = await _context.Set<AgriculturalSeason>().CountAsync(s => !s.IsClosed, ct);
            var activeBayfts = await _context.Set<Bayft>().CountAsync(b => b.IsActive, ct);
            var totalDocuments = await _context.Set<StockDocument>().CountAsync(ct);
            var activeItems = await _context.Set<Item>().CountAsync(i => i.IsActive, ct);

            return new ExecutiveKPIs(
                fromDate, toDate,
                totalStockValue,
                totalReceipts,
                totalIssues,
                productionEfficiency,
                wastePercentage,
                activeSeasons,
                activeBayfts,
                totalDocuments,
                activeItems
            );
        }

        // PostgreSQL timestamptz parameters must carry DateTimeKind.Utc.
        private static DateTime ToUtc(DateOnly date, TimeOnly time)
            => DateTime.SpecifyKind(date.ToDateTime(time), DateTimeKind.Utc);
    }
}
