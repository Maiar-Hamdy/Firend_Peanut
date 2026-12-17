using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Features.Support;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;
using FriendPeanut.Domain.Support;

namespace FriendPeanut.Application.Tests;

/// <summary>
/// SUP-03 unit tests: batch bounds, dedup/ACK/gap computation, secret
/// redaction, device ownership — with in-memory fakes (real-PostgreSQL
/// proofs live in the integration suite).
/// </summary>
public class SupportServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    private static TelemetryEventInput Event(long sequence, Dictionary<string, string>? properties = null) =>
        new("stream-1", sequence, null, "1.0.0", "windows", "comp", "Information", "test.event", "msg", properties, "trace", Now);

    [Fact]
    public async Task Ingest_deduplicates_and_reports_contiguous_ack_and_gaps()
    {
        var fixture = new Fixture();

        var first = await fixture.Service.IngestAsync(
            fixture.OwnerId, fixture.Device.Id, [Event(1), Event(2), Event(4)], "trace", default);
        Assert.Equal(TelemetryOutcome.Done, first.Outcome);
        Assert.Equal(3, first.Accepted);
        Assert.Equal(0, first.Duplicates);
        Assert.Equal(2, first.HighestContiguousSequence);
        Assert.Equal([3L], first.MissingSequences);

        var repost = await fixture.Service.IngestAsync(
            fixture.OwnerId, fixture.Device.Id, [Event(2), Event(3)], "trace", default);
        Assert.Equal(1, repost.Accepted);
        Assert.Equal(1, repost.Duplicates);
        Assert.Equal(4, repost.HighestContiguousSequence);
        Assert.Empty(repost.MissingSequences);
    }

    [Fact]
    public async Task Secret_like_properties_are_dropped_before_storage()
    {
        var fixture = new Fixture();

        var result = await fixture.Service.IngestAsync(
            fixture.OwnerId,
            fixture.Device.Id,
            [Event(1, new Dictionary<string, string>
            {
                ["password"] = "hunter2-secret",
                ["api_token"] = "abc123",
                ["note"] = "visible",
            })],
            "trace",
            default);

        Assert.Equal(TelemetryOutcome.Done, result.Outcome);
        var stored = Assert.Single(fixture.Telemetry.Events);
        Assert.NotNull(stored.PropertiesJson);
        Assert.DoesNotContain("hunter2-secret", stored.PropertiesJson);
        Assert.DoesNotContain("abc123", stored.PropertiesJson);
        Assert.Contains("visible", stored.PropertiesJson);
    }

    [Fact]
    public async Task Oversized_batch_unknown_level_and_unapproved_or_foreign_devices_are_rejected()
    {
        var fixture = new Fixture();

        var oversized = await fixture.Service.IngestAsync(
            fixture.OwnerId, fixture.Device.Id, [Event(1), Event(2), Event(3), Event(4)], "trace", default);
        Assert.Equal(TelemetryOutcome.ValidationFailed, oversized.Outcome);

        var badLevel = Event(1) with { Level = "Verbose" };
        var invalid = await fixture.Service.IngestAsync(
            fixture.OwnerId, fixture.Device.Id, [badLevel], "trace", default);
        Assert.Equal(TelemetryOutcome.ValidationFailed, invalid.Outcome);

        var foreign = await fixture.Service.IngestAsync(
            Guid.NewGuid(), fixture.Device.Id, [Event(1)], "trace", default);
        Assert.Equal(TelemetryOutcome.Forbidden, foreign.Outcome);

        var pendingDevice = new Device(Guid.NewGuid(), fixture.OwnerId, null, Now);
        fixture.Devices.Add(pendingDevice);
        var unapproved = await fixture.Service.IngestAsync(
            fixture.OwnerId, pendingDevice.Id, [Event(1)], "trace", default);
        Assert.Equal(TelemetryOutcome.Forbidden, unapproved.Outcome);
    }

    private sealed class Fixture
    {
        public Fixture()
        {
            var device = new Device(Guid.NewGuid(), OwnerId, null, Now);
            device.Approve(Now);
            Devices.Add(device);
            Service = new TelemetryService(
                new FakeDeviceStore(Devices),
                Telemetry,
                new FakeHeartbeatStore(),
                new FakeAudit(),
                new FakeClock(),
                new FakeUow(),
                new SupportTelemetryOptions { MaxBatchEvents = 3, MaxBundleEvents = 5 });
        }

        public Guid OwnerId { get; } = Guid.NewGuid();

        public List<Device> Devices { get; } = [];

        public Device Device => Devices[0];

        public FakeTelemetryStore Telemetry { get; } = new();

        public TelemetryService Service { get; }
    }

    private sealed class FakeDeviceStore(List<Device> devices) : IDeviceStore
    {
        public void AddDevice(Device device, DeviceCertificate certificate, DeviceEnrollment enrollment) =>
            devices.Add(device);

        public Task<Device?> FindDeviceByIdAsync(Guid deviceId, CancellationToken ct) =>
            Task.FromResult(devices.FirstOrDefault(d => d.Id == deviceId));

        public Task<DeviceEnrollment?> FindPendingEnrollmentAsync(Guid deviceId, CancellationToken ct) =>
            throw new NotImplementedException();

        public Task<IReadOnlyList<DeviceCertificate>> GetCertificatesAsync(Guid deviceId, CancellationToken ct) =>
            throw new NotImplementedException();
    }

    private sealed class FakeTelemetryStore : ITelemetryStore
    {
        public List<ClientLogEvent> Events { get; } = [];

        private readonly Dictionary<(Guid, string), long> _receipts = [];

        public Task EnsureStreamAsync(Guid deviceId, string streamId, DateTimeOffset nowUtc, CancellationToken ct) =>
            Task.CompletedTask;

        public Task<HashSet<long>> GetSequencesAsync(Guid deviceId, string streamId, CancellationToken ct) =>
            Task.FromResult(Events.Where(e => e.DeviceId == deviceId && e.StreamId == streamId)
                .Select(e => e.Sequence).ToHashSet());

        public Task<long> GetHighestContiguousAsync(Guid deviceId, string streamId, CancellationToken ct) =>
            Task.FromResult(_receipts.TryGetValue((deviceId, streamId), out var v) ? v : 0L);

        public void AddEvents(IReadOnlyList<ClientLogEvent> events) => Events.AddRange(events);

        public Task AdvanceReceiptAsync(
            Guid deviceId, string streamId, long highestContiguous, DateTimeOffset nowUtc, CancellationToken ct)
        {
            _receipts[(deviceId, streamId)] = highestContiguous;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<ClientLogEvent>> QueryEventsAsync(
            LogQueryFilter filter, int limit, CancellationToken ct) =>
            throw new NotImplementedException();
    }

    private sealed class FakeHeartbeatStore : IHeartbeatStore
    {
        public List<DeviceHeartbeat> Heartbeats { get; } = [];

        public void AddHeartbeat(DeviceHeartbeat heartbeat) => Heartbeats.Add(heartbeat);

        public Task<IReadOnlyDictionary<Guid, DateTimeOffset>> GetLatestHeartbeatPerDeviceAsync(CancellationToken ct) =>
            throw new NotImplementedException();

        public Task<int> CountHeartbeatsSinceAsync(DateTimeOffset sinceUtc, CancellationToken ct) =>
            Task.FromResult(Heartbeats.Count(h => h.ServerReceivedAtUtc >= sinceUtc));
    }

    private sealed class FakeAudit : IAuditRecorder
    {
        public void Record(SecurityAuditEvent auditEvent)
        {
        }
    }

    private sealed class FakeClock : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = Now;
    }

        private sealed class FakeUow : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
        public Task BeginTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task CommitTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task RollbackTransactionAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void ResetChangeTracker() { }
    }
}
