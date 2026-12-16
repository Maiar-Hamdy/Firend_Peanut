using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;
using FriendPeanut.Domain.Support;

namespace FriendPeanut.Application.Features.Support;

/// <summary>
/// SUP-04/05/06/10 control plane (API side): typed previews with plan hash,
/// durable operations jobs, pre-apply cancellation, confirmation boundary.
/// Execution is delegated to <see cref="IOperationsGateway"/>; the production
/// gateway truthfully reports unavailable until the Yousef-owned broker and
/// adapters exist, and privileged submission additionally requires step-up
/// MFA (AUTH-02, blocked) — both gates fail closed, nothing is simulated.
/// SUP-11 audit: every transition writes its audit event with the job.
 /// </summary>
public sealed class OperationsService(
    ResourceAuthorizationService authorizationService,
    IUserAccountStore userAccountStore,
    ISupportReadStore readStore,
    IOperationsStore operationsStore,
    IOperationsGateway gateway,
    IMfaStepUpValidator stepUpValidator,
    IAuditRecorder auditRecorder,
    IClock clock,
    IUnitOfWork unitOfWork)
{
    public sealed record PreviewCommand(
        Guid TargetAssetId,
        string ExpectedObservedVersion,
        IReadOnlyDictionary<string, string> DesiredConfiguration);

    public sealed record CreateOperationCommand(
        string OperationType,
        Guid TargetAssetId,
        Guid? PlanId,
        IReadOnlyDictionary<string, string>? Parameters,
        string Reason);

    public async Task<(SupportOutcome Outcome, NetworkChangePlan? Plan)> CreatePreviewAsync(
        Guid callerUserId,
        PreviewCommand command,
        string? traceId,
        CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.SupportNetworkPlan, cancellationToken))
        {
            return (SupportOutcome.Forbidden, null);
        }

        var asset = await readStore.FindAssetAsync(command.TargetAssetId, cancellationToken);
        if (asset is null)
        {
            return (SupportOutcome.NotFound, null);
        }

        if (asset.ObservedVersion is null ||
            !string.Equals(asset.ObservedVersion, command.ExpectedObservedVersion, StringComparison.Ordinal))
        {
            return (SupportOutcome.Conflict, null);
        }

        var desiredJson = CanonicalJson(command.DesiredConfiguration);
        var plan = new NetworkChangePlan(
            Guid.NewGuid(),
            asset.Id,
            desiredJson,
            command.ExpectedObservedVersion,
            Hash(desiredJson),
            callerUserId,
            clock.UtcNow);
        operationsStore.AddPlan(plan);
        Record(callerUserId, "support.network.preview_created", plan.Id.ToString(), traceId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return (SupportOutcome.Done, plan);
    }

    public async Task<(SupportOutcome Outcome, OperationsJob? Job)> CreateOperationAsync(
        Guid callerUserId,
        Guid sessionId,
        CreateOperationCommand command,
        string? traceId,
        CancellationToken cancellationToken)
    {
        var permission = SupportQueryService.OperationPermissionFor(command.OperationType);
        if (permission is null)
        {
            return (SupportOutcome.ValidationFailed, null);
        }

        var access = await authorizationService.LoadAsync(callerUserId, cancellationToken);
        if (access is null || !ResourceAuthorizationService.HasPermission(access, permission))
        {
            return (SupportOutcome.Forbidden, null);
        }

        var caller = await LoadCallerAsync(callerUserId, cancellationToken);
        if (caller is null || !stepUpValidator.IsSatisfied(caller))
        {
            // SUP-11: privileged operations require recent step-up MFA.
            // AUTH-02 is blocked (I-3), so this gate fails closed for now.
            return (SupportOutcome.StepUpRequired, null);
        }

        if (await readStore.FindAssetAsync(command.TargetAssetId, cancellationToken) is null)
        {
            return (SupportOutcome.NotFound, null);
        }

        NetworkChangePlan? plan = null;
        if (command.OperationType == "network.change")
        {
            if (command.PlanId is null)
            {
                return (SupportOutcome.ValidationFailed, null);
            }

            plan = await operationsStore.FindPlanAsync(command.PlanId.Value, cancellationToken);
            if (plan is null || plan.TargetAssetId != command.TargetAssetId)
            {
                return (SupportOutcome.NotFound, null);
            }
        }

        var parametersJson = CanonicalJson(command.Parameters ?? new Dictionary<string, string>());
        var now = clock.UtcNow;
        var job = new OperationsJob(
            Guid.NewGuid(),
            command.OperationType,
            command.TargetAssetId,
            callerUserId,
            sessionId,
            plan?.Id,
            parametersJson,
            plan?.PlanHash ?? Hash(parametersJson),
            command.Reason,
            now);

        // External submission happens BEFORE persistence of the final state:
        // no database transaction is held open across the gateway call.
        var submission = await gateway.SubmitAsync(job, cancellationToken);
        if (submission.Status == GatewaySubmissionStatus.Unavailable)
        {
            job.MarkFailed(submission.ErrorCode ?? "OPERATIONS_ADAPTER_UNAVAILABLE", "gateway_unavailable", now);
            operationsStore.AddJob(job);
            operationsStore.AddStep(new OperationsJobStep(
                Guid.NewGuid(), job.Id, "gateway_unavailable", submission.ErrorCode, now));
            Record(callerUserId, "support.operation.failed", job.Id.ToString(), traceId);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return (SupportOutcome.GatewayUnavailable, job);
        }

        operationsStore.AddJob(job);
        operationsStore.AddStep(new OperationsJobStep(Guid.NewGuid(), job.Id, "queued", null, now));
        Record(callerUserId, "support.operation.queued", job.Id.ToString(), traceId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return (SupportOutcome.Done, job);
    }

    public async Task<SupportOutcome> CancelAsync(
        Guid callerUserId, Guid jobId, string? traceId, CancellationToken cancellationToken)
    {
        var job = await operationsStore.FindJobAsync(jobId, cancellationToken);
        if (job is null)
        {
            return SupportOutcome.NotFound;
        }

        var permission = SupportQueryService.OperationPermissionFor(job.OperationType);
        var access = await authorizationService.LoadAsync(callerUserId, cancellationToken);
        if (access is null || permission is null ||
            !ResourceAuthorizationService.HasPermission(access, permission))
        {
            return SupportOutcome.Forbidden;
        }

        if (!job.IsCancellable)
        {
            return SupportOutcome.NotActionable;
        }

        var now = clock.UtcNow;
        job.MarkCancelled(now);
        operationsStore.AddStep(new OperationsJobStep(Guid.NewGuid(), job.Id, "cancelled_before_apply", null, now));
        Record(callerUserId, "support.operation.cancelled", job.Id.ToString(), traceId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return SupportOutcome.Done;
    }

    public async Task<SupportOutcome> ConfirmAsync(
        Guid callerUserId,
        Guid jobId,
        string? nonce,
        string? traceId,
        CancellationToken cancellationToken)
    {
        var job = await operationsStore.FindJobAsync(jobId, cancellationToken);
        if (job is null)
        {
            return SupportOutcome.NotFound;
        }

        var permission = SupportQueryService.OperationPermissionFor(job.OperationType);
        var access = await authorizationService.LoadAsync(callerUserId, cancellationToken);
        if (access is null || permission is null ||
            !ResourceAuthorizationService.HasPermission(access, permission) ||
            job.ActorUserId != callerUserId)
        {
            return SupportOutcome.Forbidden;
        }

        var caller = await LoadCallerAsync(callerUserId, cancellationToken);
        if (caller is null || !stepUpValidator.IsSatisfied(caller))
        {
            return SupportOutcome.StepUpRequired;
        }

        // Confirmation is only meaningful for a broker-driven job awaiting
        // it; no such execution exists until the broker lands (SUP-06).
        return SupportOutcome.GatewayUnavailable;
    }

    private Task<User?> LoadCallerAsync(Guid callerUserId, CancellationToken cancellationToken) =>
        userAccountStore.FindByIdAsync(callerUserId, cancellationToken);

    /// <summary>
    /// SUP-10 release planning: records the signed-manifest reference and a
    /// queued release job only after permission + step-up pass. Step-up is
    /// currently blocked (AUTH-02), so planning fails closed with
    /// <see cref="SupportOutcome.StepUpRequired"/> and records nothing.
    /// </summary>
    public async Task<(SupportOutcome Outcome, ReleaseJob? Job)> CreateReleasePlanAsync(
        Guid callerUserId,
        string version,
        string manifestJson,
        string? traceId,
        CancellationToken cancellationToken)
    {
        var access = await authorizationService.LoadAsync(callerUserId, cancellationToken);
        if (access is null ||
            !ResourceAuthorizationService.HasPermission(access, PermissionCatalog.SupportUpdatesPlan))
        {
            return (SupportOutcome.Forbidden, null);
        }

        var caller = await LoadCallerAsync(callerUserId, cancellationToken);
        if (caller is null || !stepUpValidator.IsSatisfied(caller))
        {
            return (SupportOutcome.StepUpRequired, null);
        }

        var now = clock.UtcNow;
        var manifest = new ReleaseManifest(Guid.NewGuid(), version, manifestJson, now);
        var job = new ReleaseJob(Guid.NewGuid(), manifest.Id, "Queued", callerUserId, now);
        operationsStore.AddReleaseManifest(manifest, job);
        Record(callerUserId, "support.release.planned", job.Id.ToString(), traceId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return (SupportOutcome.Done, job);
    }

    private async Task<bool> CallerHasAsync(Guid callerUserId, string permission, CancellationToken ct)
    {
        var access = await authorizationService.LoadAsync(callerUserId, ct);
        return access is not null && ResourceAuthorizationService.HasPermission(access, permission);
    }

    private void Record(Guid actorUserId, string action, string? target, string? traceId) =>
        auditRecorder.Record(new SecurityAuditEvent(clock.UtcNow, actorUserId, action, target, traceId));

    internal static string CanonicalJson(IReadOnlyDictionary<string, string> values)
    {
        var sorted = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (key, value) in values)
        {
            sorted[key] = value;
        }

        return JsonSerializer.Serialize(sorted);
    }

    internal static string Hash(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
}

/// <summary>
/// SUP-03 diagnostic bundles: scoped, redacted (redaction happened at
/// ingestion), bounded export persisted as one bounded text artifact.
/// </summary>
public sealed class DiagnosticBundleService(
    ResourceAuthorizationService authorizationService,
    ITelemetryStore telemetryStore,
    IDiagnosticBundleStore bundleStore,
    IAuditRecorder auditRecorder,
    IClock clock,
    IUnitOfWork unitOfWork,
    SupportTelemetryOptions options)
{
    public sealed record BundleCommand(
        Guid? DeviceId,
        string? TraceId,
        string? Component,
        string? Level,
        DateTimeOffset? FromUtc,
        DateTimeOffset? ToUtc);

    public async Task<(SupportOutcome Outcome, DiagnosticBundleJob? Bundle)> CreateAsync(
        Guid callerUserId,
        BundleCommand command,
        string? traceId,
        CancellationToken cancellationToken)
    {
        var access = await authorizationService.LoadAsync(callerUserId, cancellationToken);
        if (access is null ||
            !ResourceAuthorizationService.HasPermission(access, PermissionCatalog.SupportDiagnosticsExport))
        {
            return (SupportOutcome.Forbidden, null);
        }

        var filter = new LogQueryFilter(
            command.DeviceId, null, command.Level, command.TraceId, command.Component,
            command.FromUtc, command.ToUtc, 0, null);
        var rows = await telemetryStore.QueryEventsAsync(filter, options.MaxBundleEvents + 1, cancellationToken);
        var truncated = rows.Count > options.MaxBundleEvents;
        if (truncated)
        {
            rows = rows.Take(options.MaxBundleEvents).ToArray();
        }

        var lines = rows.Select(e => JsonSerializer.Serialize(new
        {
            eventId = e.Id,
            deviceId = e.DeviceId,
            streamId = e.StreamId,
            sequence = e.Sequence,
            sessionId = e.SessionId,
            appVersion = e.AppVersion,
            platform = e.Platform,
            component = e.Component,
            level = e.Level,
            eventCode = e.EventCode,
            message = e.Message,
            properties = e.PropertiesJson is null
                ? null
                : JsonSerializer.Deserialize<Dictionary<string, string>>(e.PropertiesJson),
            traceId = e.TraceId,
            clientOccurredAtUtc = e.ClientOccurredAtUtc,
            serverReceivedAtUtc = e.ServerReceivedAtUtc,
        }));
        var content = string.Join("\n", lines);
        var summary = $"device={command.DeviceId?.ToString() ?? "*"} trace={command.TraceId ?? "*"} component={command.Component ?? "*"} level={command.Level ?? "*"} truncated={truncated}";

        var bundle = new DiagnosticBundleJob(
            Guid.NewGuid(), callerUserId, summary, rows.Count, content, clock.UtcNow);
        bundleStore.AddBundle(bundle);
        auditRecorder.Record(new SecurityAuditEvent(
            clock.UtcNow, callerUserId, "support.diagnostics.exported", bundle.Id.ToString(), traceId));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return (SupportOutcome.Done, bundle);
    }
}
