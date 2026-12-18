namespace FriendPeanut.Domain.Support;

/// <summary>Managed asset registered for support operations (DATA §7). Registration is a commissioning act; no adapter capability is implied by a row's existence.</summary>
public sealed class ManagedAsset
{
    private ManagedAsset()
    {
    }

    public ManagedAsset(Guid id, string name, string assetType, string? observedVersion, DateTimeOffset createdAtUtc)
    {
        Id = id;
        Name = name;
        AssetType = assetType;
        ObservedVersion = observedVersion;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string AssetType { get; private set; } = string.Empty;

    public string? ObservedVersion { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; set; }
}

/// <summary>Capability snapshot for one asset/setting (DATA §7). Unsupported rows carry an explicit reason — desired state is never reported as applied.</summary>
public sealed class AssetCapability
{
    private AssetCapability()
    {
    }

    public AssetCapability(
        Guid id,
        Guid assetId,
        string settingCode,
        bool isReadable,
        bool isWritable,
        string? unsupportedReason,
        string? observedVersion,
        DateTimeOffset observedAtUtc)
    {
        Id = id;
        AssetId = assetId;
        SettingCode = settingCode;
        IsReadable = isReadable;
        IsWritable = isWritable;
        UnsupportedReason = unsupportedReason;
        ObservedVersion = observedVersion;
        ObservedAtUtc = observedAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid AssetId { get; private set; }

    public string SettingCode { get; private set; } = string.Empty;

    public bool IsReadable { get; private set; }

    public bool IsWritable { get; private set; }

    public string? UnsupportedReason { get; private set; }

    public string? ObservedVersion { get; private set; }

    public DateTimeOffset ObservedAtUtc { get; private set; }
}

/// <summary>One device heartbeat. Server receive time is authoritative; client observedAt is diagnostic (API §6).</summary>
public sealed class DeviceHeartbeat
{
    private DeviceHeartbeat()
    {
    }

    public DeviceHeartbeat(
        Guid id,
        Guid deviceId,
        string? appVersion,
        string? agentVersion,
        DateTimeOffset clientObservedAtUtc,
        DateTimeOffset serverReceivedAtUtc)
    {
        Id = id;
        DeviceId = deviceId;
        AppVersion = appVersion;
        AgentVersion = agentVersion;
        ClientObservedAtUtc = clientObservedAtUtc;
        ServerReceivedAtUtc = serverReceivedAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid DeviceId { get; private set; }

    public string? AppVersion { get; private set; }

    public string? AgentVersion { get; private set; }

    public DateTimeOffset ClientObservedAtUtc { get; private set; }

    public DateTimeOffset ServerReceivedAtUtc { get; private set; }
}

/// <summary>Registered telemetry stream per device (DATA §7). Deduplication key is (device, stream, sequence).</summary>
public sealed class TelemetryStream
{
    private TelemetryStream()
    {
    }

    public TelemetryStream(Guid id, Guid deviceId, string streamId, DateTimeOffset createdAtUtc)
    {
        Id = id;
        DeviceId = deviceId;
        StreamId = streamId;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid DeviceId { get; private set; }

    public string StreamId { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; private set; }
}

/// <summary>
/// One ingested client log event (DATA §7). Properties are stored only after
/// secret-key redaction at ingestion; client fields are validated and
/// untrusted — server receive time is authoritative.
/// </summary>
public sealed class ClientLogEvent
{
    private ClientLogEvent()
    {
    }

    public ClientLogEvent(
        Guid id,
        Guid deviceId,
        string streamId,
        long sequence,
        Guid? sessionId,
        string? appVersion,
        string? platform,
        string component,
        string level,
        string eventCode,
        string? message,
        string? propertiesJson,
        string? traceId,
        DateTimeOffset clientOccurredAtUtc,
        DateTimeOffset serverReceivedAtUtc)
    {
        Id = id;
        DeviceId = deviceId;
        StreamId = streamId;
        Sequence = sequence;
        SessionId = sessionId;
        AppVersion = appVersion;
        Platform = platform;
        Component = component;
        Level = level;
        EventCode = eventCode;
        Message = message;
        PropertiesJson = propertiesJson;
        TraceId = traceId;
        ClientOccurredAtUtc = clientOccurredAtUtc;
        ServerReceivedAtUtc = serverReceivedAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid DeviceId { get; private set; }

    public string StreamId { get; private set; } = string.Empty;

    public long Sequence { get; private set; }

    public Guid? SessionId { get; private set; }

    public string? AppVersion { get; private set; }

    public string? Platform { get; private set; }

    public string Component { get; private set; } = string.Empty;

    public string Level { get; private set; } = string.Empty;

    public string EventCode { get; private set; } = string.Empty;

    public string? Message { get; private set; }

    public string? PropertiesJson { get; private set; }

    public string? TraceId { get; private set; }

    public DateTimeOffset ClientOccurredAtUtc { get; private set; }

    public DateTimeOffset ServerReceivedAtUtc { get; private set; }
}

/// <summary>Highest contiguous acknowledged sequence per (device, stream) (DATA §7).</summary>
public sealed class TelemetryIngestReceipt
{
    private TelemetryIngestReceipt()
    {
    }

    public TelemetryIngestReceipt(Guid id, Guid deviceId, string streamId, long highestContiguousSequence, DateTimeOffset updatedAtUtc)
    {
        Id = id;
        DeviceId = deviceId;
        StreamId = streamId;
        HighestContiguousSequence = highestContiguousSequence;
        UpdatedAtUtc = updatedAtUtc;
    }

    public Guid Id { get; private set; }

    public Guid DeviceId { get; private set; }

    public string StreamId { get; private set; } = string.Empty;

    public long HighestContiguousSequence { get; private set; }

    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public void AdvanceTo(long sequence, DateTimeOffset nowUtc)
    {
        if (sequence > HighestContiguousSequence)
        {
            HighestContiguousSequence = sequence;
            UpdatedAtUtc = nowUtc;
        }
    }
}
