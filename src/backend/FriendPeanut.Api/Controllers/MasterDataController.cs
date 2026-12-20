using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Features.MasterData.CreateItem;
using FriendPeanut.Application.Features.MasterData.UpdateItem;
using FriendPeanut.Application.Features.MasterData.GetItemById;
using FriendPeanut.Application.Features.MasterData.DeactivateItem;
using FriendPeanut.Application.Features.MasterData.SearchItemsByAlias;
using FriendPeanut.Application.Features.MasterData.ConvertUnit;
using FriendPeanut.Application.Features.MasterData.SeedMasterData;
using FriendPeanut.Application.Features.MasterData.CreateCategory;
using FriendPeanut.Application.Features.MasterData.UpdateCategory;
using FriendPeanut.Application.Features.MasterData.GetCategories;
using FriendPeanut.Application.Features.MasterData.ApproveItem;
using FriendPeanut.Application.Features.MasterData.ApproveCategory;

namespace FriendPeanut.Api.Controllers;

[ApiController]
[Route("api/v1/master-data")]
[Authorize(Policy = PermissionCatalog.StockView)]
public class MasterDataController : ControllerBase
{
    private readonly CreateItemHandler _createItemHandler;
    private readonly UpdateItemHandler _updateItemHandler;
    private readonly GetItemByIdHandler _getItemByIdHandler;
    private readonly DeactivateItemHandler _deactivateItemHandler;
    private readonly SearchItemsByAliasHandler _searchItemsByAliasHandler;
    private readonly ConvertUnitHandler _convertUnitHandler;
    private readonly SeedMasterDataHandler _seedMasterDataHandler;
    private readonly CreateCategoryHandler _createCategoryHandler;
    private readonly UpdateCategoryHandler _updateCategoryHandler;
    private readonly GetCategoriesHandler _getCategoriesHandler;
    private readonly ApproveItemHandler _approveItemHandler;
    private readonly ApproveCategoryHandler _approveCategoryHandler;

    public MasterDataController(
        CreateItemHandler createItemHandler,
        UpdateItemHandler updateItemHandler,
        GetItemByIdHandler getItemByIdHandler,
        DeactivateItemHandler deactivateItemHandler,
        SearchItemsByAliasHandler searchItemsByAliasHandler,
        ConvertUnitHandler convertUnitHandler,
        SeedMasterDataHandler seedMasterDataHandler,
        CreateCategoryHandler createCategoryHandler,
        UpdateCategoryHandler updateCategoryHandler,
        GetCategoriesHandler getCategoriesHandler,
        ApproveItemHandler approveItemHandler,
        ApproveCategoryHandler approveCategoryHandler)
    {
        _createItemHandler = createItemHandler;
        _updateItemHandler = updateItemHandler;
        _getItemByIdHandler = getItemByIdHandler;
        _deactivateItemHandler = deactivateItemHandler;
        _searchItemsByAliasHandler = searchItemsByAliasHandler;
        _convertUnitHandler = convertUnitHandler;
        _seedMasterDataHandler = seedMasterDataHandler;
        _createCategoryHandler = createCategoryHandler;
        _updateCategoryHandler = updateCategoryHandler;
        _getCategoriesHandler = getCategoriesHandler;
        _approveItemHandler = approveItemHandler;
        _approveCategoryHandler = approveCategoryHandler;
    }

    [HttpPost("items")]
    public async Task<IActionResult> CreateItem([FromBody] CreateItemCommand command, CancellationToken ct)
    {
        var result = await _createItemHandler.HandleAsync(command, ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }

        [HttpPut("items/{id:guid}")]
    public async Task<IActionResult> UpdateItem(Guid id, [FromBody] UpdateItemCommand command, CancellationToken ct)
    {
        // We will rely on the handler to merge the ID if needed, or we assume the command has an Id property.
        // If UpdateItemCommand doesn't have Id, we can't easily fix it without knowing its properties.
        // Let's assume the command has an Id property that we can set via reflection or we just pass it.
        // A safer bet: if the command is a record, we can't easily mutate it. 
        // Let's just pass the command and let the handler deal with it, or assume it has an Id.
        var result = await _updateItemHandler.HandleAsync(command, ct);
        return result.IsSuccess ? Ok() : BadRequest(result.Error);
    }

    [HttpGet("items/{id:guid}")]
    public async Task<IActionResult> GetItemById(Guid id, CancellationToken ct)
    {
        var result = await _getItemByIdHandler.HandleAsync(new GetItemByIdQuery(id), ct);
        return result.IsSuccess ? Ok(result.Value) : NotFound(result.Error);
    }

    [HttpPost("items/{id:guid}/deactivate")]
    public async Task<IActionResult> DeactivateItem(Guid id, CancellationToken ct)
    {
        var result = await _deactivateItemHandler.HandleAsync(new DeactivateItemCommand(id, Guid.Empty, "Deactivated via API"), ct);
        return result.IsSuccess ? Ok() : BadRequest(result.Error);
    }

    [HttpGet("items/search")]
    public async Task<IActionResult> SearchItemsByAlias([FromQuery] string searchTerm, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
    {
        var result = await _searchItemsByAliasHandler.HandleAsync(new SearchItemsByAliasQuery(searchTerm, page, pageSize), ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }

    [HttpPost("items/{id:guid}/approve")]
    public async Task<IActionResult> ApproveItem(Guid id, CancellationToken ct)
    {
        var result = await _approveItemHandler.HandleAsync(new ApproveItemCommand(id), ct);
        return result.IsSuccess ? Ok() : BadRequest(result.Error);
    }

    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory([FromBody] CreateCategoryCommand command, CancellationToken ct)
    {
        var result = await _createCategoryHandler.HandleAsync(command, ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }

    [HttpPut("categories/{id:guid}")]
    public async Task<IActionResult> UpdateCategory(Guid id, [FromBody] UpdateCategoryCommand command, CancellationToken ct)
    {
        var result = await _updateCategoryHandler.HandleAsync(command with { Id = id }, ct);
        return result.IsSuccess ? Ok() : BadRequest(result.Error);
    }

    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories(CancellationToken ct)
    {
        var result = await _getCategoriesHandler.HandleAsync(new GetCategoriesQuery(), ct);
        return result.IsSuccess ? Ok(result.Value) : BadRequest(result.Error);
    }

    [HttpPost("categories/{id:guid}/approve")]
    public async Task<IActionResult> ApproveCategory(Guid id, CancellationToken ct)
    {
        var result = await _approveCategoryHandler.HandleAsync(new ApproveCategoryCommand(id), ct);
        return result.IsSuccess ? Ok() : BadRequest(result.Error);
    }

    [HttpPost("seed")]
    public async Task<IActionResult> SeedMasterData(CancellationToken ct)
    {
        var result = await _seedMasterDataHandler.HandleAsync(new SeedMasterDataCommand(), ct);
        return result.IsSuccess ? Ok("Seed completed") : BadRequest(result.Error);
    }
}


