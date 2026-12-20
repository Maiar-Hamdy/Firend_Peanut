using System.Security.Claims;
using FriendPeanut.Api.Middleware;
using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Features.Support;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FriendPeanut.Api.Controllers;

/// <summary>
/// Legacy Access/data migration staging, validation, reconciliation, and cutover gate APIs
/// (OPS-05, OPS-06).
/// </summary>
[ApiController]
[Route("api/v1/imports")]
[Authorize]
public sealed class LegacyImportController(LegacyImportService importService) : ControllerBase
{
    public sealed record CreateBatchRequest(string SourceName, string SourceFingerprint);
    public sealed record StageRowsRequest(IReadOnlyList<ImportStageRowInput> Rows);
    public sealed record ReconcileRequest(IReadOnlyDictionary<string, string> ExpectedTotals);
    public sealed record ExtractRequest(string SourcePath);

    [HttpPost("batches")]
    [Authorize(Policy = PermissionCatalog.OpsImportManage)]
    public async Task<IActionResult> CreateBatch([FromBody] CreateBatchRequest body, CancellationToken ct)
    {
        if (!TryGetCallerId(out var callerId)) return Unauthorized();
        var (outcome, batch) = await importService.CreateBatchAsync(
            callerId, body.SourceName, body.SourceFingerprint, GetCorrelationId(), ct);
        return outcome == SupportOutcome.Done && batch is not null
            ? Created($"/api/v1/imports/batches/{batch.Id}", batch)
            : MapOutcome(outcome);
    }

    [HttpGet("batches/{batchId:guid}")]
    [Authorize(Policy = PermissionCatalog.OpsImportManage)]
    public async Task<IActionResult> GetBatch(Guid batchId, CancellationToken ct)
    {
        if (!TryGetCallerId(out var callerId)) return Unauthorized();
        var (outcome, view) = await importService.GetBatchAsync(callerId, batchId, ct);
        return outcome == SupportOutcome.Done ? Ok(view) : MapOutcome(outcome);
    }

    [HttpPost("batches/{batchId:guid}/rows")]
    [Authorize(Policy = PermissionCatalog.OpsImportManage)]
    public async Task<IActionResult> StageRows(Guid batchId, [FromBody] StageRowsRequest body, CancellationToken ct)
    {
        if (!TryGetCallerId(out var callerId)) return Unauthorized();
        var result = await importService.StageRowsAsync(
            callerId, batchId, body.Rows ?? [], GetCorrelationId(), ct);
        return result.Outcome == SupportOutcome.Done ? Ok(result) : MapOutcome(result.Outcome);
    }

    [HttpPost("batches/{batchId:guid}/validate")]
    [Authorize(Policy = PermissionCatalog.OpsImportManage)]
    public async Task<IActionResult> ValidateBatch(Guid batchId, CancellationToken ct)
    {
        if (!TryGetCallerId(out var callerId)) return Unauthorized();
        var (outcome, valid, invalid) = await importService.ValidateAsync(callerId, batchId, GetCorrelationId(), ct);
        return outcome == SupportOutcome.Done ? Ok(new { valid, invalid }) : MapOutcome(outcome);
    }

    [HttpPost("batches/{batchId:guid}/reconcile")]
    [Authorize(Policy = PermissionCatalog.OpsImportManage)]
    public async Task<IActionResult> Reconcile(Guid batchId, [FromBody] ReconcileRequest body, CancellationToken ct)
    {
        if (!TryGetCallerId(out var callerId)) return Unauthorized();
        var (outcome, report) = await importService.ReconcileAsync(
            callerId, batchId, body.ExpectedTotals ?? new Dictionary<string, string>(), GetCorrelationId(), ct);
        return outcome == SupportOutcome.Done ? Ok(report) : MapOutcome(outcome);
    }

    [HttpPost("batches/{batchId:guid}/accept")]
    [Authorize(Policy = PermissionCatalog.OpsReconciliationAccept)]
    public async Task<IActionResult> Accept(Guid batchId, CancellationToken ct)
    {
        if (!TryGetCallerId(out var callerId)) return Unauthorized();
        var outcome = await importService.AcceptAsync(callerId, batchId, GetCorrelationId(), ct);
        return outcome == SupportOutcome.Done ? NoContent() : MapOutcome(outcome);
    }

    [HttpPost("batches/{batchId:guid}/cutover-ready")]
    [Authorize(Policy = PermissionCatalog.OpsReconciliationAccept)]
    public async Task<IActionResult> MarkCutoverReady(Guid batchId, CancellationToken ct)
    {
        if (!TryGetCallerId(out var callerId)) return Unauthorized();
        var outcome = await importService.MarkCutoverReadyAsync(callerId, batchId, GetCorrelationId(), ct);
        return outcome == SupportOutcome.Done ? NoContent() : MapOutcome(outcome);
    }

    [HttpPost("batches/{batchId:guid}/extract")]
    [Authorize(Policy = PermissionCatalog.OpsImportManage)]
    public async Task<IActionResult> Extract(Guid batchId, [FromBody] ExtractRequest body, CancellationToken ct)
    {
        if (!TryGetCallerId(out var callerId)) return Unauthorized();
        var outcome = await importService.ExtractIntoBatchAsync(
            callerId, batchId, body.SourcePath, GetCorrelationId(), ct);
        return outcome == SupportOutcome.Done ? NoContent() : MapOutcome(outcome);
    }

    private IActionResult MapOutcome(SupportOutcome outcome) => outcome switch
    {
        SupportOutcome.Forbidden => Forbid(),
        SupportOutcome.NotFound => NotFound(),
        SupportOutcome.ValidationFailed => BadRequest(new { code = "VALIDATION_FAILED" }),
        SupportOutcome.Conflict => Conflict(new { code = "RECONCILIATION_CONFLICT" }),
        SupportOutcome.GatewayUnavailable => StatusCode(StatusCodes.Status503ServiceUnavailable, new
        {
            code = "EXTRACTOR_UNAVAILABLE",
            detail = "Legacy source extraction provider is unavailable in this environment."
        }),
        SupportOutcome.NotActionable => Conflict(new { code = "NOT_ACTIONABLE" }),
        _ => StatusCode(StatusCodes.Status500InternalServerError)
    };

    private bool TryGetCallerId(out Guid userId)
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out userId) && userId != Guid.Empty;
    }

    private string GetCorrelationId() =>
        HttpContext.Items.TryGetValue(CorrelationIdMiddleware.ItemKey, out var value)
            ? value?.ToString() ?? HttpContext.TraceIdentifier
            : HttpContext.TraceIdentifier;
}
