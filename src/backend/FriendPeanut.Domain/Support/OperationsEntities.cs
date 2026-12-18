namespace FriendPeanut.Domain.Support;

/// <summary>Durable operations-job lifecycle (ARCH §9 state machine).</summary>
public enum OperationsJobState
{
    Draft,
    Validated,
    Queued,
    Applying,
    AwaitingConfirmation,
    Confirmed,
    Failed,
    Expired,
    RolledBack,
    RecoveryRequired,
}

/// <summary>Typed network change preview/plan with immutable plan hash (NETSEC §7).</summary>
public sealed class NetworkChangePlan
{
    private NetworkChangePlan()
    {
    }

    public NetworkChangePlan(
        Guid id,
        Guid targetAssetId,
        string desiredConfigurationJson,
        string expectedObservedVersion,
        string planHash,
        Guid createdByUserId,
        DateTimeOffset createdAtUtc)
    {
        Id = id;
        TargetAssetId = targetAssetId;
        DesiredConfigurationJson = desiredConfigurationJson;
        ExpectedObservedVersion = expectedObservedVersion;
        PlanHash = planHash;
        CreatedByUserId = createdByUserId;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid TargetAssetId { get; private set; }

    public string DesiredConfigurationJson { get; private set; } = string.Empty;

    public string ExpectedObservedVersion { get; private set; } = string.Empty;

    public string PlanHash { get; private set; } = string.Empty;

    public Guid CreatedByUserId { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }
}

/// <summary>
/// Durable typed operations job (API §6/§7, DATA §7). The request payload is
/// immutable once queued; progress is recorded as steps. Execution itself is
/// delegated to the Operations Broker / endpoint adapters (Yousef-owned):
/// this record honestly tracks that boundary instead of simulating it.
/// </summary>
public sealed class OperationsJob
{
    private OperationsJob()
    {
    }

    public OperationsJob(
        Guid id,
        string operationType,
        Guid targetAssetId,
        Guid actorUserId,
        Guid? sessionId,
        Guid? planId,
        string parametersJson,
        string planHash,
        string reason,
        DateTimeOffset createdAtUtc)
    {
        Id = id;
        OperationType = operationType;
        TargetAssetId = targetAssetId;
        ActorUserId = actorUserId;
        SessionId = sessionId;
        PlanId = planId;
        ParametersJson = parametersJson;
        PlanHash = planHash;
        Reason = reason;
        State = OperationsJobState.Queued;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public string OperationType { get; private set; } = string.Empty;

    public Guid TargetAssetId { get; private set; }

    public Guid ActorUserId { get; private set; }

    public Guid? SessionId { get; private set; }

    public Guid? PlanId { get; private set; }

    public string ParametersJson { get; private set; } = string.Empty;

    public string PlanHash { get; private set; } = string.Empty;

    public string Reason { get; private set; } = string.Empty;

    public OperationsJobState State { get; private set; }

    public string? ErrorCode { get; private set; }

    public string? StepCode { get; private set; }

    public bool RollbackArmed { get; private set; }

    public bool ConfirmationRequired { get; private set; }

    public string? ConfirmationNonceHash { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public DateTimeOffset? StartedAtUtc { get; private set; }

    public DateTimeOffset? CompletedAtUtc { get; private set; }

    public bool IsCancellable => State is OperationsJobState.Draft or OperationsJobState.Validated or OperationsJobState.Queued;

    public void MarkFailed(string errorCode, string stepCode, DateTimeOffset nowUtc)
    {
        State = OperationsJobState.Failed;
        ErrorCode = errorCode;
        StepCode = stepCode;
        CompletedAtUtc = nowUtc;
        UpdatedAtUtc = nowUtc;
    }

    public void MarkCancelled(DateTimeOffset nowUtc)
    {
        State = OperationsJobState.Failed;
        ErrorCode = "CANCELLED";
        StepCode = "cancelled_before_apply";
        CompletedAtUtc = nowUtc;
        UpdatedAtUtc = nowUtc;
    }
}

/// <summary>One observed step of an operations job (immutable record, DATA §7).</summary>
public sealed class OperationsJobStep
{
    private OperationsJobStep()
    {
    }

    public OperationsJobStep(Guid id, Guid jobId, string stepCode, string? detail, DateTimeOffset occurredAtUtc)
    {
        Id = id;
        JobId = jobId;
        StepCode = stepCode;
        Detail = detail;
        OccurredAtUtc = occurredAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid JobId { get; private set; }

    public string StepCode { get; private set; } = string.Empty;

    public string? Detail { get; private set; }

    public DateTimeOffset OccurredAtUtc { get; private set; }
}

/// <summary>Durable replay protection for broker nonces (DATA §7): one row per used nonce, unique.</summary>
public sealed class UsedOperationNonce
{
    private UsedOperationNonce()
    {
    }

    public UsedOperationNonce(Guid id, Guid jobId, string nonceHash, DateTimeOffset usedAtUtc)
    {
        Id = id;
        JobId = jobId;
        NonceHash = nonceHash;
        UsedAtUtc = usedAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid JobId { get; private set; }

    public string NonceHash { get; private set; } = string.Empty;

    public DateTimeOffset UsedAtUtc { get; private set; }
}

/// <summary>Backup run record (SUP-09; DATA §7). Recording a run never claims a backup happened.</summary>
public sealed class BackupRun
{
    private BackupRun()
    {
    }

    public BackupRun(Guid id, string status, string? artifactReference, long? sizeBytes, string? error, DateTimeOffset startedAtUtc, DateTimeOffset? completedAtUtc)
    {
        Id = id;
        Status = status;
        ArtifactReference = artifactReference;
        SizeBytes = sizeBytes;
        Error = error;
        StartedAtUtc = startedAtUtc;
        CompletedAtUtc = completedAtUtc;
    }

    public Guid Id { get; private set; }

    public string Status { get; private set; } = string.Empty;

    public string? ArtifactReference { get; private set; }

    public long? SizeBytes { get; private set; }

    public string? Error { get; private set; }

    public DateTimeOffset StartedAtUtc { get; private set; }

    public DateTimeOffset? CompletedAtUtc { get; private set; }
}

/// <summary>Isolated restore-drill record with measured outcome (SUP-09).</summary>
public sealed class RestoreDrill
{
    private RestoreDrill()
    {
    }

    public RestoreDrill(
        Guid id,
        string status,
        string? detail,
        DateTimeOffset startedAtUtc,
        DateTimeOffset? completedAtUtc,
        long? measuredDurationSeconds = null,
        decimal? measuredRpoMinutes = null)
    {
        Id = id;
        Status = status;
        Detail = detail;
        StartedAtUtc = startedAtUtc;
        CompletedAtUtc = completedAtUtc;
        MeasuredDurationSeconds = measuredDurationSeconds;
        MeasuredRpoMinutes = measuredRpoMinutes;
    }

    public Guid Id { get; private set; }

    public string Status { get; private set; } = string.Empty;

    public string? Detail { get; private set; }

    public DateTimeOffset StartedAtUtc { get; private set; }

    public DateTimeOffset? CompletedAtUtc { get; private set; }

    /// <summary>Measured elapsed recovery time (OPS-07) — recorded from a real drill, never inferred.</summary>
    public long? MeasuredDurationSeconds { get; private set; }

    /// <summary>Measured recovery point (minutes of data loss) from a real drill (OPS-07).</summary>
    public decimal? MeasuredRpoMinutes { get; private set; }
}

/// <summary>Signed release manifest record (SUP-10).</summary>
public sealed class ReleaseManifest
{
    private ReleaseManifest()
    {
    }

    public ReleaseManifest(Guid id, string version, string manifestJson, DateTimeOffset createdAtUtc)
    {
        Id = id;
        Version = version;
        ManifestJson = manifestJson;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public string Version { get; private set; } = string.Empty;

    public string ManifestJson { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; private set; }
}

/// <summary>Release rollout job record (SUP-10), executed only through the operations gateway.</summary>
public sealed class ReleaseJob
{
    private ReleaseJob()
    {
    }

    public ReleaseJob(Guid id, Guid manifestId, string state, Guid createdByUserId, DateTimeOffset createdAtUtc)
    {
        Id = id;
        ManifestId = manifestId;
        State = state;
        CreatedByUserId = createdByUserId;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid ManifestId { get; private set; }

    public string State { get; private set; } = string.Empty;

    public Guid CreatedByUserId { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }
}

/// <summary>Redacted diagnostic bundle export (SUP-03; scoped, audited, stored as bounded text).</summary>
public sealed class DiagnosticBundleJob
{
    private DiagnosticBundleJob()
    {
    }

    public DiagnosticBundleJob(
        Guid id,
        Guid createdByUserId,
        string filterSummary,
        int eventCount,
        string content,
        DateTimeOffset createdAtUtc)
    {
        Id = id;
        CreatedByUserId = createdByUserId;
        FilterSummary = filterSummary;
        EventCount = eventCount;
        Content = content;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid CreatedByUserId { get; private set; }

    public string FilterSummary { get; private set; } = string.Empty;

    public int EventCount { get; private set; }

    public string Content { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; private set; }
}
