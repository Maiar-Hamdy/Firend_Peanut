using FriendPeanut.Application.Features.Support;
using FriendPeanut.Domain.Identity;
using FriendPeanut.Domain.Support;
using FriendPeanut.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Infrastructure.Support;

/// <summary>
/// EF-backed telemetry persistence (SUP-02/SUP-03). Reads are no-tracking;
/// additions are staged for the scoped <see cref="FriendPeanut.Application.Common.Transactions.IUnitOfWork"/>.
/// Sequence dedup relies on the unique (device, stream, sequence) index; the
/// acknowledgment value is the persisted highest contiguous sequence.
/// </summary>
public sealed class EfTelemetryStore(FriendPeanutDbContext db) : ITelemetryStore
{
    public async Task EnsureStreamAsync(
        Guid deviceId, string streamId, DateTimeOffset nowUtc, CancellationToken cancellationToken)
    {
        // Include pending additions so a second ensure before the UoW save cannot duplicate the stream.
        var pending = db.ChangeTracker.Entries<TelemetryStream>()
            .Any(e => e.State == EntityState.Added &&
                      e.Entity.DeviceId == deviceId && e.Entity.StreamId == streamId);
        if (pending)
        {
            return;
        }

        if (await db.TelemetryStreams.AsNoTracking()
                .AnyAsync(s => s.DeviceId == deviceId && s.StreamId == streamId, cancellationToken))
        {
            return;
        }

        db.TelemetryStreams.Add(new TelemetryStream(Guid.NewGuid(), deviceId, streamId, nowUtc));
    }

    public async Task<HashSet<long>> GetSequencesAsync(
        Guid deviceId, string streamId, CancellationToken cancellationToken)
    {
        var sequences = await db.ClientLogEvents.AsNoTracking()
            .Where(e => e.DeviceId == deviceId && e.StreamId == streamId)
            .Select(e => e.Sequence)
            .ToListAsync(cancellationToken);
        return sequences.ToHashSet();
    }

    public async Task<long> GetHighestContiguousAsync(
        Guid deviceId, string streamId, CancellationToken cancellationToken)
    {
        // Consider a staged/still-tracked receipt as well so the ACK never regresses
        // while the scoped unit of work has not committed yet.
        var staged = db.ChangeTracker.Entries<TelemetryIngestReceipt>()
            .Where(e => e.State != EntityState.Deleted &&
                        e.Entity.DeviceId == deviceId && e.Entity.StreamId == streamId)
            .Select(e => e.Entity.HighestContiguousSequence)
            .DefaultIfEmpty(0)
            .Max();

        var persisted = await db.TelemetryIngestReceipts.AsNoTracking()
            .Where(r => r.DeviceId == deviceId && r.StreamId == streamId)
            .Select(r => r.HighestContiguousSequence)
            .SingleOrDefaultAsync(cancellationToken);

        return Math.Max(staged, persisted);
    }

    public void AddEvents(IReadOnlyList<ClientLogEvent> events)
    {
        if (events.Count > 0)
        {
            db.ClientLogEvents.AddRange(events);
        }
    }

    public async Task AdvanceReceiptAsync(
        Guid deviceId, string streamId, long highestContiguous, DateTimeOffset nowUtc, CancellationToken cancellationToken)
    {
        var receipt = db.ChangeTracker.Entries<TelemetryIngestReceipt>()
            .FirstOrDefault(e => e.State != EntityState.Deleted &&
                                 e.Entity.DeviceId == deviceId && e.Entity.StreamId == streamId)?.Entity
            ?? await db.TelemetryIngestReceipts
                .SingleOrDefaultAsync(r => r.DeviceId == deviceId && r.StreamId == streamId, cancellationToken);

        if (receipt is null)
        {
            db.TelemetryIngestReceipts.Add(
                new TelemetryIngestReceipt(Guid.NewGuid(), deviceId, streamId, highestContiguous, nowUtc));
            return;
        }

        receipt.AdvanceTo(highestContiguous, nowUtc);
    }

    public async Task<IReadOnlyList<ClientLogEvent>> QueryEventsAsync(
        LogQueryFilter filter, int limit, CancellationToken cancellationToken)
    {
        if (limit <= 0)
        {
            return [];
        }

        IQueryable<ClientLogEvent> query;
        if (filter.CursorId is { } cursorId && filter.CursorTicks > 0)
        {
            // Keyset pagination on (server receive time, id). The uuid ordering
            // predicate is expressed in SQL so it is always translated by Npgsql.
            var cursorAt = new DateTimeOffset(filter.CursorTicks, TimeSpan.Zero);
            query = db.ClientLogEvents
                .FromSqlInterpolated($"""
                    SELECT * FROM friend_peanut.client_log_events
                    WHERE server_received_at_utc > {cursorAt}
                       OR (server_received_at_utc = {cursorAt} AND id > {cursorId})
                    """)
                .AsNoTracking();
        }
        else
        {
            query = db.ClientLogEvents.AsNoTracking();
        }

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
            var level = filter.Level.Trim().ToLowerInvariant();
            query = query.Where(e => e.Level.ToLower() == level);
        }

        if (!string.IsNullOrWhiteSpace(filter.TraceId))
        {
            var traceId = filter.TraceId.Trim();
            query = query.Where(e => e.TraceId == traceId);
        }

        if (!string.IsNullOrWhiteSpace(filter.Component))
        {
            var component = filter.Component.Trim().ToLowerInvariant();
            query = query.Where(e => e.Component.ToLower() == component);
        }

        // Server receive time is authoritative for time filters and for the cursor.
        if (filter.FromUtc is { } fromUtc)
        {
            query = query.Where(e => e.ServerReceivedAtUtc >= fromUtc);
        }

        if (filter.ToUtc is { } toUtc)
        {
            query = query.Where(e => e.ServerReceivedAtUtc <= toUtc);
        }

        return await query
            .OrderBy(e => e.ServerReceivedAtUtc)
            .ThenBy(e => e.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }
}

/// <summary>EF-backed heartbeat persistence (SUP-01); receive time is authoritative.</summary>
public sealed class EfHeartbeatStore(FriendPeanutDbContext db) : IHeartbeatStore
{
    public void AddHeartbeat(DeviceHeartbeat heartbeat) => db.DeviceHeartbeats.Add(heartbeat);

    public async Task<IReadOnlyDictionary<Guid, DateTimeOffset>> GetLatestHeartbeatPerDeviceAsync(
        CancellationToken cancellationToken)
        => await db.DeviceHeartbeats.AsNoTracking()
            .GroupBy(h => h.DeviceId)
            .Select(g => new { DeviceId = g.Key, Latest = g.Max(h => h.ServerReceivedAtUtc) })
            .ToDictionaryAsync(x => x.DeviceId, x => x.Latest, cancellationToken);

    public Task<int> CountHeartbeatsSinceAsync(DateTimeOffset sinceUtc, CancellationToken cancellationToken)
        => db.DeviceHeartbeats.AsNoTracking()
            .CountAsync(h => h.ServerReceivedAtUtc >= sinceUtc, cancellationToken);
}

/// <summary>
/// EF-backed support read model. Reads are no-tracking except the job lookup
/// used by the operation control plane, which mutates the returned job through
/// the scoped unit of work and therefore must stay tracked.
/// </summary>
public sealed class EfSupportReadStore(FriendPeanutDbContext db) : ISupportReadStore
{
    public async Task<IReadOnlyList<Device>> ListDevicesAsync(CancellationToken cancellationToken)
        => await db.Devices.AsNoTracking().OrderBy(d => d.Id).ToListAsync(cancellationToken);

    public async Task<(int Total, int Approved)> CountDevicesAsync(CancellationToken cancellationToken)
    {
        var total = await db.Devices.AsNoTracking().CountAsync(cancellationToken);
        var approved = await db.Devices.AsNoTracking()
            .CountAsync(d => d.Status == DeviceStatus.Approved, cancellationToken);
        return (total, approved);
    }

    public Task<int> CountOpenOperationsJobsAsync(CancellationToken cancellationToken)
        => db.OperationsJobs.AsNoTracking().CountAsync(
            j => j.State != OperationsJobState.Confirmed &&
                 j.State != OperationsJobState.Failed &&
                 j.State != OperationsJobState.Expired &&
                 j.State != OperationsJobState.RolledBack,
            cancellationToken);

    public async Task<IReadOnlyList<ManagedAsset>> GetAssetsAsync(CancellationToken cancellationToken)
        => await db.ManagedAssets.AsNoTracking().OrderBy(a => a.Name).ToListAsync(cancellationToken);

    public Task<ManagedAsset?> FindAssetAsync(Guid assetId, CancellationToken cancellationToken)
        => db.ManagedAssets.AsNoTracking().SingleOrDefaultAsync(a => a.Id == assetId, cancellationToken);

    public async Task<IReadOnlyList<AssetCapability>> GetCapabilitiesAsync(Guid assetId, CancellationToken cancellationToken)
        => await db.AssetCapabilities.AsNoTracking()
            .Where(c => c.AssetId == assetId)
            .OrderBy(c => c.SettingCode)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<BackupRun>> GetBackupRunsAsync(CancellationToken cancellationToken)
        => await db.BackupRuns.AsNoTracking().OrderByDescending(b => b.StartedAtUtc).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<RestoreDrill>> GetRestoreDrillsAsync(CancellationToken cancellationToken)
        => await db.RestoreDrills.AsNoTracking().OrderByDescending(d => d.StartedAtUtc).ToListAsync(cancellationToken);

    public Task<OperationsJob?> FindJobAsync(Guid jobId, CancellationToken cancellationToken)
        => db.OperationsJobs.SingleOrDefaultAsync(j => j.Id == jobId, cancellationToken);

    public async Task<IReadOnlyList<OperationsJobStep>> GetStepsAsync(Guid jobId, CancellationToken cancellationToken)
        => await db.OperationsJobSteps.AsNoTracking()
            .Where(s => s.JobId == jobId)
            .OrderBy(s => s.OccurredAtUtc)
            .ToListAsync(cancellationToken);

    public Task<int> CountTelemetryEventsAsync(CancellationToken cancellationToken)
        => db.ClientLogEvents.AsNoTracking().CountAsync(cancellationToken);

    public async Task<CapacitySnapshot> GetCapacitySnapshotAsync(CancellationToken cancellationToken)
    {
        // Real database size, never inferred. Fails closed if the server cannot answer.
        var sizeBytes = await db.Database
            .SqlQueryRaw<long>("SELECT pg_database_size(current_database())")
            .SingleAsync(cancellationToken);

        var counts = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["devices"] = await db.Devices.AsNoTracking().CountAsync(cancellationToken),
            ["device_certificates"] = await db.DeviceCertificates.AsNoTracking().CountAsync(cancellationToken),
            ["device_enrollments"] = await db.DeviceEnrollments.AsNoTracking().CountAsync(cancellationToken),
            ["device_heartbeats"] = await db.DeviceHeartbeats.AsNoTracking().CountAsync(cancellationToken),
            ["telemetry_streams"] = await db.TelemetryStreams.AsNoTracking().CountAsync(cancellationToken),
            ["client_log_events"] = await db.ClientLogEvents.AsNoTracking().CountAsync(cancellationToken),
            ["telemetry_ingest_receipts"] = await db.TelemetryIngestReceipts.AsNoTracking().CountAsync(cancellationToken),
            ["operations_jobs"] = await db.OperationsJobs.AsNoTracking().CountAsync(cancellationToken),
            ["operations_job_steps"] = await db.OperationsJobSteps.AsNoTracking().CountAsync(cancellationToken),
            ["managed_assets"] = await db.ManagedAssets.AsNoTracking().CountAsync(cancellationToken),
            ["asset_capabilities"] = await db.AssetCapabilities.AsNoTracking().CountAsync(cancellationToken),
            ["backup_runs"] = await db.BackupRuns.AsNoTracking().CountAsync(cancellationToken),
            ["restore_drills"] = await db.RestoreDrills.AsNoTracking().CountAsync(cancellationToken),
            ["network_change_plans"] = await db.NetworkChangePlans.AsNoTracking().CountAsync(cancellationToken),
            ["release_manifests"] = await db.ReleaseManifests.AsNoTracking().CountAsync(cancellationToken),
            ["release_jobs"] = await db.ReleaseJobs.AsNoTracking().CountAsync(cancellationToken),
            ["diagnostic_bundle_jobs"] = await db.DiagnosticBundleJobs.AsNoTracking().CountAsync(cancellationToken),
            ["used_operation_nonces"] = await db.UsedOperationNonces.AsNoTracking().CountAsync(cancellationToken),
            ["import_batches"] = await db.ImportBatches.AsNoTracking().CountAsync(cancellationToken),
            ["import_mapping_rows"] = await db.ImportMappingRows.AsNoTracking().CountAsync(cancellationToken),
            ["import_errors"] = await db.ImportErrors.AsNoTracking().CountAsync(cancellationToken),
            ["reconciliation_reports"] = await db.ReconciliationReports.AsNoTracking().CountAsync(cancellationToken),
            ["outbox_messages"] = await db.OutboxMessages.AsNoTracking().CountAsync(cancellationToken),
            ["audit_events"] = await db.Set<AuditEventRecord>().AsNoTracking().CountAsync(cancellationToken),
        };

        return new CapacitySnapshot(sizeBytes, counts);
    }
}

/// <summary>EF-backed operations persistence (SUP-04/05/06/10).</summary>
public sealed class EfOperationsStore(FriendPeanutDbContext db) : IOperationsStore
{
    public void AddPlan(NetworkChangePlan plan) => db.NetworkChangePlans.Add(plan);

    public void AddJob(OperationsJob job) => db.OperationsJobs.Add(job);

    public void AddStep(OperationsJobStep step) => db.OperationsJobSteps.Add(step);

    public Task<NetworkChangePlan?> FindPlanAsync(Guid planId, CancellationToken cancellationToken)
        => db.NetworkChangePlans.AsNoTracking().SingleOrDefaultAsync(p => p.Id == planId, cancellationToken);

    /// <summary>
    /// Tracked on purpose: the cancel flow marks this entity and commits through
    /// the scoped unit of work.
    /// </summary>
    public Task<OperationsJob?> FindJobAsync(Guid jobId, CancellationToken cancellationToken)
        => db.OperationsJobs.SingleOrDefaultAsync(j => j.Id == jobId, cancellationToken);

    public async Task<bool> TryRecordNonceAsync(
        Guid jobId, string nonceHash, DateTimeOffset nowUtc, CancellationToken cancellationToken)
    {
        if (await db.UsedOperationNonces.AsNoTracking()
                .AnyAsync(n => n.NonceHash == nonceHash, cancellationToken))
        {
            return false;
        }

        var nonce = new UsedOperationNonce(Guid.NewGuid(), jobId, nonceHash, nowUtc);
        db.UsedOperationNonces.Add(nonce);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            // A concurrent writer may have inserted the same unique nonce hash.
            db.Entry(nonce).State = EntityState.Detached;
            if (await db.UsedOperationNonces.AsNoTracking()
                    .AnyAsync(n => n.NonceHash == nonceHash, cancellationToken))
            {
                return false;
            }

            throw;
        }
    }

    public void AddReleaseManifest(ReleaseManifest manifest, ReleaseJob job)
    {
        db.ReleaseManifests.Add(manifest);
        db.ReleaseJobs.Add(job);
    }
}

/// <summary>EF-backed diagnostic bundle persistence (SUP-03).</summary>
public sealed class EfDiagnosticBundleStore(FriendPeanutDbContext db) : IDiagnosticBundleStore
{
    public void AddBundle(DiagnosticBundleJob bundle) => db.DiagnosticBundleJobs.Add(bundle);
}

/// <summary>
/// EF-backed legacy import persistence (OPS-05/06). Batch and row lookups are
/// tracked because validation/acceptance mutate those entities through the
/// scoped unit of work; all other reads are no-tracking.
/// </summary>
public sealed class EfImportStore(FriendPeanutDbContext db) : IImportStore
{
    public void AddBatch(ImportBatch batch) => db.ImportBatches.Add(batch);

    public Task<ImportBatch?> FindBatchAsync(Guid batchId, CancellationToken cancellationToken)
        => db.ImportBatches.SingleOrDefaultAsync(b => b.Id == batchId, cancellationToken);

    public async Task<HashSet<string>> GetExistingSourceKeysAsync(
        Guid batchId, string entityType, CancellationToken cancellationToken)
    {
        var keys = await db.ImportMappingRows.AsNoTracking()
            .Where(r => r.BatchId == batchId && r.EntityType == entityType)
            .Select(r => r.SourceKey)
            .ToListAsync(cancellationToken);
        return keys.ToHashSet(StringComparer.Ordinal);
    }

    public void AddRows(IReadOnlyList<ImportMappingRow> rows)
    {
        if (rows.Count > 0)
        {
            db.ImportMappingRows.AddRange(rows);
        }
    }

    public async Task<IReadOnlyList<ImportMappingRow>> GetRowsAsync(Guid batchId, CancellationToken cancellationToken)
        => await db.ImportMappingRows
            .Where(r => r.BatchId == batchId)
            .OrderBy(r => r.CreatedAtUtc)
            .ThenBy(r => r.Id)
            .ToListAsync(cancellationToken);

    public void AddErrors(IReadOnlyList<ImportError> errors)
    {
        if (errors.Count > 0)
        {
            db.ImportErrors.AddRange(errors);
        }
    }

    public void AddReport(ReconciliationReport report) => db.ReconciliationReports.Add(report);

    public Task<ReconciliationReport?> GetLatestReportAsync(Guid batchId, CancellationToken cancellationToken)
        => db.ReconciliationReports.AsNoTracking()
            .Where(r => r.BatchId == batchId)
            .OrderByDescending(r => r.CreatedAtUtc)
            .ThenByDescending(r => r.Id)
            .FirstOrDefaultAsync(cancellationToken);
}

/// <summary>EF-backed operator-attested backup/drill records (OPS-07/SUP-09).</summary>
public sealed class EfBackupRecordStore(FriendPeanutDbContext db) : IBackupRecordStore
{
    public void AddBackupRun(BackupRun run) => db.BackupRuns.Add(run);

    public void AddRestoreDrill(RestoreDrill drill) => db.RestoreDrills.Add(drill);
}
