namespace FriendPeanut.Domain.Support;

public enum ImportBatchStatus
{
    Staged,
    Validated,
    Reconciled,
    Accepted,
    CutoverReady,
}

public enum ImportRowStatus
{
    Staged,
    Valid,
    Invalid,
}

/// <summary>
/// Legacy-import batch (OPS-05/06; DATA §7 <c>import_batches</c>). Source
/// fingerprint + per-row source keys make re-importing the same archive a
/// no-op instead of a duplicate import. Authoritative-copy identification
/// and `.mdb` extraction execution remain external (see service boundary).
/// </summary>
public sealed class ImportBatch
{
    private ImportBatch()
    {
    }

    public ImportBatch(
        Guid id,
        string sourceName,
        string sourceFingerprint,
        Guid createdByUserId,
        DateTimeOffset createdAtUtc)
    {
        Id = id;
        SourceName = sourceName;
        SourceFingerprint = sourceFingerprint;
        Status = ImportBatchStatus.Staged;
        CreatedByUserId = createdByUserId;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public string SourceName { get; private set; } = string.Empty;

    public string SourceFingerprint { get; private set; } = string.Empty;

    public ImportBatchStatus Status { get; private set; }

    public Guid CreatedByUserId { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public Guid? AcceptedByUserId { get; private set; }

    public DateTimeOffset? AcceptedAtUtc { get; private set; }

    public void MarkValidated() => Status = ImportBatchStatus.Validated;

    public void MarkReconciled() => Status = ImportBatchStatus.Reconciled;

    public void MarkAccepted(Guid userId, DateTimeOffset nowUtc)
    {
        Status = ImportBatchStatus.Accepted;
        AcceptedByUserId = userId;
        AcceptedAtUtc = nowUtc;
    }

    public void MarkCutoverReady() => Status = ImportBatchStatus.CutoverReady;
}

/// <summary>One staged source row with provenance (OPS-05; DATA §7 <c>import_mapping_rows</c>).</summary>
public sealed class ImportMappingRow
{
    private ImportMappingRow()
    {
    }

    public ImportMappingRow(
        Guid id,
        Guid batchId,
        string entityType,
        string sourceKey,
        string payloadJson,
        string rowHash,
        DateTimeOffset createdAtUtc)
    {
        Id = id;
        BatchId = batchId;
        EntityType = entityType;
        SourceKey = sourceKey;
        PayloadJson = payloadJson;
        RowHash = rowHash;
        Status = ImportRowStatus.Staged;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid BatchId { get; private set; }

    public string EntityType { get; private set; } = string.Empty;

    public string SourceKey { get; private set; } = string.Empty;

    public string? TargetKey { get; private set; }

    public string PayloadJson { get; private set; } = string.Empty;

    public string RowHash { get; private set; } = string.Empty;

    public ImportRowStatus Status { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public void MarkValid(string? targetKey)
    {
        Status = ImportRowStatus.Valid;
        TargetKey = targetKey;
    }

    public void MarkInvalid() => Status = ImportRowStatus.Invalid;
}

/// <summary>One validation error against a staged row or batch (OPS-05; DATA §7 <c>import_errors</c>).</summary>
public sealed class ImportError
{
    private ImportError()
    {
    }

    public ImportError(Guid id, Guid batchId, string? rowReference, string errorCode, string detail, DateTimeOffset createdAtUtc)
    {
        Id = id;
        BatchId = batchId;
        RowReference = rowReference;
        ErrorCode = errorCode;
        Detail = detail;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid BatchId { get; private set; }

    public string? RowReference { get; private set; }

    public string ErrorCode { get; private set; } = string.Empty;

    public string Detail { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; private set; }
}

/// <summary>Dry-run reconciliation report snapshot (OPS-06): expected vs staged totals and discrepancies.</summary>
public sealed class ReconciliationReport
{
    private ReconciliationReport()
    {
    }

    public ReconciliationReport(
        Guid id,
        Guid batchId,
        string reportJson,
        int discrepancyCount,
        Guid createdByUserId,
        DateTimeOffset createdAtUtc)
    {
        Id = id;
        BatchId = batchId;
        ReportJson = reportJson;
        DiscrepancyCount = discrepancyCount;
        CreatedByUserId = createdByUserId;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid BatchId { get; private set; }

    public string ReportJson { get; private set; } = string.Empty;

    public int DiscrepancyCount { get; private set; }

    public Guid CreatedByUserId { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }
}
