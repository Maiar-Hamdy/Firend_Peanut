using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Api.Common;
using FriendPeanut.Application.Features.Inventory.AdjustStock;
using FriendPeanut.Application.Features.Inventory.ReverseStockDocument;
using FriendPeanut.Application.Features.Inventory.ReturnStock;
using FriendPeanut.Application.Features.Inventory.FinalizeStockCount;
using Microsoft.AspNetCore.Mvc;

namespace FriendPeanut.Api.Controllers;

[ApiController]
[Route("api/v1/inventory")]
[Produces("application/json")]
public class InventoryController : ControllerBase
{
    private readonly AdjustStockHandler _adjustStockHandler;
    private readonly ReverseStockDocumentHandler _reverseHandler;
    private readonly ReturnStockHandler _returnHandler;
    private readonly FinalizeStockCountHandler _finalizeCountHandler;

    public InventoryController(AdjustStockHandler adjust, ReverseStockDocumentHandler reverse, ReturnStockHandler ret, FinalizeStockCountHandler finalize)
    {
        _adjustStockHandler = adjust; _reverseHandler = reverse; _returnHandler = ret; _finalizeCountHandler = finalize;
    }

    [HttpPost("adjust")]
    public async Task<IActionResult> AdjustStock([FromBody] AdjustStockCommand command, CancellationToken ct)
    {
        var result = await _adjustStockHandler.HandleAsync(command, ct);
        return result.IsSuccess ? Ok(ApiResponse.Ok()) : BadRequest(ApiResponse.Fail(result.Error ?? "Error"));
    }

    [HttpPost("documents/{documentId:guid}/reverse")]
    public async Task<IActionResult> ReverseDocument(Guid documentId, [FromBody] ReverseStockDocumentCommand command, CancellationToken ct)
    {
        var result = await _reverseHandler.HandleAsync(command with { OriginalDocumentId = documentId }, ct);
        return result.IsSuccess ? Ok(ApiResponse.Ok()) : BadRequest(ApiResponse.Fail(result.Error ?? "Error"));
    }

    [HttpPost("returns")]
    public async Task<IActionResult> ReturnStock([FromBody] ReturnStockCommand command, CancellationToken ct)
    {
        var result = await _returnHandler.HandleAsync(command, ct);
        return result.IsSuccess ? Ok(ApiResponse.Ok()) : BadRequest(ApiResponse.Fail(result.Error ?? "Error"));
    }

    [HttpPost("stock-counts/{countId:guid}/finalize")]
    public async Task<IActionResult> FinalizeStockCount(Guid countId, [FromBody] FinalizeStockCountCommand command, CancellationToken ct)
    {
        var result = await _finalizeCountHandler.HandleAsync(command with { StockCountId = countId }, ct);
        if (!result.IsSuccess) return BadRequest(ApiResponse.Fail(result.Error ?? "Error"));
        return Ok(ApiResponse.Ok(new { adjustmentDocumentId = result.Value }));
    }
}
