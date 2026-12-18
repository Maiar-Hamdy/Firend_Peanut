using FriendPeanut.Domain.Support;
using FriendPeanut.Domain.Identity;

namespace FriendPeanut.Application.Features.Support;

/// <summary>Typed support telemetry configuration (<c>Support:Telemetry</c>). Values are deployment-supplied (no specified numbers exist) and startup-validated.</summary>
public sealed class SupportTelemetryOptions
{
    public const string SectionName = "Support:Telemetry";

    public int MaxBatchEvents { get; init; }

    public int MaxBundleEvents { get; init; }

    public void Validate()
    {
        if (MaxBatchEvents <= 0 || MaxBundleEvents <= 0)
        {
            throw new InvalidOperationException(
                $"Invalid support telemetry configuration. {SectionName}:MaxBatchEvents and {SectionName}:MaxBundleEvents must be positive values supplied by deployment configuration.");
        }
    }
}

/// <summary>
/// Step-up MFA gate for privileged support operations (SUP-11). BLOCKED
/// boundary: AUTH-02 (I-3) is undecided, so the production implementation
/// fails closed — privileged operations stay unavailable rather than
/// running without the required recent MFA.
/// </summary>
public interface IMfaStepUpValidator
{
    bool IsSatisfied(User user);
}

public enum GatewaySubmissionStatus
{
    Unavailable,
    Accepted,
}

/// <summary>
/// Submission result from the operations gateway. `Unavailable` is the
/// truthful production result until the Operations Broker / adapters exist
/// (Yousef-owned, O-P2/O-P6) — jobs record this instead of simulating success.
/// </summary>
public sealed record GatewaySubmission(GatewaySubmissionStatus Status, string? ErrorCode);

/// <summary>API → broker/adapter boundary (SUP-05). Implementations must never fabricate acceptance.</summary>
public interface IOperationsGateway
{
    Task<GatewaySubmission> SubmitAsync(OperationsJob job, CancellationToken cancellationToken);
}

public interface ITelemetryStore
{
    Task EnsureStreamAsync(Guid deviceId, string streamId, DateTimeOffset nowUtc, CancellationToken cancellationToken);

    Task<HashSet<long>> GetSequencesAsync(Guid deviceId, string streamId, CancellationToken cancellationToken);

    Task<long> GetHighestContiguousAsync(Guid deviceId, string streamId, CancellationToken cancellationToken);

    void AddEvents(IReadOnlyList<ClientLogEvent> events);

    Task AdvanceReceiptAsync(Guid deviceId, string streamId, long highestContiguous, DateTimeOffset nowUtc, CancellationToken cancellationToken);

    Task<IReadOnlyList<ClientLogEvent>> QueryEventsAsync(LogQueryFilter filter, int limit, CancellationToken cancellationToken);
}

public sealed record LogQueryFilter(
    Guid? DeviceId,
    Guid? SessionId,
    string? Level,
    string? TraceId,
    string? Component,
    DateTimeOffset? FromUtc,
    DateTimeOffset? ToUtc,
    long CursorTicks,
    Guid? CursorId);

public interface IHeartbeatStore
{
    void AddHeartbeat(DeviceHeartbeat heartbeat);

    Task<IReadOnlyDictionary<Guid, DateTimeOffset>> GetLatestHeartbeatPerDeviceAsync(CancellationToken cancellationToken);

    Task<int> CountHeartbeatsSinceAsync(DateTimeOffset sinceUtc, CancellationToken cancellationToken);
}

public interface ISupportReadStore
{
    Task<IReadOnlyList<Device>> ListDevicesAsync(CancellationToken cancellationToken);

    Task<(int Total, int Approved)> CountDevicesAsync(CancellationToken cancellationToken);

    Task<int> CountOpenOperationsJobsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<ManagedAsset>> GetAssetsAsync(CancellationToken cancellationToken);

    Task<ManagedAsset?> FindAssetAsync(Guid assetId, CancellationToken cancellationToken);

    Task<IReadOnlyList<AssetCapability>> GetCapabilitiesAsync(Guid assetId, CancellationToken cancellationToken);

    Task<IReadOnlyList<BackupRun>> GetBackupRunsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<RestoreDrill>> GetRestoreDrillsAsync(CancellationToken cancellationToken);

    Task<OperationsJob?> FindJobAsync(Guid jobId, CancellationToken cancellationToken);

    Task<IReadOnlyList<OperationsJobStep>> GetStepsAsync(Guid jobId, CancellationToken cancellationToken);

    Task<int> CountTelemetryEventsAsync(CancellationToken cancellationToken);

    Task<CapacitySnapshot> GetCapacitySnapshotAsync(CancellationToken cancellationToken);
}

public interface IOperationsStore
{
    void AddPlan(NetworkChangePlan plan);

    void AddJob(OperationsJob job);

    void AddStep(OperationsJobStep step);

    Task<NetworkChangePlan?> FindPlanAsync(Guid planId, CancellationToken cancellationToken);

    Task<OperationsJob?> FindJobAsync(Guid jobId, CancellationToken cancellationToken);

    /// <summary>Records a used nonce; returns false when the nonce was already used (replay).</summary>
    Task<bool> TryRecordNonceAsync(Guid jobId, string nonceHash, DateTimeOffset nowUtc, CancellationToken cancellationToken);

    void AddReleaseManifest(ReleaseManifest manifest, ReleaseJob job);
}

public interface IDiagnosticBundleStore
{
    void AddBundle(DiagnosticBundleJob bundle);
}

/// <summary>Live capacity snapshot (OPS-07): measured counts + database size, never inferred.</summary>
public sealed record CapacitySnapshot(
    long DatabaseSizeBytes,
    IReadOnlyDictionary<string, int> TableRowCounts);

/// <summary>Legacy source extraction boundary (OPS-05). The Access-provider mechanism is unavailable in this build; the production adapter fails truthfully.</summary>
public sealed record ExtractionResult(bool Supported, string? Reason, IReadOnlyList<ImportStageRowInput> Rows);

public sealed record ImportStageRowInput(string EntityType, string SourceKey, string PayloadJson);

public interface ILegacySourceExtractor
{
    Task<ExtractionResult> ExtractAsync(string sourcePath, CancellationToken cancellationToken);
}

/// <summary>Persistence for legacy-import staging/reconciliation (OPS-05/06).</summary>
public interface IImportStore
{
    void AddBatch(ImportBatch batch);

    Task<ImportBatch?> FindBatchAsync(Guid batchId, CancellationToken cancellationToken);

    Task<HashSet<string>> GetExistingSourceKeysAsync(Guid batchId, string entityType, CancellationToken cancellationToken);

    void AddRows(IReadOnlyList<ImportMappingRow> rows);

    Task<IReadOnlyList<ImportMappingRow>> GetRowsAsync(Guid batchId, CancellationToken cancellationToken);

    void AddErrors(IReadOnlyList<ImportError> errors);

    void AddReport(ReconciliationReport report);

    Task<ReconciliationReport?> GetLatestReportAsync(Guid batchId, CancellationToken cancellationToken);
}

/// <summary>Persistence for operator-attested backup/drill records (OPS-07/SUP-09).</summary>
public interface IBackupRecordStore
{
    void AddBackupRun(BackupRun run);

    void AddRestoreDrill(RestoreDrill drill);
}
