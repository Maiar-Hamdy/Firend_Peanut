using System.Security.Claims;
using FriendPeanut.Api.Auth;
using FriendPeanut.Api.Middleware;
using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Features.Support;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FriendPeanut.Api.Controllers;

/// <summary>
/// Central TechnicalSupport fleet, telemetry, logs, capability discovery, backup,
/// diagnostic bundles, and typed operations control plane (SUP-01..SUP-12).
/// </summary>
[ApiController]
[Route("api/v1/support")]
[Authorize]
public sealed class SupportController(
    SupportQueryService queryService,
    TelemetryService telemetryService,
    OperationsService operationsService,
    DiagnosticBundleService diagnosticBundleService,
    BackupRecordService backupRecordService) : ControllerBase
{
    public sealed record TelemetryBatchRequest(IReadOnlyList<TelemetryEventInput> Events);
    public sealed record HeartbeatRequest(string? AppVersion, string? AgentVersion, DateTimeOffset ClientObservedAtUtc);
    public sealed record ConfirmOperationRequest(string? Nonce);
    public sealed record ReleasePlanRequest(string Version, string ManifestJson);

    [HttpGet("overview")]
    [Authorize(Policy = PermissionCatalog.SupportOverviewRead)]
    public async Task<IActionResult> GetOverview(CancellationToken ct)
    {
        if (!TryGetCaller(out var callerId, out _)) return Unauthorized();
        var (outcome, overview) = await queryService.GetOverviewAsync(callerId, ct);
        return outcome == SupportOutcome.Done ? Ok(overview) : MapOutcome(outcome);
    }

    [HttpGet("capacity")]
    [Authorize(Policy = PermissionCatalog.SupportOverviewRead)]
    public async Task<IActionResult> GetCapacity(CancellationToken ct)
    {
        if (!TryGetCaller(out var callerId, out _)) return Unauthorized();
        var (outcome, snapshot) = await queryService.GetCapacityAsync(callerId, ct);
        return outcome == SupportOutcome.Done ? Ok(snapshot) : MapOutcome(outcome);
    }

    [HttpGet("devices")]
    [Authorize(Policy = PermissionCatalog.SupportDevicesView)]
    public async Task<IActionResult> GetDevices(CancellationToken ct)
    {
        if (!TryGetCaller(out var callerId, out _)) return Unauthorized();
        var (outcome, devices) = await queryService.GetDevicesAsync(callerId, ct);
        return outcome == SupportOutcome.Done ? Ok(devices) : MapOutcome(outcome);
    }

    [HttpGet("devices/{deviceId:guid}")]
    [Authorize(Policy = PermissionCatalog.SupportDevicesView)]
    public async Task<IActionResult> GetDevice(Guid deviceId, CancellationToken ct)
    {
        if (!TryGetCaller(out var callerId, out _)) return Unauthorized();
        var (outcome, device) = await queryService.GetDeviceAsync(callerId, deviceId, ct);
        return outcome == SupportOutcome.Done ? Ok(device) : MapOutcome(outcome);
    }

    [HttpGet("logs")]
    [Authorize(Policy = PermissionCatalog.SupportLogsRead)]
    public async Task<IActionResult> QueryLogs(
        [FromQuery] Guid? deviceId,
        [FromQuery] Guid? sessionId,
        [FromQuery] string? level,
        [FromQuery] string? traceId,
        [FromQuery] string? component,
        [FromQuery] DateTimeOffset? fromUtc,
        [FromQuery] DateTimeOffset? toUtc,
        [FromQuery] long cursorTicks = 0,
        [FromQuery] Guid? cursorId = null,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        if (!TryGetCaller(out var callerId, out _)) return Unauthorized();
        var boundedPageSize = Math.Clamp(pageSize, 1, 100);
        var filter = new LogQueryFilter(
            deviceId, sessionId, level, traceId, component, fromUtc, toUtc, cursorTicks, cursorId);
        var (outcome, result) = await queryService.QueryLogsAsync(callerId, filter, boundedPageSize, ct);
        return outcome == SupportOutcome.Done ? Ok(result) : MapOutcome(outcome);
    }

    [HttpPost("devices/{deviceId:guid}/telemetry")]
    public async Task<IActionResult> IngestTelemetry(
        Guid deviceId,
        [FromBody] TelemetryBatchRequest body,
        CancellationToken ct)
    {
        if (!TryGetCaller(out var callerId, out _)) return Unauthorized();
        var result = await telemetryService.IngestAsync(
            callerId, deviceId, body.Events ?? [], GetCorrelationId(), ct);

        return result.Outcome switch
        {
            TelemetryOutcome.Done => Ok(result),
            TelemetryOutcome.Forbidden => Forbid(),
            TelemetryOutcome.NotFound => NotFound(),
            _ => BadRequest(result)
        };
    }

    [HttpPost("devices/{deviceId:guid}/heartbeat")]
    public async Task<IActionResult> RecordHeartbeat(
        Guid deviceId,
        [FromBody] HeartbeatRequest body,
        CancellationToken ct)
    {
        if (!TryGetCaller(out var callerId, out _)) return Unauthorized();
        var outcome = await telemetryService.RecordHeartbeatAsync(
            callerId, deviceId, body.AppVersion, body.AgentVersion, body.ClientObservedAtUtc, GetCorrelationId(), ct);

        return outcome switch
        {
            TelemetryOutcome.Done => NoContent(),
            TelemetryOutcome.Forbidden => Forbid(),
            TelemetryOutcome.NotFound => NotFound(),
            _ => BadRequest()
        };
    }

    [HttpGet("network/targets")]
    [Authorize(Policy = PermissionCatalog.SupportNetworkRead)]
    public async Task<IActionResult> GetNetworkTargets(CancellationToken ct)
    {
        if (!TryGetCaller(out var callerId, out _)) return Unauthorized();
        var (outcome, assets) = await queryService.GetNetworkTargetsAsync(callerId, ct);
        return outcome == SupportOutcome.Done ? Ok(assets) : MapOutcome(outcome);
    }

    [HttpGet("network/targets/{assetId:guid}/capabilities")]
    [Authorize(Policy = PermissionCatalog.SupportNetworkRead)]
    public async Task<IActionResult> GetCapabilities(Guid assetId, CancellationToken ct)
    {
        if (!TryGetCaller(out var callerId, out _)) return Unauthorized();
        var (outcome, caps) = await queryService.GetCapabilitiesAsync(callerId, assetId, ct);
        return outcome == SupportOutcome.Done ? Ok(caps) : MapOutcome(outcome);
    }

    [HttpPost("network/previews")]
    [Authorize(Policy = PermissionCatalog.SupportNetworkPlan)]
    public async Task<IActionResult> CreatePreview(
        [FromBody] OperationsService.PreviewCommand command,
        CancellationToken ct)
    {
        if (!TryGetCaller(out var callerId, out _)) return Unauthorized();
        var (outcome, plan) = await operationsService.CreatePreviewAsync(callerId, command, GetCorrelationId(), ct);
        return outcome == SupportOutcome.Done ? Ok(plan) : MapOutcome(outcome);
    }

    [HttpGet("vpn/state")]
    [Authorize(Policy = PermissionCatalog.SupportVpnRead)]
    public async Task<IActionResult> GetVpnState(CancellationToken ct)
    {
        if (!TryGetCaller(out var callerId, out _)) return Unauthorized();
        var (outcome, state) = await queryService.GetVpnStateAsync(callerId, ct);
        return outcome == SupportOutcome.Done ? Ok(state) : MapOutcome(outcome);
    }

    [HttpGet("backups/runs")]
    [Authorize(Policy = PermissionCatalog.SupportBackupRead)]
    public async Task<IActionResult> GetBackupRuns(CancellationToken ct)
    {
        if (!TryGetCaller(out var callerId, out _)) return Unauthorized();
        var (outcome, runs) = await queryService.GetBackupRunsAsync(callerId, ct);
        return outcome == SupportOutcome.Done ? Ok(runs) : MapOutcome(outcome);
    }

    [HttpPost("backups/runs")]
    [Authorize(Policy = PermissionCatalog.SupportBackupRun)]
    public async Task<IActionResult> RecordBackupRun(
        [FromBody] BackupRecordService.BackupRunCommand command,
        CancellationToken ct)
    {
        if (!TryGetCaller(out var callerId, out _)) return Unauthorized();
        var outcome = await backupRecordService.RecordBackupRunAsync(callerId, command, GetCorrelationId(), ct);
        return outcome == SupportOutcome.Done ? NoContent() : MapOutcome(outcome);
    }

    [HttpGet("backups/restore-drills")]
    [Authorize(Policy = PermissionCatalog.SupportBackupRead)]
    public async Task<IActionResult> GetRestoreDrills(CancellationToken ct)
    {
        if (!TryGetCaller(out var callerId, out _)) return Unauthorized();
        var (outcome, drills) = await queryService.GetRestoreDrillsAsync(callerId, ct);
        return outcome == SupportOutcome.Done ? Ok(drills) : MapOutcome(outcome);
    }

    [HttpPost("backups/restore-drills")]
    [Authorize(Policy = PermissionCatalog.SupportRestorePlan)]
    public async Task<IActionResult> RecordRestoreDrill(
        [FromBody] BackupRecordService.RestoreDrillCommand command,
        CancellationToken ct)
    {
        if (!TryGetCaller(out var callerId, out _)) return Unauthorized();
        var outcome = await backupRecordService.RecordRestoreDrillAsync(callerId, command, GetCorrelationId(), ct);
        return outcome == SupportOutcome.Done ? NoContent() : MapOutcome(outcome);
    }

    [HttpPost("operations")]
    public async Task<IActionResult> CreateOperation(
        [FromBody] OperationsService.CreateOperationCommand command,
        CancellationToken ct)
    {
        if (!TryGetCaller(out var callerId, out var sessionId)) return Unauthorized();
        var (outcome, job) = await operationsService.CreateOperationAsync(
            callerId, sessionId, command, GetCorrelationId(), ct);
        return outcome == SupportOutcome.Done && job is not null
            ? Created($"/api/v1/support/operations/{job.Id}", job)
            : MapOutcome(outcome);
    }

    [HttpGet("operations/{jobId:guid}")]
    [Authorize(Policy = PermissionCatalog.SupportOverviewRead)]
    public async Task<IActionResult> GetOperation(Guid jobId, CancellationToken ct)
    {
        if (!TryGetCaller(out var callerId, out _)) return Unauthorized();
        var (outcome, detail) = await queryService.GetOperationAsync(callerId, jobId, ct);
        if (outcome != SupportOutcome.Done || detail is null) return MapOutcome(outcome);
        return Ok(new { job = detail.Value.Job, steps = detail.Value.Steps });
    }

    [HttpPost("operations/{jobId:guid}/cancel")]
    public async Task<IActionResult> CancelOperation(Guid jobId, CancellationToken ct)
    {
        if (!TryGetCaller(out var callerId, out _)) return Unauthorized();
        var outcome = await operationsService.CancelAsync(callerId, jobId, GetCorrelationId(), ct);
        return outcome == SupportOutcome.Done ? NoContent() : MapOutcome(outcome);
    }

    [HttpPost("operations/{jobId:guid}/confirm")]
    public async Task<IActionResult> ConfirmOperation(
        Guid jobId,
        [FromBody] ConfirmOperationRequest body,
        CancellationToken ct)
    {
        if (!TryGetCaller(out var callerId, out _)) return Unauthorized();
        var outcome = await operationsService.ConfirmAsync(callerId, jobId, body.Nonce, GetCorrelationId(), ct);
        return outcome == SupportOutcome.Done ? NoContent() : MapOutcome(outcome);
    }

    [HttpPost("releases")]
    [Authorize(Policy = PermissionCatalog.SupportUpdatesPlan)]
    public async Task<IActionResult> CreateReleasePlan([FromBody] ReleasePlanRequest body, CancellationToken ct)
    {
        if (!TryGetCaller(out var callerId, out _)) return Unauthorized();
        var (outcome, job) = await operationsService.CreateReleasePlanAsync(
            callerId, body.Version, body.ManifestJson, GetCorrelationId(), ct);
        return outcome == SupportOutcome.Done ? Ok(job) : MapOutcome(outcome);
    }

    [HttpPost("diagnostics/bundles")]
    [Authorize(Policy = PermissionCatalog.SupportDiagnosticsExport)]
    public async Task<IActionResult> CreateDiagnosticBundle(
        [FromBody] DiagnosticBundleService.BundleCommand command,
        CancellationToken ct)
    {
        if (!TryGetCaller(out var callerId, out _)) return Unauthorized();
        var (outcome, bundle) = await diagnosticBundleService.CreateAsync(callerId, command, GetCorrelationId(), ct);
        return outcome == SupportOutcome.Done ? Ok(bundle) : MapOutcome(outcome);
    }

    private IActionResult MapOutcome(SupportOutcome outcome) => outcome switch
    {
        SupportOutcome.Forbidden => Forbid(),
        SupportOutcome.NotFound => NotFound(),
        SupportOutcome.ValidationFailed => BadRequest(new { code = "VALIDATION_FAILED" }),
        SupportOutcome.StepUpRequired => StatusCode(StatusCodes.Status403Forbidden, new
        {
            code = "STEP_UP_REQUIRED",
            detail = "Recent MFA step-up verification is required (AUTH-02 / SUP-11)."
        }),
        SupportOutcome.Conflict => Conflict(new { code = "CONFLICT" }),
        SupportOutcome.GatewayUnavailable => StatusCode(StatusCodes.Status503ServiceUnavailable, new
        {
            code = "GATEWAY_UNAVAILABLE",
            detail = "The privileged operations gateway is currently unavailable."
        }),
        SupportOutcome.NotActionable => Conflict(new { code = "NOT_ACTIONABLE" }),
        _ => StatusCode(StatusCodes.Status500InternalServerError)
    };

    private bool TryGetCaller(out Guid userId, out Guid sessionId)
    {
        userId = Guid.Empty;
        sessionId = Guid.Empty;

        var uidRaw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var sidRaw = User.FindFirstValue(AccessTokenAuthenticationMiddleware.SessionIdClaim);
        return Guid.TryParse(uidRaw, out userId) && userId != Guid.Empty &&
               Guid.TryParse(sidRaw, out sessionId) && sessionId != Guid.Empty;
    }

    private string GetCorrelationId() =>
        HttpContext.Items.TryGetValue(CorrelationIdMiddleware.ItemKey, out var value)
            ? value?.ToString() ?? HttpContext.TraceIdentifier
            : HttpContext.TraceIdentifier;
}
