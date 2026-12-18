using System.Text;
using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;
using FriendPeanut.Domain.Support;

namespace FriendPeanut.Application.Features.Support;

public enum SupportOutcome
{
    Done,
    Forbidden,
    NotFound,
    ValidationFailed,
    StepUpRequired,
    Conflict,
    GatewayUnavailable,
    NotActionable,
}

public sealed record SupportOverview(
    DateTimeOffset GeneratedAtUtc,
    int DevicesTotal,
    int DevicesApproved,
    int HeartbeatsLast60Minutes,
    int TelemetryEventsStored,
    int OpenOperationsJobs);

public sealed record DeviceFleetEntry(
    Guid DeviceId,
    Guid OwnerUserId,
    string? Label,
    string Status,
    DateTimeOffset? LastHeartbeatServerReceivedAtUtc);

public sealed record LogQueryResult(IReadOnlyList<ClientLogEvent> Events, string? NextCursor);

public sealed record VpnSupportState(
    bool Supported,
    string Provider,
    string Reason);

/// <summary>
/// SUP-01/SUP-02/SUP-04/SUP-09 read-side queries. Every entry point loads the
/// caller's effective access and demands the named support permission;
/// resource ids never widen access (caller's permission decides first).
/// </summary>
public sealed class SupportQueryService(
    ResourceAuthorizationService authorizationService,
    ISupportReadStore readStore,
    IHeartbeatStore heartbeatStore,
    ITelemetryStore telemetryStore,
    IDeviceStore deviceStore,
    IClock clock)
{
    public async Task<(SupportOutcome Outcome, SupportOverview? Overview)> GetOverviewAsync(
        Guid callerUserId, CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.SupportOverviewRead, cancellationToken))
        {
            return (SupportOutcome.Forbidden, null);
        }

        var now = clock.UtcNow;
        var (total, approved) = await readStore.CountDevicesAsync(cancellationToken);
        var heartbeats = await heartbeatStore.CountHeartbeatsSinceAsync(now.AddMinutes(-60), cancellationToken);
        var events = await readStore.CountTelemetryEventsAsync(cancellationToken);
        var openJobs = await readStore.CountOpenOperationsJobsAsync(cancellationToken);
        return (SupportOutcome.Done, new SupportOverview(
            now, total, approved, heartbeats, events, openJobs));
    }

    /// <summary>OPS-07 measured capacity snapshot (live counts + database size; nothing inferred).</summary>
    public async Task<(SupportOutcome Outcome, CapacitySnapshot? Snapshot)> GetCapacityAsync(
        Guid callerUserId, CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.SupportOverviewRead, cancellationToken))
        {
            return (SupportOutcome.Forbidden, null);
        }

        return (SupportOutcome.Done, await readStore.GetCapacitySnapshotAsync(cancellationToken));
    }

    public async Task<(SupportOutcome Outcome, IReadOnlyList<DeviceFleetEntry>? Devices)> GetDevicesAsync(
        Guid callerUserId, CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.SupportDevicesView, cancellationToken))
        {
            return (SupportOutcome.Forbidden, null);
        }

        var latest = await heartbeatStore.GetLatestHeartbeatPerDeviceAsync(cancellationToken);
        var devices = await readStore.ListDevicesAsync(cancellationToken);
        return (SupportOutcome.Done, devices.Select(d => ToEntry(d, latest)).ToArray());
    }

    public async Task<(SupportOutcome Outcome, DeviceFleetEntry? Device)> GetDeviceAsync(
        Guid callerUserId, Guid deviceId, CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.SupportDevicesView, cancellationToken))
        {
            return (SupportOutcome.Forbidden, null);
        }

        var device = await deviceStore.FindDeviceByIdAsync(deviceId, cancellationToken);
        if (device is null)
        {
            return (SupportOutcome.NotFound, null);
        }

        var latest = await heartbeatStore.GetLatestHeartbeatPerDeviceAsync(cancellationToken);
        return (SupportOutcome.Done, ToEntry(device, latest));
    }

    public async Task<(SupportOutcome Outcome, LogQueryResult? Result)> QueryLogsAsync(
        Guid callerUserId,
        LogQueryFilter filter,
        int pageSize,
        CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.SupportLogsRead, cancellationToken))
        {
            return (SupportOutcome.Forbidden, null);
        }

        if (pageSize is < 1 or > 100)
        {
            return (SupportOutcome.ValidationFailed, null);
        }

        var rows = await telemetryStore.QueryEventsAsync(filter, pageSize + 1, cancellationToken);
        string? nextCursor = null;
        IReadOnlyList<ClientLogEvent> page = rows;
        if (rows.Count > pageSize)
        {
            page = rows.Take(pageSize).ToArray();
            var last = page[^1];
            nextCursor = EncodeCursor(last);
        }

        return (SupportOutcome.Done, new LogQueryResult(page, nextCursor));
    }

    public async Task<(SupportOutcome Outcome, IReadOnlyList<ManagedAsset>? Assets)> GetNetworkTargetsAsync(
        Guid callerUserId, CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.SupportNetworkRead, cancellationToken))
        {
            return (SupportOutcome.Forbidden, null);
        }

        return (SupportOutcome.Done, await readStore.GetAssetsAsync(cancellationToken));
    }

    public async Task<(SupportOutcome Outcome, IReadOnlyList<AssetCapability>? Capabilities)> GetCapabilitiesAsync(
        Guid callerUserId, Guid assetId, CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.SupportNetworkRead, cancellationToken))
        {
            return (SupportOutcome.Forbidden, null);
        }

        if (await readStore.FindAssetAsync(assetId, cancellationToken) is null)
        {
            return (SupportOutcome.NotFound, null);
        }

        return (SupportOutcome.Done, await readStore.GetCapabilitiesAsync(assetId, cancellationToken));
    }

    public async Task<(SupportOutcome Outcome, VpnSupportState? State)> GetVpnStateAsync(
        Guid callerUserId, CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.SupportVpnRead, cancellationToken))
        {
            return (SupportOutcome.Forbidden, null);
        }

        // Explicit unsupported state: provider selection/integration is
        // Yousef-owned (O-P7) and no provider is configured in this build.
        return (SupportOutcome.Done, new VpnSupportState(
            Supported: false,
            Provider: "unavailable",
            Reason: "VPN provider integration is pending site inventory and provider selection (owner: Yousef Hesham)."));
    }

    public async Task<(SupportOutcome Outcome, IReadOnlyList<BackupRun>? Runs)> GetBackupRunsAsync(
        Guid callerUserId, CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.SupportBackupRead, cancellationToken))
        {
            return (SupportOutcome.Forbidden, null);
        }

        return (SupportOutcome.Done, await readStore.GetBackupRunsAsync(cancellationToken));
    }

    public async Task<(SupportOutcome Outcome, IReadOnlyList<RestoreDrill>? Drills)> GetRestoreDrillsAsync(
        Guid callerUserId, CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.SupportBackupRead, cancellationToken))
        {
            return (SupportOutcome.Forbidden, null);
        }

        return (SupportOutcome.Done, await readStore.GetRestoreDrillsAsync(cancellationToken));
    }

    public async Task<(SupportOutcome Outcome, (OperationsJob Job, IReadOnlyList<OperationsJobStep> Steps)? Detail)>
        GetOperationAsync(Guid callerUserId, Guid jobId, CancellationToken cancellationToken)
    {
        if (!await CallerHasAsync(callerUserId, PermissionCatalog.SupportOverviewRead, cancellationToken) &&
            !await CallerHasAsync(callerUserId, PermissionCatalog.SupportNetworkRead, cancellationToken))
        {
            return (SupportOutcome.Forbidden, null);
        }

        var job = await readStore.FindJobAsync(jobId, cancellationToken);
        if (job is null)
        {
            return (SupportOutcome.NotFound, null);
        }

        var access = await authorizationService.LoadAsync(callerUserId, cancellationToken);
        if (access is null || !CanReadOperation(access, job))
        {
            return (SupportOutcome.Forbidden, null);
        }

        return (SupportOutcome.Done, (job, await readStore.GetStepsAsync(jobId, cancellationToken)));
    }

    /// <summary>Job visibility: own jobs, or any job when the caller holds the operation's permission.</summary>
    private static bool CanReadOperation(EffectiveAccess access, OperationsJob job) =>
        job.ActorUserId == access.UserId ||
        (OperationPermissionFor(job.OperationType) is { } permission &&
         ResourceAuthorizationService.HasPermission(access, permission));

    internal static string? OperationPermissionFor(string operationType) => operationType switch
    {
        "network.change" => PermissionCatalog.SupportNetworkApply,
        "vpn.apply" => PermissionCatalog.SupportVpnManage,
        "service.restart" => PermissionCatalog.SupportServicesRestart,
        "backup.run" => PermissionCatalog.SupportBackupRun,
        "restore.apply" => PermissionCatalog.SupportRestoreApply,
        "release.apply" => PermissionCatalog.SupportUpdatesApply,
        _ => null,
    };

    public static string EncodeCursor(ClientLogEvent last) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes($"{last.ServerReceivedAtUtc.Ticks}:{last.Id}"))
            .Replace('+', '-').Replace('/', '_').TrimEnd('=');

    public static (long Ticks, Guid Id)? DecodeCursor(string? cursor)
    {
        if (string.IsNullOrWhiteSpace(cursor))
        {
            return null;
        }

        try
        {
            var padded = cursor.Replace('-', '+').Replace('_', '/');
            padded = padded.PadRight(padded.Length + ((4 - padded.Length % 4) % 4), '=');
            var text = Encoding.UTF8.GetString(Convert.FromBase64String(padded));
            var parts = text.Split(':');
            return parts.Length == 2 && long.TryParse(parts[0], out var ticks) && Guid.TryParse(parts[1], out var id)
                ? (ticks, id)
                : null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private async Task<bool> CallerHasAsync(Guid callerUserId, string permission, CancellationToken ct)
    {
        var access = await authorizationService.LoadAsync(callerUserId, ct);
        return access is not null && ResourceAuthorizationService.HasPermission(access, permission);
    }

    private static DeviceFleetEntry ToEntry(Device device, IReadOnlyDictionary<Guid, DateTimeOffset> latest) =>
        new(device.Id, device.OwnerUserId, device.Label, device.Status.ToString(),
            latest.TryGetValue(device.Id, out var seen) ? seen : null);
}
