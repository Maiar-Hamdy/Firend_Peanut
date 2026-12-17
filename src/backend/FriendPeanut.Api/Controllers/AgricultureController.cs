using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Api.Common;
using FriendPeanut.Application.Features.Agriculture.ManageSeasons;
using FriendPeanut.Application.Features.Agriculture.ManageWorkUnits;
using FriendPeanut.Application.Features.Agriculture.ManageAgriculturalStages;
using FriendPeanut.Application.Features.Agriculture.IssueStageInputs;
using FriendPeanut.Application.Features.Agriculture.ReceiveHarvest;
using FriendPeanut.Application.Features.Agriculture.GetAgriculturalStock;
using FriendPeanut.Application.Features.Agriculture.GetAgriculturalCosts;
using Microsoft.AspNetCore.Mvc;

namespace FriendPeanut.Api.Controllers;

/// <summary>
/// API endpoints for Agricultural operations (Seasons, Work Units, Harvest).
/// </summary>
[ApiController]
[Route("api/v1/agriculture")]
[Produces("application/json")]
public class AgricultureController : ControllerBase
{
    private readonly ManageSeasonsHandler _seasonsHandler;
    private readonly ManageWorkUnitsHandler _workUnitsHandler;
    private readonly ManageAgriculturalStagesHandler _stagesHandler;
    private readonly IssueStageInputsHandler _issueInputsHandler;
    private readonly ReceiveHarvestHandler _receiveHarvestHandler;
    private readonly GetAgriculturalStockHandler _getStockHandler;
    private readonly GetAgriculturalCostsHandler _getCostsHandler;

    public AgricultureController(
        ManageSeasonsHandler seasonsHandler,
        ManageWorkUnitsHandler workUnitsHandler,
        ManageAgriculturalStagesHandler stagesHandler,
        IssueStageInputsHandler issueInputsHandler,
        ReceiveHarvestHandler receiveHarvestHandler,
        GetAgriculturalStockHandler getStockHandler,
        GetAgriculturalCostsHandler getCostsHandler)
    {
        _seasonsHandler = seasonsHandler;
        _workUnitsHandler = workUnitsHandler;
        _stagesHandler = stagesHandler;
        _issueInputsHandler = issueInputsHandler;
        _receiveHarvestHandler = receiveHarvestHandler;
        _getStockHandler = getStockHandler;
        _getCostsHandler = getCostsHandler;
    }

    [HttpPost("seasons")]
    public async Task<IActionResult> ManageSeason([FromBody] ManageSeasonsCommand command, CancellationToken ct)
    {
        var result = await _seasonsHandler.HandleAsync(command, ct);
        return result.IsSuccess ? Ok(ApiResponse<Guid>.Ok(result.Value)) : BadRequest(ApiResponse<Guid>.Fail(result.Error!));
    }

    [HttpPost("work-units")]
    public async Task<IActionResult> ManageWorkUnit([FromBody] ManageWorkUnitsCommand command, CancellationToken ct)
    {
        var result = await _workUnitsHandler.HandleAsync(command, ct);
        return result.IsSuccess ? Ok(ApiResponse<Guid>.Ok(result.Value)) : BadRequest(ApiResponse<Guid>.Fail(result.Error!));
    }

    [HttpPost("stages")]
    public async Task<IActionResult> ManageStage([FromBody] ManageAgriculturalStagesCommand command, CancellationToken ct)
    {
        var result = await _stagesHandler.HandleAsync(command, ct);
        return result.IsSuccess ? Ok(ApiResponse<Guid>.Ok(result.Value)) : BadRequest(ApiResponse<Guid>.Fail(result.Error!));
    }

    [HttpPost("stages/{stageId:guid}/issue-inputs")]
    public async Task<IActionResult> IssueStageInputs(Guid stageId, [FromBody] IssueStageInputsCommand command, CancellationToken ct)
    {
        var result = await _issueInputsHandler.HandleAsync(command with { StageId = stageId }, ct);
        return result.IsSuccess ? Ok(ApiResponse.Ok()) : BadRequest(ApiResponse.Fail(result.Error!));
    }

    [HttpPost("harvest")]
    public async Task<IActionResult> ReceiveHarvest([FromBody] ReceiveHarvestCommand command, CancellationToken ct)
    {
        var result = await _receiveHarvestHandler.HandleAsync(command, ct);
        return result.IsSuccess 
            ? CreatedAtAction(nameof(GetHarvest), new { id = result.Value }, ApiResponse<Guid>.Ok(result.Value))
            : BadRequest(ApiResponse<Guid>.Fail(result.Error!));
    }

    [HttpGet("harvest/{id:guid}")]
    public Task<IActionResult> GetHarvest(Guid id, CancellationToken ct) => 
        Task.FromResult<IActionResult>(Ok(ApiResponse<object>.Ok(new { id })));

    [HttpGet("stock")]
    public async Task<IActionResult> GetStock([FromQuery] Guid? seasonId, [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken ct = default)
    {
        var result = await _getStockHandler.HandleAsync(new GetAgriculturalStockQuery(seasonId, page, pageSize), ct);
        return Ok(ApiResponse<System.Collections.Generic.IReadOnlyList<AgriculturalStockDto>>.FromResult(result));
    }

    [HttpGet("costs")]
    public async Task<IActionResult> GetCosts([FromQuery] Guid? seasonId, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct = default)
    {
        var result = await _getCostsHandler.HandleAsync(new GetAgriculturalCostsQuery(seasonId, from, to), ct);
        return Ok(ApiResponse<System.Collections.Generic.IReadOnlyList<AgriculturalCostDto>>.FromResult(result));
    }
}
