using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Api.Common;
using FriendPeanut.Application.Features.MasterData.CreateItem;
using FriendPeanut.Application.Features.MasterData.UpdateItem;
using FriendPeanut.Application.Features.MasterData.DeactivateItem;
using FriendPeanut.Application.Features.MasterData.GetItemById;
using FriendPeanut.Application.Features.MasterData.SearchItemsByAlias;
using FriendPeanut.Application.Features.MasterData.ConvertUnit;
using Microsoft.AspNetCore.Mvc;

namespace FriendPeanut.Api.Controllers;

[ApiController]
[Route("api/v1/master-data")]
[Produces("application/json")]
public class MasterDataController : ControllerBase
{
    private readonly CreateItemHandler _createHandler;
    private readonly UpdateItemHandler _updateHandler;
    private readonly DeactivateItemHandler _deactivateHandler;
    private readonly GetItemByIdHandler _getByIdHandler;
    private readonly SearchItemsByAliasHandler _searchHandler;
    private readonly ConvertUnitHandler _convertHandler;

    public MasterDataController(
        CreateItemHandler createHandler,
        UpdateItemHandler updateHandler,
        DeactivateItemHandler deactivateHandler,
        GetItemByIdHandler getByIdHandler,
        SearchItemsByAliasHandler searchHandler,
        ConvertUnitHandler convertHandler)
    {
        _createHandler = createHandler;
        _updateHandler = updateHandler;
        _deactivateHandler = deactivateHandler;
        _getByIdHandler = getByIdHandler;
        _searchHandler = searchHandler;
        _convertHandler = convertHandler;
    }

    [HttpPost("items")]
    public async Task<IActionResult> CreateItem([FromBody] CreateItemCommand command, CancellationToken ct)
    {
        var result = await _createHandler.HandleAsync(command, ct);
        return result.IsSuccess
            ? CreatedAtAction(nameof(GetItemById), new { id = result.Value }, ApiResponse<Guid>.Ok(result.Value))
            : BadRequest(ApiResponse.Fail(result.Error ?? "Error"));
    }

    [HttpGet("items/{id:guid}")]
    public async Task<IActionResult> GetItemById(Guid id, CancellationToken ct)
    {
        var result = await _getByIdHandler.HandleAsync(new GetItemByIdQuery(id), ct);
        return result.IsSuccess ? Ok(ApiResponse<ItemDto>.Ok(result.Value)) : NotFound(ApiResponse.Fail(result.Error ?? "Not found"));
    }

    [HttpPut("items/{id:guid}")]
    public async Task<IActionResult> UpdateItem(Guid id, [FromBody] UpdateItemCommand command, CancellationToken ct)
    {
        var result = await _updateHandler.HandleAsync(command with { ItemId = id }, ct);
        return result.IsSuccess ? Ok(ApiResponse.Ok()) : BadRequest(ApiResponse.Fail(result.Error ?? "Error"));
    }

    [HttpPost("items/{id:guid}/deactivate")]
    public async Task<IActionResult> DeactivateItem(Guid id, [FromBody] DeactivateItemCommand command, CancellationToken ct)
    {
        var result = await _deactivateHandler.HandleAsync(command with { ItemId = id }, ct);
        return result.IsSuccess ? Ok(ApiResponse.Ok()) : BadRequest(ApiResponse.Fail(result.Error ?? "Error"));
    }

    [HttpGet("items/search")]
    public async Task<IActionResult> SearchItems([FromQuery] string term, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(term))
            return BadRequest(ApiResponse.Fail("Search term is required"));
        var result = await _searchHandler.HandleAsync(new SearchItemsByAliasQuery(term, page, pageSize), ct);
        return Ok(ApiResponse<System.Collections.Generic.IReadOnlyList<ItemSearchDto>>.FromResult(result));
    }

    [HttpPost("units/convert")]
    public async Task<IActionResult> ConvertUnit([FromBody] ConvertUnitCommand command, CancellationToken ct)
    {
        var result = await _convertHandler.HandleAsync(command, ct);
        return result.IsSuccess ? Ok(ApiResponse<ConversionResultDto>.Ok(result.Value)) : BadRequest(ApiResponse.Fail(result.Error ?? "Error"));
    }
}
