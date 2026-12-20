using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Common;
using FriendPeanut.Application.Features.Manufacturing.Cracking;
using FriendPeanut.Application.Features.Manufacturing.CreateSortingOrder;
using FriendPeanut.Application.Features.Manufacturing.ExecuteSortingOrder;
using FriendPeanut.Application.Features.Manufacturing.ExternalProduction;
using FriendPeanut.Application.Features.Manufacturing.Peeling;
using FriendPeanut.Application.Features.Manufacturing.PostSortingOrder;
using FriendPeanut.Application.Features.Manufacturing.PostSortingOrderAtomic;
using FriendPeanut.Application.Features.Manufacturing.ReconcileSortingOrder;
using FriendPeanut.Application.Features.Manufacturing.RecordSortingCost;
using FriendPeanut.Application.Features.Manufacturing.RecordSortingLoss;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FriendPeanut.Api.Controllers;

/// <summary>
/// Manufacturing and sorting order endpoints (MFG-01..MFG-08).
/// </summary>
[ApiController]
[Route("api/v1/manufacturing")]
[Authorize]
public sealed class ManufacturingController(
    ICommandHandler<CreateSortingOrderCommand, Result<Guid>> createHandler,
    ICommandHandler<PostSortingOrderAtomicCommand, Result<bool>> postAtomicHandler,
    ICommandHandler<RecordSortingLossCommand, Result<bool>> recordLossHandler,
    ExecuteSortingOrderHandler executeHandler,
    PostSortingOrderHandler postHandler,
    ReconcileSortingOrderHandler reconcileHandler,
    RecordSortingCostHandler recordCostHandler,
    ExecutePeelingOrderHandler peelingHandler,
    ExecuteCrackingOrderHandler crackingHandler,
    ExecuteExternalProductionHandler externalProductionHandler) : ControllerBase
{
    [HttpPost("sorting-orders")]
    [Authorize(Policy = PermissionCatalog.ProductionComplete)]
    public async Task<IActionResult> CreateSortingOrder(
        [FromBody] CreateSortingOrderCommand command,
        CancellationToken ct)
    {
        var result = await createHandler.HandleAsync(command, ct);
        return result.IsSuccess
            ? Created($"/api/v1/manufacturing/sorting-orders/{result.Value}", new { id = result.Value })
            : BadRequest(new { error = result.Error });
    }

    [HttpPost("sorting-orders/execute")]
    [Authorize(Policy = PermissionCatalog.ProductionComplete)]
    public async Task<IActionResult> ExecuteSortingOrder(
        [FromBody] ExecuteSortingOrderCommand command,
        CancellationToken ct)
    {
        var result = await executeHandler.HandleAsync(command, ct);
        return result.IsSuccess ? Ok(new { status = "Executed" }) : BadRequest(new { error = result.Error });
    }

    [HttpPost("sorting-orders/post")]
    [Authorize(Policy = PermissionCatalog.ProductionComplete)]
    public async Task<IActionResult> PostSortingOrder(
        [FromBody] PostSortingOrderCommand command,
        CancellationToken ct)
    {
        var result = await postHandler.HandleAsync(command, ct);
        return result.IsSuccess ? Ok(new { status = "Posted" }) : BadRequest(new { error = result.Error });
    }

    [HttpPost("sorting-orders/post-atomic")]
    [Authorize(Policy = PermissionCatalog.ProductionComplete)]
    public async Task<IActionResult> PostSortingOrderAtomic(
        [FromBody] PostSortingOrderAtomicCommand command,
        CancellationToken ct)
    {
        var result = await postAtomicHandler.HandleAsync(command, ct);
        return result.IsSuccess ? Ok(new { posted = result.Value }) : BadRequest(new { error = result.Error });
    }

    [HttpPost("sorting-orders/reconcile")]
    [Authorize(Policy = PermissionCatalog.ProductionComplete)]
    public async Task<IActionResult> ReconcileSortingOrder(
        [FromBody] ReconcileSortingOrderCommand command,
        CancellationToken ct)
    {
        var result = await reconcileHandler.HandleAsync(command, ct);
        return result.IsSuccess ? Ok(new { status = "Reconciled" }) : BadRequest(new { error = result.Error });
    }

    [HttpPost("sorting-orders/costs")]
    [Authorize(Policy = PermissionCatalog.ProductionComplete)]
    public async Task<IActionResult> RecordSortingCost(
        [FromBody] RecordSortingCostCommand command,
        CancellationToken ct)
    {
        var result = await recordCostHandler.HandleAsync(command, ct);
        return result.IsSuccess ? Ok(new { recorded = result.Value }) : BadRequest(new { error = result.Error });
    }

    [HttpPost("sorting-orders/losses")]
    [Authorize(Policy = PermissionCatalog.ProductionComplete)]
    public async Task<IActionResult> RecordSortingLoss(
        [FromBody] RecordSortingLossCommand command,
        CancellationToken ct)
    {
        var result = await recordLossHandler.HandleAsync(command, ct);
        return result.IsSuccess ? Ok(new { recorded = result.Value }) : BadRequest(new { error = result.Error });
    }

    /// <summary>MFG-04: peeling stage.</summary>
    [HttpPost("peeling-orders/execute")]
    [Authorize(Policy = PermissionCatalog.ProductionComplete)]
    public async Task<IActionResult> ExecutePeeling(
        [FromBody] ExecutePeelingOrderCommand command,
        CancellationToken ct)
    {
        var result = await peelingHandler.HandleAsync(command, ct);
        return result.IsSuccess ? Ok(new { status = "Executed" }) : BadRequest(new { error = result.Error });
    }

    /// <summary>MFG-05: cracking stage.</summary>
    [HttpPost("cracking-orders/execute")]
    [Authorize(Policy = PermissionCatalog.ProductionComplete)]
    public async Task<IActionResult> ExecuteCracking(
        [FromBody] ExecuteCrackingOrderCommand command,
        CancellationToken ct)
    {
        var result = await crackingHandler.HandleAsync(command, ct);
        return result.IsSuccess ? Ok(new { status = "Executed" }) : BadRequest(new { error = result.Error });
    }

    /// <summary>MFG-07: external (vendor) production.</summary>
    [HttpPost("external-production/execute")]
    [Authorize(Policy = PermissionCatalog.ProductionComplete)]
    public async Task<IActionResult> ExecuteExternalProduction(
        [FromBody] ExecuteExternalProductionCommand command,
        CancellationToken ct)
    {
        var result = await externalProductionHandler.HandleAsync(command, ct);
        return result.IsSuccess ? Ok(new { status = "Executed" }) : BadRequest(new { error = result.Error });
    }
}
