using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Interfaces;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Api.Controllers.Canonical;

public sealed record DashboardSummaryDto(
    DateOnly FromDate,
    DateOnly ToDate,
    ExecutiveKpisDto Kpis,
    DashboardCountsDto Counts);

public sealed record ExecutiveKpisDto(
    DateOnly FromDate,
    DateOnly ToDate,
    decimal TotalStockValue,
    decimal TotalReceipts,
    decimal TotalIssues,
    decimal ProductionEfficiency,
    decimal WastePercentage,
    int ActiveSeasons,
    int ActiveBayfts,
    int TotalDocuments,
    int ActiveItems);

public sealed record DashboardCountsDto(
    int StockDocuments,
    int TradeDocuments,
    int FinanceJournalEntries,
    int PendingExportJobs,
    int CompletedExportJobs);

[ApiController]
[Route("dashboard")]
[Route("api/v1/dashboard")]
[Authorize]
[Authorize(Policy = "reports.view")]
public sealed class CanonicalDashboardController : ControllerBase
{
    private readonly IReportRepository _reportRepository;
    private readonly FriendPeanutDbContext _db;

    public CanonicalDashboardController(IReportRepository reportRepository, FriendPeanutDbContext db)
    {
        _reportRepository = reportRepository ?? throw new ArgumentNullException(nameof(reportRepository));
        _db = db ?? throw new ArgumentNullException(nameof(db));
    }

    [HttpGet]
    [ProducesResponseType(typeof(DashboardSummaryDto), 200)]
    public async Task<IActionResult> GetAsync([FromQuery] DateOnly? fromDate, [FromQuery] DateOnly? toDate, CancellationToken ct)
    {
        var to = toDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var from = fromDate ?? to.AddDays(-30);
        if (from > to)
            return Problem(detail: "fromDate must be on or before toDate.", statusCode: 400, title: "Invalid date range");

        var kpis = await _reportRepository.GetExecutiveKPIsAsync(from, to, ct);

        var stockDocuments = await _db.StockDocuments.AsNoTracking().CountAsync(ct);
        var tradeDocuments = await _db.TradeDocuments.AsNoTracking().CountAsync(ct);
        var financeJournalEntries = await _db.JournalEntries.AsNoTracking().CountAsync(ct);
        var pendingExportJobs = await _db.ExportJobs.AsNoTracking().CountAsync(j => j.Status == "Pending" || j.Status == "Processing", ct);
        var completedExportJobs = await _db.ExportJobs.AsNoTracking().CountAsync(j => j.Status == "Completed", ct);

        var dto = new DashboardSummaryDto(
            from,
            to,
            new ExecutiveKpisDto(
                kpis.FromDate,
                kpis.ToDate,
                kpis.TotalStockValue,
                kpis.TotalReceipts,
                kpis.TotalIssues,
                kpis.ProductionEfficiency,
                kpis.WastePercentage,
                kpis.ActiveSeasons,
                kpis.ActiveBayfts,
                kpis.TotalDocuments,
                kpis.ActiveItems),
            new DashboardCountsDto(
                stockDocuments,
                tradeDocuments,
                financeJournalEntries,
                pendingExportJobs,
                completedExportJobs));

        return Ok(dto);
    }
}
