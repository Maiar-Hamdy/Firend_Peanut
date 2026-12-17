using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FriendPeanut.Application.Features.Reports.NesbaRecoveredProduct;
using FriendPeanut.Application.Features.Reports.PartyActivity;
using FriendPeanut.Application.Features.Reports.ExecutiveOperational;
using FriendPeanut.Application.Common;

namespace FriendPeanut.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class ReportsController : ControllerBase
{
    private readonly NesbaRecoveredProductReportHandler _nesbaHandler;
    private readonly PartyActivityReportHandler _partyHandler;
    private readonly ExecutiveOperationalReportHandler _executiveHandler;

    public ReportsController(
        NesbaRecoveredProductReportHandler nesbaHandler,
        PartyActivityReportHandler partyHandler,
        ExecutiveOperationalReportHandler executiveHandler)
    {
        _nesbaHandler = nesbaHandler;
        _partyHandler = partyHandler;
        _executiveHandler = executiveHandler;
    }

    [HttpGet("nesba-recovered")]
    [Authorize(Policy = "reports.view")]
    public async Task<IActionResult> GetNesbaReport([FromQuery] DateOnly fromDate, [FromQuery] DateOnly toDate, [FromQuery] Guid? factoryId, CancellationToken ct)
    {
        var query = new NesbaRecoveredProductReportQuery(fromDate, toDate, factoryId);
        var result = await _nesbaHandler.HandleAsync(query, ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }

    [HttpGet("party-activity")]
    [Authorize(Policy = "reports.view")]
    public async Task<IActionResult> GetPartyActivity([FromQuery] Guid partyId, [FromQuery] DateOnly fromDate, [FromQuery] DateOnly toDate, CancellationToken ct)
    {
        var query = new PartyActivityReportQuery(partyId, fromDate, toDate);
        var result = await _partyHandler.HandleAsync(query, ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }

    [HttpGet("executive-operational")]
    [Authorize(Policy = "reports.view")]
    public async Task<IActionResult> GetExecutiveReport([FromQuery] DateOnly fromDate, [FromQuery] DateOnly toDate, CancellationToken ct)
    {
        var query = new ExecutiveOperationalReportQuery(fromDate, toDate);
        var result = await _executiveHandler.HandleAsync(query, ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }
}
