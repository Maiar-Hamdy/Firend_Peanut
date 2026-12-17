using System.Text.Json;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Support;

namespace FriendPeanut.Application.Features.Support;

public enum TelemetryOutcome
{
    Done,
    Forbidden,
    NotFound,
    ValidationFailed,
}

public sealed record TelemetryEventInput(
    string StreamId,
    long Sequence,
    Guid? SessionId,
    string? AppVersion,
    string? Platform,
    string Component,
    string Level,
    string EventCode,
    string? Message,
    IReadOnlyDictionary<string, string>? Properties,
    string? TraceId,
    DateTimeOffset ClientOccurredAtUtc);

public sealed record TelemetryIngestResult(
    TelemetryOutcome Outcome,
    int Accepted,
    int Duplicates,
    long HighestContiguousSequence,
    IReadOnlyList<long> MissingSequences);

/// <summary>
/// SUP-03 telemetry ingestion + heartbeats (SUP-01): authenticated device
/// owner + approved device only; bounded batches; sequence deduplication;
/// contiguous ACK with visible gaps; secret-like properties are dropped at
/// ingestion so persisted logs can never carry credentials (CHARTER §5).
/// </summary>
public sealed class TelemetryService(
    IDeviceStore deviceStore,
    ITelemetryStore telemetryStore,
    IHeartbeatStore heartbeatStore,
    IAuditRecorder auditRecorder,
    IClock clock,
    IUnitOfWork unitOfWork,
    SupportTelemetryOptions options)
{
    private static readonly HashSet<string> KnownLevels = new(StringComparer.OrdinalIgnoreCase)
    {
        "Trace", "Debug", "Information", "Warning", "Error", "Critical",
    };

    private static readonly string[] SecretKeyFragments =
        ["password", "passwd", "token", "secret", "otp", "authorization", "credential", "apikey", "api_key"];

    public async Task<TelemetryIngestResult> IngestAsync(
        Guid callerUserId,
        Guid deviceId,
        IReadOnlyList<TelemetryEventInput> events,
        string? traceId,
        CancellationToken cancellationToken)
    {
        var empty = new TelemetryIngestResult(TelemetryOutcome.ValidationFailed, 0, 0, 0, []);
        if (events.Count == 0 || events.Count > options.MaxBatchEvents)
        {
            return empty;
        }

        if (events.Any(e => string.IsNullOrWhiteSpace(e.StreamId) || string.IsNullOrWhiteSpace(e.Component) ||
                            string.IsNullOrWhiteSpace(e.EventCode) || e.Sequence < 0 ||
                            !KnownLevels.Contains(e.Level)))
        {
            return empty;
        }

        var device = await deviceStore.FindDeviceByIdAsync(deviceId, cancellationToken);
        if (device is null)
        {
            return new TelemetryIngestResult(TelemetryOutcome.NotFound, 0, 0, 0, []);
        }

        if (device.OwnerUserId != callerUserId || !device.IsApproved)
        {
            return new TelemetryIngestResult(TelemetryOutcome.Forbidden, 0, 0, 0, []);
        }

        var now = clock.UtcNow;
        var accepted = 0;
        var duplicates = 0;
        long highestContiguous = 0;
        var missing = new List<long>();

        foreach (var streamGroup in events.GroupBy(e => e.StreamId.Trim()))
        {
            var streamId = streamGroup.Key;
            await telemetryStore.EnsureStreamAsync(deviceId, streamId, now, cancellationToken);
            var existing = await telemetryStore.GetSequencesAsync(deviceId, streamId, cancellationToken);
            var known = new HashSet<long>(existing);
            var acceptedEvents = new List<ClientLogEvent>();

            foreach (var input in streamGroup)
            {
                if (!known.Add(input.Sequence))
                {
                    duplicates++;
                    continue;
                }

                acceptedEvents.Add(new ClientLogEvent(
                    Guid.NewGuid(),
                    deviceId,
                    streamId,
                    input.Sequence,
                    input.SessionId,
                    Truncate(input.AppVersion, 64),
                    Truncate(input.Platform, 64),
                    Truncate(input.Component.Trim(), 128)!,
                    CanonicalLevel(input.Level),
                    Truncate(input.EventCode.Trim(), 128)!,
                    Truncate(input.Message, 512),
                    RedactedPropertiesJson(input.Properties),
                    Truncate(input.TraceId, 128),
                    input.ClientOccurredAtUtc,
                    now));
                accepted++;
            }

            telemetryStore.AddEvents(acceptedEvents);

            var stored = new HashSet<long>(existing);
            stored.UnionWith(acceptedEvents.Select(e => e.Sequence));
            var contiguous = await telemetryStore.GetHighestContiguousAsync(deviceId, streamId, cancellationToken);
            while (stored.Contains(contiguous + 1))
            {
                contiguous++;
            }

            if (contiguous > highestContiguous)
            {
                highestContiguous = contiguous;
            }

            await telemetryStore.AdvanceReceiptAsync(deviceId, streamId, contiguous, now, cancellationToken);

            // Visible gaps for this stream (computed pre-commit from known state).
            if (stored.Count > 0)
            {
                var max = stored.Max();
                for (var seq = 1; seq <= max && missing.Count < 100; seq++)
                {
                    if (!stored.Contains(seq))
                    {
                        missing.Add(seq);
                    }
                }
            }
        }

        auditRecorder.Record(new SecurityAuditEvent(now, callerUserId, "support.telemetry.ingested", deviceId.ToString(), traceId));
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new TelemetryIngestResult(TelemetryOutcome.Done, accepted, duplicates, highestContiguous, missing);
    }

    public async Task<TelemetryOutcome> RecordHeartbeatAsync(
        Guid callerUserId,
        Guid deviceId,
        string? appVersion,
        string? agentVersion,
        DateTimeOffset clientObservedAtUtc,
        string? traceId,
        CancellationToken cancellationToken)
    {
        var device = await deviceStore.FindDeviceByIdAsync(deviceId, cancellationToken);
        if (device is null)
        {
            return TelemetryOutcome.NotFound;
        }

        if (device.OwnerUserId != callerUserId || !device.IsApproved)
        {
            return TelemetryOutcome.Forbidden;
        }

        heartbeatStore.AddHeartbeat(new DeviceHeartbeat(
            Guid.NewGuid(), deviceId, Truncate(appVersion, 64), Truncate(agentVersion, 64),
            clientObservedAtUtc, clock.UtcNow));
        auditRecorder.Record(new SecurityAuditEvent(
            clock.UtcNow, callerUserId, "support.device.heartbeat", deviceId.ToString(), traceId));
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return TelemetryOutcome.Done;
    }

    internal static bool IsSensitivePropertyKey(string key) =>
        SecretKeyFragments.Any(fragment => key.Contains(fragment, StringComparison.OrdinalIgnoreCase));

    internal static string? RedactedPropertiesJson(IReadOnlyDictionary<string, string>? properties)
    {
        if (properties is null || properties.Count == 0)
        {
            return null;
        }

        var safe = new Dictionary<string, string>();
        foreach (var (key, value) in properties)
        {
            if (IsSensitivePropertyKey(key))
            {
                continue;
            }

            safe[Truncate(key, 64)!] = Truncate(value, 256) ?? string.Empty;
        }

        return safe.Count == 0 ? null : JsonSerializer.Serialize(safe);
    }

    private static string CanonicalLevel(string level) =>
        KnownLevels.First(k => k.Equals(level, StringComparison.OrdinalIgnoreCase));

    private static string? Truncate(string? value, int maxLength) =>
        value is { Length: > 0 } && value.Length > maxLength ? value[..maxLength] : value;
}
