using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Api.Common;
using FriendPeanut.Application.Features.Manufacturing.CreateSortingOrder;
using FriendPeanut.Application.Features.Manufacturing.ExecuteSortingOrder;
using FriendPeanut.Application.Features.Manufacturing.ReconcileSortingOrder;
using FriendPeanut.Application.Features.Manufacturing.PostSortingOrder;
using Microsoft.AspNetCore.Mvc;

namespace FriendPeanut.Api.Controllers;

/// <summary>
/// API endpoints for Factory 1 Sorting operations.
/// </summary>
[ApiController]
[Route("api/v1/manufacturing/sorting")]
[Produces("application/json")]
public class ManufacturingController : ControllerBase
{
    private readonly CreateSortingOrderHandler _createHandler;
    private readonly ExecuteSortingOrderHandler _executeHandler;
    private readonly ReconcileSortingOrderHandler _reconcileHandler;
    private readonly PostSortingOrderHandler _postHandler;

    public ManufacturingController(
        CreateSortingOrderHandler createHandler,
        ExecuteSortingOrderHandler executeHandler,
        ReconcileSortingOrderHandler reconcileHandler,
        PostSortingOrderHandler postHandler)
    {
        _createHandler = createHandler;
        _executeHandler = executeHandler;
        _reconcileHandler = reconcileHandler;
        _postHandler = postHandler;
    }

    [HttpPost]
    public async Task<IActionResult> CreateSortingOrder([FromBody] CreateSortingOrderCommand command, CancellationToken ct)
    {
        var result = await _createHandler.HandleAsync(command, ct);
        return result.IsSuccess ? CreatedAtAction(nameof(GetOrder), new { id = result.Value }, ApiResponse<Guid>.Ok(result.Value)) : BadRequest(ApiResponse<Guid>.Fail(result.Error!));
    }

    [HttpGet("{id:guid}")]
    public Task<IActionResult> GetOrder(Guid id, CancellationToken ct) => 
        Task.FromResult<IActionResult>(Ok(ApiResponse<object>.Ok(new { id })));

    [HttpPost("{id:guid}/execute")]
    public async Task<IActionResult> ExecuteSortingOrder(Guid id, [FromBody] ExecuteSortingOrderCommand command, CancellationToken ct)
    {
        var result = await _executeHandler.HandleAsync(command with { SortingOrderId = id }, ct);
        return result.IsSuccess ? Ok(ApiResponse.Ok()) : BadRequest(ApiResponse.Fail(result.Error!));
    }

    [HttpPost("{id:guid}/reconcile")]
    public async Task<IActionResult> ReconcileSortingOrder(Guid id, [FromBody] ReconcileSortingOrderCommand command, CancellationToken ct)
    {
        var result = await _reconcileHandler.HandleAsync(command with { SortingOrderId = id }, ct);
        return result.IsSuccess ? Ok(ApiResponse.Ok()) : BadRequest(ApiResponse.Fail(result.Error!));
    }

    [HttpPost("{id:guid}/post")]
    public async Task<IActionResult> PostSortingOrder(Guid id, [FromBody] PostSortingOrderCommand command, CancellationToken ct)
    {
        var result = await _postHandler.HandleAsync(command with { SortingOrderId = id }, ct);
        return result.IsSuccess ? Ok(ApiResponse.Ok()) : BadRequest(ApiResponse.Fail(result.Error!));
    }
}
