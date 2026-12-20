using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FriendPeanut.Api.Controllers.Canonical;

public sealed record ReportCatalogItemDto(string Code, string Route, string Description);

[ApiController]
[Route("reports")]
[Route("api/v1/reports")]
[Authorize]
public sealed class CanonicalReportsController : ControllerBase
{
    private static readonly IReadOnlyDictionary<string, string> SupportedReports = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["receipts-issues"] = "Receipt and issue stock movements by date range, item, and warehouse.",
        ["factory1-production"] = "Factory 1 production inputs, outputs, and waste by date range.",
        ["nesba-recovered"] = "Nesba/recovered-product report by date range and optional item.",
        ["work-unit"] = "Agricultural work-unit report by optional season.",
        ["party-activity"] = "Customer/supplier activity report by optional party and date range.",
        ["executive-kpis"] = "Executive KPI summary for a date range."
    };

    private readonly IReportRepository _reportRepository;

    public CanonicalReportsController(IReportRepository reportRepository)
    {
        _reportRepository = reportRepository ?? throw new ArgumentNullException(nameof(reportRepository));
    }

    [HttpGet]
    [Authorize(Policy = "reports.view")]
    [ProducesResponseType(typeof(IReadOnlyList<ReportCatalogItemDto>), 200)]
    public IActionResult List()
    {
        var items = SupportedReports
            .OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase)
            .Select(x => new ReportCatalogItemDto(x.Key, $"/api/v1/reports/{x.Key}", x.Value))
            .ToList();
        return Ok(items);
    }

    [HttpGet("{reportCode}")]
    [Authorize(Policy = "reports.view")]
    public async Task<IActionResult> GetByCode(
        [FromRoute] string reportCode,
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] Guid? itemId,
        [FromQuery] Guid? warehouseId,
        [FromQuery] Guid? factoryId,
        [FromQuery] Guid? seasonId,
        [FromQuery] Guid? partyId,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(reportCode))
            return NotFound();

        var code = reportCode.Trim().ToLowerInvariant();
        if (!SupportedReports.ContainsKey(code))
            return NotFound(new { code = "REPORT_NOT_FOUND", message = $"Report '{reportCode}' is not supported." });

        switch (code)
        {
            case "receipts-issues":
            {
                if (!TryResolveDateOnlyRange(fromDate, toDate, from, to, required: true, out var f, out var t, out var error))
                    return Problem(detail: error, statusCode: 400, title: "Invalid date range");
                var result = await _reportRepository.GetReceiptsIssuesReportAsync(f!.Value, t!.Value, itemId, warehouseId, ct);
                return Ok(result);
            }
            case "factory1-production":
            {
                if (!TryResolveDateOnlyRange(fromDate, toDate, from, to, required: true, out var f, out var t, out var error))
                    return Problem(detail: error, statusCode: 400, title: "Invalid date range");
                var result = await _reportRepository.GetFactory1ProductionReportAsync(f!.Value, t!.Value, factoryId, ct);
                return Ok(result);
            }
            case "nesba-recovered":
            {
                if (!TryResolveDateOnlyRange(fromDate, toDate, from, to, required: true, out var f, out var t, out var error))
                    return Problem(detail: error, statusCode: 400, title: "Invalid date range");
                var result = await _reportRepository.GetNesbaReportAsync(f!.Value, t!.Value, itemId, ct);
                return Ok(result);
            }
            case "work-unit":
            {
                var result = await _reportRepository.GetWorkUnitReportAsync(seasonId, ct);
                return Ok(result);
            }
            case "party-activity":
            {
                var fromDt = AsUtc(from) ?? (fromDate.HasValue ? ToUtc(fromDate.Value, TimeOnly.MinValue) : (DateTime?)null);
                var toDt = AsUtc(to) ?? (toDate.HasValue ? ToUtc(toDate.Value, TimeOnly.MaxValue) : (DateTime?)null);
                if (fromDt.HasValue && toDt.HasValue && fromDt.Value > toDt.Value)
                    return Problem(detail: "from must be on or before to.", statusCode: 400, title: "Invalid date range");
                var result = await _reportRepository.GetPartyActivityReportAsync(partyId, fromDt, toDt, ct);
                return Ok(result);
            }
            case "executive-kpis":
            {
                if (!TryResolveDateOnlyRange(fromDate, toDate, from, to, required: false, out var f, out var t, out var error))
                    return Problem(detail: error, statusCode: 400, title: "Invalid date range");
                var toValue = t ?? DateOnly.FromDateTime(DateTime.UtcNow);
                var fromValue = f ?? toValue.AddDays(-30);
                var result = await _reportRepository.GetExecutiveKPIsAsync(fromValue, toValue, ct);
                return Ok(result);
            }
            default:
                return NotFound(new { code = "REPORT_NOT_FOUND", message = $"Report '{reportCode}' is not supported." });
        }
    }

    private static bool TryResolveDateOnlyRange(
        DateOnly? fromDate,
        DateOnly? toDate,
        DateTime? from,
        DateTime? to,
        bool required,
        out DateOnly? fromValue,
        out DateOnly? toValue,
        out string? error)
    {
        fromValue = fromDate ?? (from.HasValue ? DateOnly.FromDateTime(from.Value) : (DateOnly?)null);
        toValue = toDate ?? (to.HasValue ? DateOnly.FromDateTime(to.Value) : (DateOnly?)null);
        error = null;

        if (required)
        {
            if (!fromValue.HasValue || !toValue.HasValue)
            {
                error = "fromDate/toDate (or from/to) query parameters are required for this report.";
                return false;
            }
        }

        if (fromValue.HasValue && toValue.HasValue && fromValue.Value > toValue.Value)
        {
            error = "fromDate must be on or before toDate.";
            return false;
        }

        return true;
    }

    private static DateTime? AsUtc(DateTime? value)
        => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : null;

    private static DateTime ToUtc(DateOnly date, TimeOnly time)
        => DateTime.SpecifyKind(date.ToDateTime(time), DateTimeKind.Utc);
}
