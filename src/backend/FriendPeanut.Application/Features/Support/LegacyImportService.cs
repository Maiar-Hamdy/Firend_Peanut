using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Support;

namespace FriendPeanut.Application.Features.Support;

public sealed record StageRowsResult(
    SupportOutcome Outcome,
    int Accepted,
    int Duplicates,
    int Rejected);

public sealed record ImportBatchView(
    ImportBatch Batch,
    int TotalRows,
    int ValidRows,
    int InvalidRows,
    ReconciliationReport? LatestReport);

/// <summary>
/// OPS-05/06 legacy import control plane: batch creation, staging with
/// source-key deduplication (the same archive imported twice is a no-op),
/// validation with recorded errors, dry-run reconciliation against accepted
/// totals, and the acceptance/cutover-ready gates. Actual `.mdb` extraction
/// execution and domain posting are external/blocked boundaries — staging
/// and reconciliation never fabricate them. Every mutation is audited.
/// </summary>
public sealed class LegacyImportService(
    ResourceAuthorizationService authorizationService,
    IImportStore importStore,
    ILegacySourceExtractor extractor,
    IAuditRecorder auditRecorder,
    IClock clock,
    IUnitOfWork unitOfWork)
{
    public async Task<(SupportOutcome Outcome, ImportBatch? Batch)> CreateBatchAsync(
        Guid callerUserId,
        string sourceName,
        string sourceFingerprint,
        string? traceId,
        CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.OpsImportManage, cancellationToken))
        {
            return (SupportOutcome.Forbidden, null);
        }

        if (string.IsNullOrWhiteSpace(sourceName) || string.IsNullOrWhiteSpace(sourceFingerprint) ||
            sourceName.Trim().Length > 256 || sourceFingerprint.Trim().Length > 256)
        {
            return (SupportOutcome.ValidationFailed, null);
        }

        var batch = new ImportBatch(
            Guid.NewGuid(), sourceName.Trim(), sourceFingerprint.Trim(), callerUserId, clock.UtcNow);
        importStore.AddBatch(batch);
        Record(callerUserId, "ops.import.batch_created", batch.Id.ToString(), traceId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return (SupportOutcome.Done, batch);
    }

    public async Task<StageRowsResult> StageRowsAsync(
        Guid callerUserId,
        Guid batchId,
        IReadOnlyList<ImportStageRowInput> rows,
        string? traceId,
        CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.OpsImportManage, cancellationToken))
        {
            return new StageRowsResult(SupportOutcome.Forbidden, 0, 0, 0);
        }

        var batch = await importStore.FindBatchAsync(batchId, cancellationToken);
        if (batch is null)
        {
            return new StageRowsResult(SupportOutcome.NotFound, 0, 0, 0);
        }

        var now = clock.UtcNow;
        var accepted = 0;
        var duplicates = 0;
        var rejected = 0;
        var toInsert = new List<ImportMappingRow>();
        var errors = new List<ImportError>();
        var knownByEntity = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        foreach (var row in rows)
        {
            var entityType = row.EntityType?.Trim() ?? string.Empty;
            var sourceKey = row.SourceKey?.Trim() ?? string.Empty;
            if (entityType.Length == 0 || entityType.Length > 64 || sourceKey.Length == 0 || sourceKey.Length > 256)
            {
                rejected++;
                errors.Add(new ImportError(Guid.NewGuid(), batchId, sourceKey, "INVALID_ROW", "Entity type/source key missing or too long.", now));
                continue;
            }

            if (!knownByEntity.TryGetValue(entityType, out var known))
            {
                known = await importStore.GetExistingSourceKeysAsync(batchId, entityType, cancellationToken);
                knownByEntity[entityType] = known;
            }

            if (!known.Add(sourceKey))
            {
                duplicates++;
                continue;
            }

            toInsert.Add(new ImportMappingRow(
                Guid.NewGuid(), batchId, entityType, sourceKey, row.PayloadJson ?? string.Empty,
                Hash(row.PayloadJson ?? string.Empty), now));
            accepted++;
        }

        importStore.AddRows(toInsert);
        importStore.AddErrors(errors);
        Record(callerUserId, "ops.import.rows_staged", batchId.ToString(), traceId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new StageRowsResult(SupportOutcome.Done, accepted, duplicates, rejected);
    }

    public async Task<(SupportOutcome Outcome, int Valid, int Invalid)> ValidateAsync(
        Guid callerUserId, Guid batchId, string? traceId, CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.OpsImportManage, cancellationToken))
        {
            return (SupportOutcome.Forbidden, 0, 0);
        }

        var batch = await importStore.FindBatchAsync(batchId, cancellationToken);
        if (batch is null)
        {
            return (SupportOutcome.NotFound, 0, 0);
        }

        var rows = await importStore.GetRowsAsync(batchId, cancellationToken);
        var now = clock.UtcNow;
        var errors = new List<ImportError>();
        var valid = 0;
        var invalid = 0;

        foreach (var row in rows.Where(r => r.Status == ImportRowStatus.Staged))
        {
            if (TryGetTargetKey(row.PayloadJson, out var targetKey, out var isObject))
            {
                row.MarkValid(targetKey);
                valid++;
            }
            else
            {
                row.MarkInvalid();
                invalid++;
                errors.Add(new ImportError(
                    Guid.NewGuid(), batchId, row.SourceKey, "INVALID_PAYLOAD",
                    isObject ? "Payload is not a JSON object." : "Payload is not valid JSON.", now));
            }
        }

        importStore.AddErrors(errors);
        batch.MarkValidated();
        Record(callerUserId, "ops.import.validated", batchId.ToString(), traceId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return (SupportOutcome.Done, valid, invalid);
    }

    public async Task<(SupportOutcome Outcome, ReconciliationReport? Report)> ReconcileAsync(
        Guid callerUserId,
        Guid batchId,
        IReadOnlyDictionary<string, string> expectedTotals,
        string? traceId,
        CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.OpsImportManage, cancellationToken))
        {
            return (SupportOutcome.Forbidden, null);
        }

        var batch = await importStore.FindBatchAsync(batchId, cancellationToken);
        if (batch is null)
        {
            return (SupportOutcome.NotFound, null);
        }

        var rows = await importStore.GetRowsAsync(batchId, cancellationToken);
        var validRows = rows.Where(r => r.Status == ImportRowStatus.Valid).ToList();

        var totals = new Dictionary<string, (decimal Sum, int Count)>(StringComparer.Ordinal);
        foreach (var row in validRows)
        {
            var (sum, count) = totals.GetValueOrDefault(row.EntityType);
            totals[row.EntityType] = (sum + DecimalField(row.PayloadJson), count + 1);
        }

        var discrepancies = new List<object>();
        var entities = new SortedSet<string>(StringComparer.Ordinal);
        entities.UnionWith(expectedTotals.Keys);
        entities.UnionWith(totals.Keys);
        foreach (var entityType in entities)
        {
            var hasExpected = expectedTotals.TryGetValue(entityType, out var expectedText);
            var hasStaged = totals.TryGetValue(entityType, out var staged);
            decimal expected = 0m;
            var expectedOk = hasExpected &&
                             decimal.TryParse(expectedText, out expected);
            if (!hasStaged || !expectedOk || staged.Sum != expected)
            {
                discrepancies.Add(new
                {
                    entityType,
                    expected = hasExpected ? expectedText : null,
                    staged = hasStaged ? staged.Sum.ToString(System.Globalization.CultureInfo.InvariantCulture) : null,
                    validRows = hasStaged ? staged.Count : 0,
                });
            }
        }

        var reportJson = JsonSerializer.Serialize(new
        {
            generatedAtUtc = clock.UtcNow,
            batchId,
            validRows = validRows.Count,
            discrepancies,
        });
        var report = new ReconciliationReport(
            Guid.NewGuid(), batchId, reportJson, discrepancies.Count, callerUserId, clock.UtcNow);
        importStore.AddReport(report);
        batch.MarkReconciled();
        Record(callerUserId, "ops.import.reconciled", batchId.ToString(), traceId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return (SupportOutcome.Done, report);
    }

    public async Task<SupportOutcome> AcceptAsync(
        Guid callerUserId, Guid batchId, string? traceId, CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.OpsReconciliationAccept, cancellationToken))
        {
            return SupportOutcome.Forbidden;
        }

        var batch = await importStore.FindBatchAsync(batchId, cancellationToken);
        if (batch is null)
        {
            return SupportOutcome.NotFound;
        }

        var report = await importStore.GetLatestReportAsync(batchId, cancellationToken);
        if (report is null || report.DiscrepancyCount != 0)
        {
            return SupportOutcome.Conflict;
        }

        batch.MarkAccepted(callerUserId, clock.UtcNow);
        Record(callerUserId, "ops.import.accepted", batchId.ToString(), traceId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return SupportOutcome.Done;
    }

    public async Task<SupportOutcome> MarkCutoverReadyAsync(
        Guid callerUserId, Guid batchId, string? traceId, CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.OpsImportManage, cancellationToken))
        {
            return SupportOutcome.Forbidden;
        }

        var batch = await importStore.FindBatchAsync(batchId, cancellationToken);
        if (batch is null)
        {
            return SupportOutcome.NotFound;
        }

        if (batch.Status != ImportBatchStatus.Accepted)
        {
            return SupportOutcome.Conflict;
        }

        batch.MarkCutoverReady();
        Record(callerUserId, "ops.import.cutover_ready", batchId.ToString(), traceId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return SupportOutcome.Done;
    }

    /// <summary>
    /// OPS-05 extraction execution boundary: delegates to the legacy-source
    /// extractor. The production extractor is fail-closed (Access provider /
    /// authoritative source unavailable), so this truthfully reports
    /// `GatewayUnavailable` instead of staging fabricated rows.
    /// </summary>
    public async Task<SupportOutcome> ExtractIntoBatchAsync(
        Guid callerUserId, Guid batchId, string sourcePath, string? traceId, CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.OpsImportManage, cancellationToken))
        {
            return SupportOutcome.Forbidden;
        }

        if (await importStore.FindBatchAsync(batchId, cancellationToken) is null)
        {
            return SupportOutcome.NotFound;
        }

        var extraction = await extractor.ExtractAsync(sourcePath, cancellationToken);
        if (!extraction.Supported)
        {
            return SupportOutcome.GatewayUnavailable;
        }

        var staged = await StageRowsAsync(callerUserId, batchId, extraction.Rows, traceId, cancellationToken);
        return staged.Outcome;
    }

    public async Task<(SupportOutcome Outcome, ImportBatchView? View)> GetBatchAsync(
        Guid callerUserId, Guid batchId, CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.OpsImportManage, cancellationToken))
        {
            return (SupportOutcome.Forbidden, null);
        }

        var batch = await importStore.FindBatchAsync(batchId, cancellationToken);
        if (batch is null)
        {
            return (SupportOutcome.NotFound, null);
        }

        // Read back through a fresh query shape: rows were loaded tracked above
        // only for existence; counts come from the store's row set.
        var rows = await importStore.GetRowsAsync(batchId, cancellationToken);
        var report = await importStore.GetLatestReportAsync(batchId, cancellationToken);
        return (SupportOutcome.Done, new ImportBatchView(
            batch,
            rows.Count,
            rows.Count(r => r.Status == ImportRowStatus.Valid),
            rows.Count(r => r.Status == ImportRowStatus.Invalid),
            report));
    }

    private static bool TryGetTargetKey(string payloadJson, out string? targetKey, out bool isObject)
    {
        targetKey = null;
        isObject = false;
        try
        {
            using var document = JsonDocument.Parse(payloadJson);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            isObject = true;
            if (document.RootElement.TryGetProperty("targetKey", out var value) &&
                value.ValueKind == JsonValueKind.String)
            {
                targetKey = value.GetString();
            }

            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static decimal DecimalField(string payloadJson)
    {
        try
        {
            using var document = JsonDocument.Parse(payloadJson);
            foreach (var field in new[] { "quantity", "amount" })
            {
                if (document.RootElement.ValueKind == JsonValueKind.Object &&
                    document.RootElement.TryGetProperty(field, out var value) &&
                    value.ValueKind == JsonValueKind.String &&
                    decimal.TryParse(value.GetString(), System.Globalization.NumberStyles.Number,
                        System.Globalization.CultureInfo.InvariantCulture, out var amount))
                {
                    return amount;
                }
            }
        }
        catch (JsonException)
        {
            return 0m;
        }

        return 0m;
    }

    private async Task<bool> CallerHasAsync(Guid callerUserId, string permission, CancellationToken ct)
    {
        var access = await authorizationService.LoadAsync(callerUserId, ct);
        return access is not null && ResourceAuthorizationService.HasPermission(access, permission);
    }

    private void Record(Guid actorUserId, string action, string? target, string? traceId) =>
        auditRecorder.Record(new SecurityAuditEvent(clock.UtcNow, actorUserId, action, target, traceId));

    internal static string Hash(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
}

/// <summary>
/// OPS-07/SUP-09 operator-attested records: backup runs and restore drills
/// are recorded with their measured outcomes. This service never executes
/// backups/restores itself — execution tooling remains undecided (D-07).
/// </summary>
public sealed class BackupRecordService(
    ResourceAuthorizationService authorizationService,
    IBackupRecordStore backupStore,
    IAuditRecorder auditRecorder,
    IClock clock,
    IUnitOfWork unitOfWork)
{
    public sealed record BackupRunCommand(
        string Status,
        string? ArtifactReference,
        long? SizeBytes,
        string? Error,
        DateTimeOffset StartedAtUtc,
        DateTimeOffset? CompletedAtUtc);

    public sealed record RestoreDrillCommand(
        string Status,
        string? Detail,
        DateTimeOffset StartedAtUtc,
        DateTimeOffset? CompletedAtUtc,
        long? MeasuredDurationSeconds,
        decimal? MeasuredRpoMinutes);

    public async Task<SupportOutcome> RecordBackupRunAsync(
        Guid callerUserId, BackupRunCommand command, string? traceId, CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.SupportBackupRun, cancellationToken))
        {
            return SupportOutcome.Forbidden;
        }

        backupStore.AddBackupRun(new BackupRun(
            Guid.NewGuid(), command.Status, command.ArtifactReference, command.SizeBytes,
            command.Error, command.StartedAtUtc, command.CompletedAtUtc));
        Record(callerUserId, "support.backup.recorded", command.Status, traceId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return SupportOutcome.Done;
    }

    public async Task<SupportOutcome> RecordRestoreDrillAsync(
        Guid callerUserId, RestoreDrillCommand command, string? traceId, CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.SupportBackupRun, cancellationToken))
        {
            return SupportOutcome.Forbidden;
        }

        backupStore.AddRestoreDrill(new RestoreDrill(
            Guid.NewGuid(), command.Status, command.Detail, command.StartedAtUtc, command.CompletedAtUtc,
            command.MeasuredDurationSeconds, command.MeasuredRpoMinutes));
        Record(callerUserId, "support.restore_drill.recorded", command.Status, traceId);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return SupportOutcome.Done;
    }

    private async Task<bool> CallerHasAsync(Guid callerUserId, string permission, CancellationToken ct)
    {
        var access = await authorizationService.LoadAsync(callerUserId, ct);
        return access is not null && ResourceAuthorizationService.HasPermission(access, permission);
    }

    private void Record(Guid actorUserId, string action, string? target, string? traceId) =>
        auditRecorder.Record(new SecurityAuditEvent(clock.UtcNow, actorUserId, action, target, traceId));
}
