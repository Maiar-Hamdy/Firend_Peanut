using FriendPeanut.Application.Features.Support;
using FriendPeanut.Domain.Support;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Infrastructure.Persistence;

/// <summary>EF-backed telemetry store (SUP-02/03). Reads are AsNoTracking projections; dedup is enforced by the unique index plus pre-checks.</summary>
public sealed class EfTelemetryStore(FriendPeanutDbContext dbContext) : ITelemetryStore
{
    public async Task EnsureStreamAsync(Guid deviceId, string streamId, DateTimeOffset nowUtc, CancellationToken cancellationToken)
    {
        if (!await dbContext.TelemetryStreams.AnyAsync(s => s.DeviceId == deviceId && s.StreamId == streamId, cancellationToken))
        {
            dbContext.TelemetryStreams.Add(new TelemetryStream(Guid.NewGuid(), deviceId, streamId, nowUtc));
        }
    }

    public async Task<HashSet<long>> GetSequencesAsync(Guid deviceId, string streamId, CancellationToken cancellationToken) =>
        (await dbContext.ClientLogEvents.AsNoTracking()
            .Where(e => e.DeviceId == deviceId && e.StreamId == streamId)
            .Select(e => e.Sequence)
            .ToListAsync(cancellationToken))
        .ToHashSet();

    public async Task<long> GetHighestContiguousAsync(Guid deviceId, string streamId, CancellationToken cancellationToken) =>
        await dbContext.TelemetryIngestReceipts.AsNoTracking()
            .Where(r => r.DeviceId == deviceId && r.StreamId == streamId)
            .Select(r => (long?)r.HighestContiguousSequence)
            .FirstOrDefaultAsync(cancellationToken) ?? 0;

    public void AddEvents(IReadOnlyList<ClientLogEvent> events) => dbContext.ClientLogEvents.AddRange(events);

    public async Task AdvanceReceiptAsync(
        Guid deviceId, string streamId, long highestContiguous, DateTimeOffset nowUtc, CancellationToken cancellationToken)
    {
        var receipt = await dbContext.TelemetryIngestReceipts
            .FirstOrDefaultAsync(r => r.DeviceId == deviceId && r.StreamId == streamId, cancellationToken);
        if (receipt is null)
        {
            dbContext.TelemetryIngestReceipts.Add(
                new TelemetryIngestReceipt(Guid.NewGuid(), deviceId, streamId, highestContiguous, nowUtc));
        }
        else
        {
            receipt.AdvanceTo(highestContiguous, nowUtc);
        }
    }

    public async Task<IReadOnlyList<ClientLogEvent>> QueryEventsAsync(
        LogQueryFilter filter, int limit, CancellationToken cancellationToken)
    {
        var query = dbContext.ClientLogEvents.AsNoTracking().AsQueryable();
        if (filter.DeviceId is { } deviceId)
        {
            query = query.Where(e => e.DeviceId == deviceId);
        }

        if (filter.SessionId is { } sessionId)
        {
            query = query.Where(e => e.SessionId == sessionId);
        }

        if (!string.IsNullOrWhiteSpace(filter.Level))
        {
            query = query.Where(e => e.Level == filter.Level);
        }

        if (!string.IsNullOrWhiteSpace(filter.TraceId))
        {
            query = query.Where(e => e.TraceId == filter.TraceId);
        }

        if (!string.IsNullOrWhiteSpace(filter.Component))
        {
            query = query.Where(e => e.Component == filter.Component);
        }

        if (filter.FromUtc is { } from)
        {
            query = query.Where(e => e.ServerReceivedAtUtc >= from);
        }

        if (filter.ToUtc is { } to)
        {
            query = query.Where(e => e.ServerReceivedAtUtc <= to);
        }

        if (filter.CursorTicks > 0 && filter.CursorId is { } cursorId)
        {
            var cursorTime = new DateTimeOffset(filter.CursorTicks, TimeSpan.Zero);
            query = query.Where(e =>
                e.ServerReceivedAtUtc > cursorTime ||
                (e.ServerReceivedAtUtc == cursorTime && e.Id.CompareTo(cursorId) > 0));
        }

        return await query
            .OrderBy(e => e.ServerReceivedAtUtc)
            .ThenBy(e => e.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }
}

/// <summary>EF-backed heartbeat store (SUP-01).</summary>
public sealed class EfHeartbeatStore(FriendPeanutDbContext dbContext) : IHeartbeatStore
{
    public void AddHeartbeat(DeviceHeartbeat heartbeat) => dbContext.DeviceHeartbeats.Add(heartbeat);

    public async Task<IReadOnlyDictionary<Guid, DateTimeOffset>> GetLatestHeartbeatPerDeviceAsync(
        CancellationToken cancellationToken)
    {
        var rows = await dbContext.DeviceHeartbeats.AsNoTracking()
            .GroupBy(h => h.DeviceId)
            .Select(g => new { DeviceId = g.Key, Latest = g.Max(h => h.ServerReceivedAtUtc) })
            .ToListAsync(cancellationToken);
        return rows.ToDictionary(r => r.DeviceId, r => r.Latest);
    }

    public Task<int> CountHeartbeatsSinceAsync(DateTimeOffset sinceUtc, CancellationToken cancellationToken) =>
        dbContext.DeviceHeartbeats.AsNoTracking()
            .CountAsync(h => h.ServerReceivedAtUtc >= sinceUtc, cancellationToken);
}

/// <summary>EF-backed support read models (SUP-01/02/04/05/09).</summary>
public sealed class EfSupportReadStore(FriendPeanutDbContext dbContext) : ISupportReadStore
{
    public async Task<IReadOnlyList<Domain.Identity.Device>> ListDevicesAsync(CancellationToken cancellationToken) =>
        await dbContext.Devices.AsNoTracking().OrderBy(d => d.CreatedAtUtc).ToListAsync(cancellationToken);

    public Task<(int Total, int Approved)> CountDevicesAsync(CancellationToken cancellationToken) =>
        dbContext.Devices.AsNoTracking()
            .Select(d => new { d.Status })
            .ToListAsync(cancellationToken)
            .ContinueWith(
                task =>
                {
                    var rows = task.Result;
                    return (rows.Count, rows.Count(r => r.Status == Domain.Identity.DeviceStatus.Approved));
                },
                cancellationToken);

    public async Task<int> CountOpenOperationsJobsAsync(CancellationToken cancellationToken)
    {
        var openStates = new[]
        {
            OperationsJobState.Draft, OperationsJobState.Validated, OperationsJobState.Queued,
            OperationsJobState.Applying, OperationsJobState.AwaitingConfirmation,
        };
        return await dbContext.OperationsJobs.AsNoTracking()
            .CountAsync(j => openStates.Contains(j.State), cancellationToken);
    }

    public async Task<IReadOnlyList<ManagedAsset>> GetAssetsAsync(CancellationToken cancellationToken) =>
        await dbContext.ManagedAssets.AsNoTracking().OrderBy(a => a.Name).ToListAsync(cancellationToken);

    public Task<ManagedAsset?> FindAssetAsync(Guid assetId, CancellationToken cancellationToken) =>
        dbContext.ManagedAssets.AsNoTracking().FirstOrDefaultAsync(a => a.Id == assetId, cancellationToken);

    public async Task<IReadOnlyList<AssetCapability>> GetCapabilitiesAsync(Guid assetId, CancellationToken cancellationToken) =>
        await dbContext.AssetCapabilities.AsNoTracking()
            .Where(c => c.AssetId == assetId)
            .OrderBy(c => c.SettingCode)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<BackupRun>> GetBackupRunsAsync(CancellationToken cancellationToken) =>
        await dbContext.BackupRuns.AsNoTracking()
            .OrderByDescending(b => b.StartedAtUtc)
            .Take(100)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<RestoreDrill>> GetRestoreDrillsAsync(CancellationToken cancellationToken) =>
        await dbContext.RestoreDrills.AsNoTracking()
            .OrderByDescending(d => d.StartedAtUtc)
            .Take(100)
            .ToListAsync(cancellationToken);

    public Task<OperationsJob?> FindJobAsync(Guid jobId, CancellationToken cancellationToken) =>
        dbContext.OperationsJobs.AsNoTracking().FirstOrDefaultAsync(j => j.Id == jobId, cancellationToken);

    public async Task<IReadOnlyList<OperationsJobStep>> GetStepsAsync(Guid jobId, CancellationToken cancellationToken) =>
        await dbContext.OperationsJobSteps.AsNoTracking()
            .Where(s => s.JobId == jobId)
            .OrderBy(s => s.OccurredAtUtc)
            .ToListAsync(cancellationToken);

    public Task<int> CountTelemetryEventsAsync(CancellationToken cancellationToken) =>
        dbContext.ClientLogEvents.AsNoTracking().CountAsync(cancellationToken);

    public async Task<CapacitySnapshot> GetCapacitySnapshotAsync(CancellationToken cancellationToken)
    {
        var size = await dbContext.Database
            .SqlQuery<long>($"SELECT pg_database_size(current_database()) AS \"Value\"")
            .SingleAsync(cancellationToken);
        var counts = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["users"] = await dbContext.Users.AsNoTracking().CountAsync(cancellationToken),
            ["sessions"] = await dbContext.Sessions.AsNoTracking().CountAsync(cancellationToken),
            // audit_events is intentionally absent: the runtime role has no
            // SELECT there (INSERT-only append access, DATA §3), so a runtime
            // capacity snapshot must not read what its identity may not read.
            ["devices"] = await dbContext.Devices.AsNoTracking().CountAsync(cancellationToken),
            ["device_heartbeats"] = await dbContext.DeviceHeartbeats.AsNoTracking().CountAsync(cancellationToken),
            ["client_log_events"] = await dbContext.ClientLogEvents.AsNoTracking().CountAsync(cancellationToken),
            ["operations_jobs"] = await dbContext.OperationsJobs.AsNoTracking().CountAsync(cancellationToken),
            ["import_batches"] = await dbContext.ImportBatches.AsNoTracking().CountAsync(cancellationToken),
            ["import_mapping_rows"] = await dbContext.ImportMappingRows.AsNoTracking().CountAsync(cancellationToken),
        };
        return new CapacitySnapshot(size, counts);
    }
}

/// <summary>EF-backed legacy-import store (OPS-05/06).</summary>
public sealed class EfImportStore(FriendPeanutDbContext dbContext) : IImportStore
{
    public void AddBatch(ImportBatch batch) => dbContext.ImportBatches.Add(batch);

    public Task<ImportBatch?> FindBatchAsync(Guid batchId, CancellationToken cancellationToken) =>
        dbContext.ImportBatches.FirstOrDefaultAsync(b => b.Id == batchId, cancellationToken);

    public async Task<HashSet<string>> GetExistingSourceKeysAsync(
        Guid batchId, string entityType, CancellationToken cancellationToken) =>
        (await dbContext.ImportMappingRows.AsNoTracking()
            .Where(r => r.BatchId == batchId && r.EntityType == entityType)
            .Select(r => r.SourceKey)
            .ToListAsync(cancellationToken))
        .ToHashSet(StringComparer.Ordinal);

    public void AddRows(IReadOnlyList<ImportMappingRow> rows) => dbContext.ImportMappingRows.AddRange(rows);

    public async Task<IReadOnlyList<ImportMappingRow>> GetRowsAsync(Guid batchId, CancellationToken cancellationToken) =>
        await dbContext.ImportMappingRows
            .Where(r => r.BatchId == batchId)
            .ToListAsync(cancellationToken);

    public void AddErrors(IReadOnlyList<ImportError> errors) => dbContext.ImportErrors.AddRange(errors);

    public void AddReport(ReconciliationReport report) => dbContext.ReconciliationReports.Add(report);

    public Task<ReconciliationReport?> GetLatestReportAsync(Guid batchId, CancellationToken cancellationToken) =>
        dbContext.ReconciliationReports.AsNoTracking()
            .Where(r => r.BatchId == batchId)
            .OrderByDescending(r => r.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
}

/// <summary>EF-backed backup/drill record store (OPS-07/SUP-09).</summary>
public sealed class EfBackupRecordStore(FriendPeanutDbContext dbContext) : IBackupRecordStore
{
    public void AddBackupRun(BackupRun run) => dbContext.BackupRuns.Add(run);

    public void AddRestoreDrill(RestoreDrill drill) => dbContext.RestoreDrills.Add(drill);
}

/// <summary>EF-backed operations store (SUP-04/05/06).</summary>
public sealed class EfOperationsStore(FriendPeanutDbContext dbContext) : IOperationsStore
{
    public void AddPlan(NetworkChangePlan plan) => dbContext.NetworkChangePlans.Add(plan);

    public void AddJob(OperationsJob job) => dbContext.OperationsJobs.Add(job);

    public void AddStep(OperationsJobStep step) => dbContext.OperationsJobSteps.Add(step);

    public Task<NetworkChangePlan?> FindPlanAsync(Guid planId, CancellationToken cancellationToken) =>
        dbContext.NetworkChangePlans.FirstOrDefaultAsync(p => p.Id == planId, cancellationToken);

    public Task<OperationsJob?> FindJobAsync(Guid jobId, CancellationToken cancellationToken) =>
        dbContext.OperationsJobs.FirstOrDefaultAsync(j => j.Id == jobId, cancellationToken);

    public void AddReleaseManifest(ReleaseManifest manifest, ReleaseJob job)
    {
        dbContext.ReleaseManifests.Add(manifest);
        dbContext.ReleaseJobs.Add(job);
    }

    public async Task<bool> TryRecordNonceAsync(
        Guid jobId, string nonceHash, DateTimeOffset nowUtc, CancellationToken cancellationToken)
    {
        if (await dbContext.UsedOperationNonces.AsNoTracking()
                .AnyAsync(n => n.NonceHash == nonceHash, cancellationToken))
        {
            return false;
        }

        dbContext.UsedOperationNonces.Add(new UsedOperationNonce(Guid.NewGuid(), jobId, nonceHash, nowUtc));
        return true;
    }
}

/// <summary>EF-backed diagnostic bundle store (SUP-03).</summary>
public sealed class EfDiagnosticBundleStore(FriendPeanutDbContext dbContext) : IDiagnosticBundleStore
{
    public void AddBundle(DiagnosticBundleJob bundle) => dbContext.DiagnosticBundleJobs.Add(bundle);
}
