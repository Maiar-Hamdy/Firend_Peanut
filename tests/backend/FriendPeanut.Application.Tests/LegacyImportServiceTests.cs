using FriendPeanut.Application.Authorization;
using FriendPeanut.Application.Common.Transactions;
using FriendPeanut.Application.Features.Support;
using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;
using FriendPeanut.Domain.Support;

namespace FriendPeanut.Application.Tests;

/// <summary>
/// OPS-05/06 unit tests: staging dedup, validation, reconciliation gates —
/// with in-memory fakes (real-PostgreSQL proofs in the integration suite).
/// </summary>
public class LegacyImportServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Stage_validate_reconcile_accept_cutover_flow_with_dedup_and_gates()
    {
        var fixture = new Fixture();
        var (outcome, batch) = await fixture.Service.CreateBatchAsync(
            fixture.CallerId, "legacy-2026", "fp-123", "trace", default);
        Assert.Equal(SupportOutcome.Done, outcome);
        Assert.NotNull(batch);

        var staged = await fixture.Service.StageRowsAsync(
            fixture.CallerId,
            batch!.Id,
            [
                new ImportStageRowInput("stock.opening", "k1", """{"quantity":"1.500"}"""),
                new ImportStageRowInput("stock.opening", "k1", """{"quantity":"1.500"}"""),
                new ImportStageRowInput("stock.opening", "k2", """{"quantity":"1.500"}"""),
                new ImportStageRowInput("stock.opening", "k3", "not-json"),
            ],
            "trace",
            default);
        Assert.Equal(SupportOutcome.Done, staged.Outcome);
        Assert.Equal(3, staged.Accepted);
        Assert.Equal(1, staged.Duplicates);
        Assert.Equal(0, staged.Rejected);

        var (validateOutcome, valid, invalid) = await fixture.Service.ValidateAsync(
            fixture.CallerId, batch.Id, "trace", default);
        Assert.Equal(SupportOutcome.Done, validateOutcome);
        Assert.Equal(2, valid);
        Assert.Equal(1, invalid);

        var (reconcileOutcome, mismatch) = await fixture.Service.ReconcileAsync(
            fixture.CallerId, batch.Id, new Dictionary<string, string> { ["stock.opening"] = "9.999" }, "trace", default);
        Assert.Equal(SupportOutcome.Done, reconcileOutcome);
        Assert.Equal(1, mismatch!.DiscrepancyCount);

        // Acceptance is gated on a clean reconciliation.
        Assert.Equal(SupportOutcome.Conflict,
            await fixture.Service.AcceptAsync(fixture.CallerId, batch.Id, "trace", default));

        var (cleanOutcome, clean) = await fixture.Service.ReconcileAsync(
            fixture.CallerId, batch.Id, new Dictionary<string, string> { ["stock.opening"] = "3.000" }, "trace", default);
        Assert.Equal(SupportOutcome.Done, cleanOutcome);
        Assert.Equal(0, clean!.DiscrepancyCount);

        Assert.Equal(SupportOutcome.Done,
            await fixture.Service.AcceptAsync(fixture.CallerId, batch.Id, "trace", default));
        Assert.Equal(SupportOutcome.Done,
            await fixture.Service.MarkCutoverReadyAsync(fixture.CallerId, batch.Id, "trace", default));
    }

    [Fact]
    public async Task Extraction_is_truthfully_unavailable_and_extracts_nothing()
    {
        var fixture = new Fixture();
        var (_, batch) = await fixture.Service.CreateBatchAsync(fixture.CallerId, "legacy", "fp", "trace", default);

        var outcome = await fixture.Service.ExtractIntoBatchAsync(
            fixture.CallerId, batch!.Id, "C:\\missing.mdb", "trace", default);

        Assert.Equal(SupportOutcome.GatewayUnavailable, outcome);
        Assert.Empty(fixture.ImportStore.Rows);
    }

    [Fact]
    public async Task Caller_without_import_permission_is_forbidden()
    {
        var fixture = new Fixture();
        fixture.Authorization.Unrestricted.Clear();

        var (outcome, _) = await fixture.Service.CreateBatchAsync(
            Guid.NewGuid(), "legacy", "fp", "trace", default);

        Assert.Equal(SupportOutcome.Forbidden, outcome);
    }

    private sealed class Fixture
    {
        public Fixture()
        {
            Authorization.Unrestricted.UnionWith(PermissionCatalog.OpsPermissions);
            Service = new LegacyImportService(
                new ResourceAuthorizationService(Authorization, UserStore),
                ImportStore,
                new FakeExtractor(),
                new FakeAudit(),
                new FakeClock(),
                new FakeUow());
        }

        public Guid CallerId { get; } = Guid.NewGuid();

        public FakeImportStore ImportStore { get; } = new();

        public FakeAuthorizationStore Authorization { get; } = new();

        public FakeUserStore UserStore { get; } = new();

        public LegacyImportService Service { get; }
    }

    private sealed class FakeExtractor : ILegacySourceExtractor
    {
        public Task<ExtractionResult> ExtractAsync(string sourcePath, CancellationToken cancellationToken) =>
            Task.FromResult(new ExtractionResult(false, "unavailable (test fake)", []));
    }

    private sealed class FakeImportStore : IImportStore
    {
        public List<ImportBatch> Batches { get; } = [];

        public List<ImportMappingRow> Rows { get; } = [];

        public List<ImportError> Errors { get; } = [];

        public List<ReconciliationReport> Reports { get; } = [];

        public void AddBatch(ImportBatch batch) => Batches.Add(batch);

        public Task<ImportBatch?> FindBatchAsync(Guid batchId, CancellationToken ct) =>
            Task.FromResult(Batches.FirstOrDefault(b => b.Id == batchId));

        public Task<HashSet<string>> GetExistingSourceKeysAsync(
            Guid batchId, string entityType, CancellationToken ct) =>
            Task.FromResult(Rows.Where(r => r.BatchId == batchId && r.EntityType == entityType)
                .Select(r => r.SourceKey).ToHashSet(StringComparer.Ordinal));

        public void AddRows(IReadOnlyList<ImportMappingRow> rows) => Rows.AddRange(rows);

        public Task<IReadOnlyList<ImportMappingRow>> GetRowsAsync(Guid batchId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<ImportMappingRow>>(
                Rows.Where(r => r.BatchId == batchId).ToList());

        public void AddErrors(IReadOnlyList<ImportError> errors) => Errors.AddRange(errors);

        public void AddReport(ReconciliationReport report) => Reports.Add(report);

        public Task<ReconciliationReport?> GetLatestReportAsync(Guid batchId, CancellationToken ct) =>
            // Insertion order models time progression (fake clock is fixed).
            Task.FromResult(Reports.LastOrDefault(r => r.BatchId == batchId));
    }

    private sealed class FakeAuthorizationStore : IAuthorizationStore
    {
        public HashSet<string> Unrestricted { get; } = new(StringComparer.Ordinal);

        public Task<IReadOnlyList<Guid>> GetRoleIdsAsync(Guid userId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Guid>>([]);

        public Task<IReadOnlyList<string>> GetUnrestrictedPermissionNamesAsync(
            Guid userId, IReadOnlyList<Guid> roleIds, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<string>>(Unrestricted.ToArray());

        public Task<IReadOnlyList<ResourceGrant>> GetGrantsAsync(
            Guid userId, IReadOnlyList<Guid> roleIds, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<ResourceGrant>>([]);

        public Task<Guid?> FindRoleIdByCodeAsync(string roleCode, CancellationToken ct) =>
            Task.FromResult<Guid?>(Guid.NewGuid());

        public Task<bool> PermissionExistsAsync(string permissionName, CancellationToken ct) =>
            Task.FromResult(PermissionCatalog.IsKnown(permissionName));
    }

    private sealed class FakeUserStore : IUserAccountStore
    {
        public Dictionary<Guid, User> Users { get; } = [];

        public Task<User?> FindByNormalizedLoginAsync(string normalizedLogin, CancellationToken ct) =>
            Task.FromResult(Users.Values.FirstOrDefault(u => u.NormalizedLogin == normalizedLogin));

        public Task<User?> FindByIdAsync(Guid userId, CancellationToken ct) =>
            Task.FromResult<User?>(
                Users.TryGetValue(userId, out var user) ? user : new User(userId, "CALLER@EXAMPLE.COM", "hash"));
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
