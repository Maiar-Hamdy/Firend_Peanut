using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Api.Common;
using FriendPeanut.Application.Features.Reports.Factory1ProductionReport;
using FriendPeanut.Application.Features.Reports.ReceiptsIssuesReport;
using FriendPeanut.Application.Features.Reports.WorkUnitReport;
using FriendPeanut.Domain.Reports;
using Microsoft.AspNetCore.Mvc;

namespace FriendPeanut.Api.Controllers;

[ApiController]
[Route("api/v1/reports")]
[Produces("application/json")]
public class ReportsController : ControllerBase
{
    private readonly Factory1ProductionReportHandler _factory1Handler;
    private readonly ReceiptsIssuesReportHandler _receiptsIssuesHandler;
    private readonly WorkUnitReportHandler _workUnitHandler;

    public ReportsController(
        Factory1ProductionReportHandler factory1Handler,
        ReceiptsIssuesReportHandler receiptsIssuesHandler,
        WorkUnitReportHandler workUnitHandler)
    {
        _factory1Handler = factory1Handler;
        _receiptsIssuesHandler = receiptsIssuesHandler;
        _workUnitHandler = workUnitHandler;
    }

    [HttpGet("factory1/production")]
    public async Task<IActionResult> GetFactory1ProductionReport(
        [FromQuery] DateOnly from, [FromQuery] DateOnly to, [FromQuery] Guid? factoryId, CancellationToken ct)
    {
        var result = await _factory1Handler.HandleAsync(new Factory1ProductionReportQuery(from, to, factoryId), ct);
        return Ok(ApiResponse<System.Collections.Generic.IReadOnlyList<Factory1ProductionReportDto>>.FromResult(result));
    }

    [HttpGet("inventory/receipts-issues")]
    public async Task<IActionResult> GetReceiptsIssuesReport(
        [FromQuery] DateOnly from, [FromQuery] DateOnly to,
        [FromQuery] Guid? itemId, [FromQuery] Guid? warehouseId, CancellationToken ct)
    {
        var result = await _receiptsIssuesHandler.HandleAsync(new ReceiptsIssuesReportQuery(from, to, itemId, warehouseId), ct);
        return Ok(ApiResponse<System.Collections.Generic.IReadOnlyList<ReceiptsIssuesRecord>>.FromResult(result));
    }

    [HttpGet("agriculture/work-units")]
    public async Task<IActionResult> GetWorkUnitReport([FromQuery] Guid? seasonId, CancellationToken ct)
    {
        var result = await _workUnitHandler.HandleAsync(new WorkUnitReportQuery(seasonId), ct);
        return Ok(ApiResponse<System.Collections.Generic.IReadOnlyList<WorkUnitRecord>>.FromResult(result));
    }
}
