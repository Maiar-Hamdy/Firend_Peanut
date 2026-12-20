using FriendPeanut.Domain.Finance;
using FriendPeanut.Domain.Reports;
using FriendPeanut.Domain.Trade;
using FriendPeanut.Domain.Inventory;
using FriendPeanut.Domain.Agriculture;
using FriendPeanut.Domain.Identity;
using FriendPeanut.Domain.Production;
using Microsoft.EntityFrameworkCore;

using FriendPeanut.Domain.Finance.Advanced;

using FriendPeanut.Domain.Ai;

using FriendPeanut.Application.Interfaces;
using FriendPeanut.Domain.Support;
using FriendPeanut.Domain.Common.ValueObjects;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Common;

using FriendPeanut.Domain.MasterData;
using FriendPeanut.Domain.Shared;

using FriendPeanut.Domain.PurchasesAndSales;

using FriendPeanut.Application.Common.Transactions;
namespace FriendPeanut.Infrastructure;

public class FriendPeanutDbContext : DbContext, IApplicationDbContext
{
    public FriendPeanutDbContext(DbContextOptions<FriendPeanutDbContext> options) : base(options) { }

    public DbSet<AppUser> AppUsers => Set<AppUser>();
    // Sprint 2 Finance DbSets
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<AccountingPeriod> AccountingPeriods => Set<AccountingPeriod>();
    public DbSet<Currency> Currencies => Set<Currency>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<JournalLine> JournalLines => Set<JournalLine>();
    public DbSet<CashDocument> CashDocuments => Set<CashDocument>();
    public DbSet<OpeningBalance> OpeningBalances => Set<OpeningBalance>();
    public DbSet<AccountingTemplate> AccountingTemplates => Set<AccountingTemplate>();
    public DbSet<AccountingTemplateLine> AccountingTemplateLines => Set<AccountingTemplateLine>();
    public DbSet<AppUser> Users => Set<AppUser>();
    // Sprint 2 Finance DbSets
    public DbSet<AuthSession> Sessions => Set<AuthSession>();
    // Sprint 2 Finance DbSets
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    // Sprint 2 Finance DbSets
    public DbSet<ResourceGrant> ResourceGrants => Set<ResourceGrant>();
    // Sprint 2 Finance DbSets
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    // Sprint 2 Finance DbSets
    public DbSet<Device> Devices => Set<Device>();
    // Sprint 2 Finance DbSets
    public DbSet<DeviceCertificate> DeviceCertificates => Set<DeviceCertificate>();
    // Sprint 2 Finance DbSets
    public DbSet<DeviceEnrollment> DeviceEnrollments => Set<DeviceEnrollment>();
    // Sprint 2 Finance DbSets
    public DbSet<DeviceHeartbeat> DeviceHeartbeats => Set<DeviceHeartbeat>();
    // Sprint 2 Finance DbSets
    public DbSet<TelemetryStream> TelemetryStreams => Set<TelemetryStream>();
    // Sprint 2 Finance DbSets
    public DbSet<ClientLogEvent> ClientLogEvents => Set<ClientLogEvent>();
    // Sprint 2 Finance DbSets
    public DbSet<TelemetryIngestReceipt> TelemetryIngestReceipts => Set<TelemetryIngestReceipt>();
    // Sprint 2 Finance DbSets
    public DbSet<OperationsJob> OperationsJobs => Set<OperationsJob>();
    // Sprint 2 Finance DbSets
    public DbSet<OperationsJobStep> OperationsJobSteps => Set<OperationsJobStep>();
    // Sprint 2 Finance DbSets
    public DbSet<ManagedAsset> ManagedAssets => Set<ManagedAsset>();
    // Sprint 2 Finance DbSets
    public DbSet<AssetCapability> AssetCapabilities => Set<AssetCapability>();
    // Sprint 2 Finance DbSets
    public DbSet<BackupRun> BackupRuns => Set<BackupRun>();
    // Sprint 2 Finance DbSets
    public DbSet<RestoreDrill> RestoreDrills => Set<RestoreDrill>();
    // Sprint 2 Finance DbSets
    public DbSet<NetworkChangePlan> NetworkChangePlans => Set<NetworkChangePlan>();
    // Sprint 2 Finance DbSets
    public DbSet<ReleaseManifest> ReleaseManifests => Set<ReleaseManifest>();
    // Sprint 2 Finance DbSets
    public DbSet<ReleaseJob> ReleaseJobs => Set<ReleaseJob>();
    // Sprint 2 Finance DbSets
    public DbSet<DiagnosticBundleJob> DiagnosticBundleJobs => Set<DiagnosticBundleJob>();
    // Sprint 2 Finance DbSets
    public DbSet<UsedOperationNonce> UsedOperationNonces => Set<UsedOperationNonce>();
    // Sprint 2 Finance DbSets
    public DbSet<ImportBatch> ImportBatches => Set<ImportBatch>();
    // Sprint 2 Finance DbSets
    public DbSet<ImportMappingRow> ImportMappingRows => Set<ImportMappingRow>();
    // Sprint 2 Finance DbSets
    public DbSet<ImportError> ImportErrors => Set<ImportError>();
    // Sprint 2 Finance DbSets
    public DbSet<ReconciliationReport> ReconciliationReports => Set<ReconciliationReport>();
    // Sprint 2 Finance DbSets
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    // Sprint 2 Finance DbSets
    public DbSet<Role> Roles => Set<Role>();
    // Sprint 2 Finance DbSets
    public DbSet<Permission> Permissions => Set<Permission>();
    // Sprint 2 Finance DbSets
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    // Sprint 2 Finance DbSets
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    // Sprint 2 Finance DbSets
    public DbSet<AuthSession> AuthSessions => Set<AuthSession>();
    // Sprint 2 Finance DbSets

    public DbSet<Unit> Units => Set<Unit>();
    // Sprint 2 Finance DbSets
    public DbSet<ItemCategory> ItemCategories => Set<ItemCategory>();
    // Sprint 2 Finance DbSets
    public DbSet<Item> Items => Set<Item>();
    // Sprint 2 Finance DbSets
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    // Sprint 2 Finance DbSets
    public DbSet<CostCenter> CostCenters => Set<CostCenter>();
    // Sprint 2 Finance DbSets
    public DbSet<Lot> Lots => Set<Lot>();
    // Sprint 2 Finance DbSets

    public DbSet<StockDocument> StockDocuments => Set<StockDocument>();
    // Sprint 2 Finance DbSets
    public DbSet<StockBalance> StockBalances => Set<StockBalance>();
    // Sprint 2 Finance DbSets
    public DbSet<StockCount> StockCounts => Set<StockCount>();
    // Sprint 2 Finance DbSets

    public DbSet<AgriSeason> AgriSeasons => Set<AgriSeason>();
    // Sprint 2 Finance DbSets
    public DbSet<AgriWorkUnit> AgriWorkUnits => Set<AgriWorkUnit>();
    // Sprint 2 Finance DbSets
    public DbSet<AgriStage> AgriStages => Set<AgriStage>();
    // Sprint 2 Finance DbSets
    public DbSet<HarvestReceipt> HarvestReceipts => Set<HarvestReceipt>();
    // Sprint 2 Finance DbSets
    public DbSet<AgriculturalCost> AgriculturalCosts => Set<AgriculturalCost>();
    // Sprint 2 Finance DbSets
    public DbSet<AgriculturalSeason> AgriculturalSeasons => Set<AgriculturalSeason>();
    // Sprint 2 Finance DbSets

    public DbSet<ProductionOrder> ProductionOrders => Set<ProductionOrder>();
    // Sprint 2 Finance DbSets
    public DbSet<PurchaseDocument> PurchaseDocuments => Set<PurchaseDocument>();
    // Sprint 2 Finance DbSets
    public DbSet<SalesDocument> SalesDocuments => Set<SalesDocument>();
    // Sprint 2 Finance DbSets
    public DbSet<CashBankAccount> CashBankAccounts => Set<CashBankAccount>();
    // Sprint 2 Finance DbSets
    public DbSet<Expense> Expenses => Set<Expense>();
    // Sprint 2 Finance DbSets
    // Sprint 2 Finance DbSets

        // SPRINT3_DBSETS
    public DbSet<TradeDocument> TradeDocuments => Set<TradeDocument>();
    public DbSet<TradeDocumentLine> TradeDocumentLines => Set<TradeDocumentLine>();
    public DbSet<Settlement> Settlements => Set<Settlement>();
        // SPRINT4_DBSETS
    public DbSet<BalanceEffect> BalanceEffects => Set<BalanceEffect>();
    public DbSet<CurrencyRateHistory> CurrencyRateHistories => Set<CurrencyRateHistory>();
    public DbSet<PartyFinancialProfile> PartyFinancialProfiles => Set<PartyFinancialProfile>();
    public DbSet<AssetRegister> AssetRegisters => Set<AssetRegister>();
    public DbSet<PartnerCapitalMovement> PartnerCapitalMovements => Set<PartnerCapitalMovement>();
    public DbSet<ExportJob> ExportJobs => Set<ExportJob>();
    public DbSet<AiConversation> AiConversations => Set<AiConversation>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Ignore<Money>();
        base.OnModelCreating(modelBuilder);        // SPRINT4_CONFIGS
        modelBuilder.ApplyConfiguration(new Persistence.Configurations.BalanceEffectConfiguration());
        modelBuilder.ApplyConfiguration(new Persistence.Configurations.CurrencyRateHistoryConfiguration());
        modelBuilder.ApplyConfiguration(new Persistence.Configurations.PartyFinancialProfileConfiguration());
        modelBuilder.ApplyConfiguration(new Persistence.Configurations.AssetRegisterConfiguration());
        modelBuilder.ApplyConfiguration(new Persistence.Configurations.PartnerCapitalMovementConfiguration());
        modelBuilder.ApplyConfiguration(new Persistence.Configurations.ExportJobConfiguration());
        modelBuilder.ApplyConfiguration(new Persistence.Configurations.AiConversationConfiguration());        // SPRINT3_CONFIGS
        modelBuilder.ApplyConfiguration(new Persistence.Configurations.TradeDocumentConfiguration());
        modelBuilder.ApplyConfiguration(new Persistence.Configurations.TradeDocumentLineConfiguration());
        modelBuilder.ApplyConfiguration(new Persistence.Configurations.SettlementConfiguration());        modelBuilder.ApplyConfiguration(new Persistence.Configurations.AccountConfiguration());
        modelBuilder.ApplyConfiguration(new Persistence.Configurations.JournalEntryConfiguration());
        modelBuilder.ApplyConfiguration(new Persistence.Configurations.JournalLineConfiguration());
        modelBuilder.ApplyConfiguration(new Persistence.Configurations.CashDocumentConfiguration());
        modelBuilder.ApplyConfiguration(new Persistence.Configurations.OpeningBalanceConfiguration());
        modelBuilder.ApplyConfiguration(new Persistence.Configurations.AccountingTemplateConfiguration());
        modelBuilder.ApplyConfiguration(new Persistence.Configurations.AccountingTemplateLineConfiguration());
            // IdempotencyRecord Configuration (INV-08)
            modelBuilder.Entity<IdempotencyRecord>(entity =>
            {
                entity.ToTable("idempotency_records");
                entity.HasKey(e => e.Id);
                entity.Property(e => e.IdempotencyKey).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Endpoint).IsRequired().HasMaxLength(500);
                entity.Property(e => e.ResponsePayload).IsRequired();
                entity.HasIndex(e => e.IdempotencyKey).IsUnique();
                entity.HasIndex(e => e.ExpiresAtUtc);
            });
        modelBuilder.HasDefaultSchema("friend_peanut");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FriendPeanutDbContext).Assembly);
        modelBuilder.Entity<UserRole>().HasKey(ur => new { ur.UserId, ur.RoleId });
        modelBuilder.Entity<RolePermission>().HasKey(rp => new { rp.RoleId, rp.PermissionId });
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<Entity>())
        {
            if (entry.State == EntityState.Modified)
            {
                var currentVersion = entry.Property(nameof(Entity.Version)).CurrentValue;
                long versionValue = currentVersion != null ? Convert.ToInt64(currentVersion) : 0;
                entry.Property(nameof(Entity.Version)).CurrentValue = versionValue + 1;
            }
        }
        return await base.SaveChangesAsync(cancellationToken);
    }
        public DbSet<Factory> Factories { get; set; } = null!;
        public DbSet<RunDefinition> RunDefinitions { get; set; } = null!;
        public DbSet<StockDocumentLine> StockDocumentLines { get; set; } = null!;
        public DbSet<Bayft> Bayfts { get; set; } = null!;
        public DbSet<Vehicle> Vehicles { get; set; } = null!;
        public DbSet<Trip> Trips { get; set; } = null!;
        public DbSet<EquipmentUsage> EquipmentUsages { get; set; } = null!;
        public DbSet<ItemAlias> ItemAliases { get; set; } = null!;
        public DbSet<Party> Parties { get; set; } = null!;
        public DbSet<UnitConversionRule> UnitConversionRules { get; set; } = null!;
        public DbSet<AttachmentMetadata> AttachmentMetadata { get; set; } = null!;
        public DbSet<StockLedgerEntry> StockLedgerEntries { get; set; } = null!;
        public DbSet<IdempotencyRecord> IdempotencyRecords { get; set; } = null!;

    // Auto-generated DbSets for Mayar requirements

    // Missing DbSet properties required by IApplicationDbContext
    public DbSet<NotificationThreshold> NotificationThresholds { get; set; } = null!;
    public DbSet<NotificationLog> NotificationLogs { get; set; } = null!;
    public DbSet<QuantityDiscrepancyReview> QuantityDiscrepancyReviews { get; set; } = null!;
    public DbSet<PartyBalance> PartyBalances { get; set; } = null!;
    public DbSet<InventoryLevel> InventoryLevels { get; set; } = null!;
    public DbSet<AgriculturalRecord> AgriculturalRecords { get; set; } = null!;
    public DbSet<ContractorStatement> ContractorStatements { get; set; } = null!;
    public DbSet<UserResourceScope> UserResourceScopes { get; set; } = null!;
}
