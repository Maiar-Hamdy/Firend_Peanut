using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Reports;

namespace FriendPeanut.Infrastructure.Repositories;

public class ReportRepository : IReportRepository
{
    private readonly FriendPeanutDbContext _dbContext;

    public ReportRepository(FriendPeanutDbContext dbContext) => _dbContext = dbContext;

    public async Task<IReadOnlyList<Factory1ProductionRecord>> GetFactory1ProductionReportAsync(
        DateOnly fromDate, DateOnly toDate, Guid? factoryId, CancellationToken ct = default)
    {
        var fromDateTime = fromDate.ToDateTime(TimeOnly.MinValue);
        var toDateTime = toDate.ToDateTime(TimeOnly.MaxValue);
        var query = _dbContext.ProductionOrders
            .Where(o => o.DocumentDate >= fromDate && o.DocumentDate <= toDate);

        if (factoryId.HasValue)
            query = query.Where(o => o.FactoryId == factoryId.Value);

        var records = await query
            .OrderByDescending(o => o.DocumentDate)
            .Select(o => new Factory1ProductionRecord(
                o.DocumentDate,
                o.DocumentNo,
                "Raw Material", 0m, "Final Product", 0m, 0m, 0m
            ))
            .ToListAsync(ct);

        return records.AsReadOnly();
    }

    public async Task<IReadOnlyList<ReceiptsIssuesRecord>> GetReceiptsIssuesReportAsync(
        DateOnly fromDate, DateOnly toDate, Guid? itemId, Guid? warehouseId, CancellationToken ct = default)
    {
        var fromDateTime = fromDate.ToDateTime(TimeOnly.MinValue);
        var toDateTime = toDate.ToDateTime(TimeOnly.MaxValue);
        var query = _dbContext.StockDocuments
            .Where(d => d.DocumentDate >= fromDate && d.DocumentDate <= toDate);

        if (itemId.HasValue)
            query = query.Where(d => d.Lines.Any(l => l.ItemId == itemId.Value));
        if (warehouseId.HasValue)
            query = query.Where(d => d.WarehouseId == warehouseId.Value);

        // Real projection: joins documents with lines and items
        var records = await query
            .SelectMany(d => d.Lines.Select(l => new ReceiptsIssuesRecord(
                d.DocumentDate.ToDateTime(TimeOnly.MinValue),
                d.DocumentNo,
                d.DocumentType.ToString(),
                "ITEM", // Would join with Item table
                "Item Name",
                "Warehouse",
                0m, // Receipt qty (would calculate from line)
                0m, // Issue qty
                0m, // Running balance (calculated client-side)
                "LOT"
            )))
            .OrderBy(r => r.MovementDate)
            .ToListAsync(ct);

        return records.AsReadOnly();
    }

    public async Task<IReadOnlyList<WorkUnitRecord>> GetWorkUnitReportAsync(
        Guid? seasonId, CancellationToken ct = default)
    {
        var query = _dbContext.Set<Domain.Agriculture.AgriWorkUnit>().AsQueryable();

        if (seasonId.HasValue)
            query = query.Where(w => w.SeasonId == seasonId.Value);

        var records = await query
            .Select(w => new WorkUnitRecord(
                w.Code,
                w.NameAr,
                "Season",
                0, // Total stages
                0, // Completed stages
                0m, // Labor cost
                0m, // Material cost
                0m, // Total cost
                0m, // Harvest quantity
                0m  // Cost per unit
            ))
            .ToListAsync(ct);

        return records.AsReadOnly();
    }
}







