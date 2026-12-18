using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Reports;

namespace FriendPeanut.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly IReportRepository _reportRepository;

    public ReportsController(IReportRepository reportRepository)
    {
        _reportRepository = reportRepository ?? throw new ArgumentNullException(nameof(reportRepository));
    }

    // =========================================================================
    // REP-03: Receipts and Issues Report
    // =========================================================================
    [HttpGet("receipts-issues")]
    [Authorize(Policy = "reports.view")]
    public async Task<IActionResult> GetReceiptsIssuesReport(
        [FromQuery] DateOnly fromDate,
        [FromQuery] DateOnly toDate,
        [FromQuery] Guid? itemId,
        [FromQuery] Guid? warehouseId,
        CancellationToken ct)
    {
        var result = await _reportRepository.GetReceiptsIssuesReportAsync(fromDate, toDate, itemId, warehouseId, ct);
        return Ok(result);
    }

    // =========================================================================
    // REP-06: Factory 1 Production Report
    // =========================================================================
    [HttpGet("factory1-production")]
    [Authorize(Policy = "reports.view")]
    public async Task<IActionResult> GetFactory1ProductionReport(
        [FromQuery] DateOnly fromDate,
        [FromQuery] DateOnly toDate,
        [FromQuery] Guid? factoryId,
        CancellationToken ct)
    {
        var result = await _reportRepository.GetFactory1ProductionReportAsync(fromDate, toDate, factoryId, ct);
        return Ok(result);
    }

    // =========================================================================
    // REP-09: Nesba and Recovered-Product Report
    // =========================================================================
    [HttpGet("nesba-recovered")]
    [Authorize(Policy = "reports.view")]
    public async Task<IActionResult> GetNesbaReport(
        [FromQuery] DateOnly fromDate,
        [FromQuery] DateOnly toDate,
        [FromQuery] Guid? itemId,
        CancellationToken ct)
    {
        var result = await _reportRepository.GetNesbaReportAsync(fromDate, toDate, itemId, ct);
        return Ok(result);
    }

    // =========================================================================
    // REP-12: Work-Unit Report
    // =========================================================================
    [HttpGet("work-unit")]
    [Authorize(Policy = "reports.view")]
    public async Task<IActionResult> GetWorkUnitReport(
        [FromQuery] Guid? seasonId,
        CancellationToken ct)
    {
        var result = await _reportRepository.GetWorkUnitReportAsync(seasonId, ct);
        return Ok(result);
    }

    // =========================================================================
    // REP-15: Customer and Supplier Activity Report
    // =========================================================================
    [HttpGet("party-activity")]
    [Authorize(Policy = "reports.view")]
    public async Task<IActionResult> GetPartyActivityReport(
        [FromQuery] Guid? partyId,
        [FromQuery] DateTime? fromDate,
        [FromQuery] DateTime? toDate,
        CancellationToken ct)
    {
        var result = await _reportRepository.GetPartyActivityReportAsync(partyId, fromDate, toDate, ct);
        return Ok(result);
    }

    // =========================================================================
    // REP-18: Executive Operational Reports
    // =========================================================================
    [HttpGet("executive-kpis")]
    [Authorize(Policy = "reports.view")]
    public async Task<IActionResult> GetExecutiveKPIs(
        [FromQuery] DateOnly fromDate,
        [FromQuery] DateOnly toDate,
        CancellationToken ct)
    {
        var result = await _reportRepository.GetExecutiveKPIsAsync(fromDate, toDate, ct);
        return Ok(result);
    }
}
