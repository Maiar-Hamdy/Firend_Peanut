using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FriendPeanut.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialClean : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "friend_peanut");

            migrationBuilder.CreateTable(
                name: "agri_stages",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkUnitId = table.Column<Guid>(type: "uuid", nullable: false),
                    name_ar = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    sequence_no = table.Column<int>(type: "integer", nullable: false),
                    StartsOn = table.Column<DateOnly>(type: "date", nullable: true),
                    EndsOn = table.Column<DateOnly>(type: "date", nullable: true),
                    version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_agri_stages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AgriculturalCosts",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CostDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric", nullable: false),
                    IsApproved = table.Column<bool>(type: "boolean", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AgriculturalCosts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AgriculturalSeasons",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    StartDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AgriculturalSeasons", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AgriSeasons",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    NameAr = table.Column<string>(type: "text", nullable: false),
                    StartsOn = table.Column<DateOnly>(type: "date", nullable: false),
                    EndsOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AgriSeasons", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AgriWorkUnits",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SeasonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    NameAr = table.Column<string>(type: "text", nullable: false),
                    AreaFeddan = table.Column<decimal>(type: "numeric", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AgriWorkUnits", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AppUser",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SlotNo = table.Column<short>(type: "smallint", nullable: false),
                    Username = table.Column<string>(type: "text", nullable: false),
                    DisplayName = table.Column<string>(type: "text", nullable: false),
                    PasswordHash = table.Column<string>(type: "text", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: false),
                    MustChangePassword = table.Column<bool>(type: "boolean", nullable: false),
                    RemoteAccessEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    FailedLoginCount = table.Column<int>(type: "integer", nullable: false),
                    SecurityStamp = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppUser", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "audit_events",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    occurred_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    actor_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    action = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    target = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    trace_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_audit_events", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "AuditEvents",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventType = table.Column<string>(type: "text", nullable: false),
                    EntityType = table.Column<string>(type: "text", nullable: false),
                    EntityId = table.Column<string>(type: "text", nullable: false),
                    OldValues = table.Column<string>(type: "text", nullable: true),
                    NewValues = table.Column<string>(type: "text", nullable: true),
                    Timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UserId = table.Column<string>(type: "text", nullable: true),
                    UserName = table.Column<string>(type: "text", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditEvents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AuthSession",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TokenHash = table.Column<string>(type: "text", nullable: false),
                    DeviceId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccessChannel = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    MfaVerifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    SecurityStamp = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuthSession", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "backup_runs",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    artifact_reference = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    size_bytes = table.Column<long>(type: "bigint", nullable: true),
                    error = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    started_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    completed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_backup_runs", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "CashBankAccounts",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    NameAr = table.Column<string>(type: "text", nullable: false),
                    AccountKind = table.Column<string>(type: "text", nullable: false),
                    LedgerAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsAgricultural = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CashBankAccounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CostCenters",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CostCenters", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Expenses",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CostCenterId = table.Column<Guid>(type: "uuid", nullable: false),
                    PartyId = table.Column<Guid>(type: "uuid", nullable: true),
                    Description = table.Column<string>(type: "text", nullable: false),
                    FinancialDocumentId = table.Column<Guid>(type: "uuid", nullable: true),
                    JournalDocumentId = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    DocumentNo = table.Column<string>(type: "text", nullable: false),
                    DocumentType = table.Column<string>(type: "text", nullable: false),
                    DocumentDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ApprovedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ApprovedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PostedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    PostedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Reason = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Expenses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HarvestReceipts",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AgriStageId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    LotId = table.Column<Guid>(type: "uuid", nullable: false),
                    QuantityBase = table.Column<decimal>(type: "numeric", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    StockDocumentId = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    DocumentNo = table.Column<string>(type: "text", nullable: false),
                    DocumentType = table.Column<string>(type: "text", nullable: false),
                    DocumentDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ApprovedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ApprovedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PostedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    PostedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Reason = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HarvestReceipts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ItemCategories",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    NameAr = table.Column<string>(type: "text", nullable: false),
                    ParentId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItemCategories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Items",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    NameAr = table.Column<string>(type: "text", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: true),
                    BaseUnitId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsApproved = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DeactivatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeactivatedBy = table.Column<string>(type: "text", nullable: true),
                    DeactivationReason = table.Column<string>(type: "text", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Items", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "JournalEntries",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceDocumentId = table.Column<Guid>(type: "uuid", nullable: true),
                    Description = table.Column<string>(type: "text", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    DocumentNo = table.Column<string>(type: "text", nullable: false),
                    DocumentType = table.Column<string>(type: "text", nullable: false),
                    DocumentDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ApprovedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ApprovedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PostedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    PostedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Reason = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JournalEntries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Lots",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LotNumber = table.Column<string>(type: "text", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductionDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiryDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lots", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "managed_assets",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    asset_type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    observed_version = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_managed_assets", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "outbox_messages",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_type = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    schema_version = table.Column<int>(type: "integer", nullable: false),
                    resource_type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    resource_id = table.Column<Guid>(type: "uuid", nullable: false),
                    resource_version = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    payload_json = table.Column<string>(type: "text", nullable: false),
                    occurred_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    available_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    lease_expires_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    lease_owner = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    attempt_count = table.Column<int>(type: "integer", nullable: false),
                    dead_lettered_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_outbox_messages", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "permissions",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    DescriptionAr = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_permissions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "ProductionOrders",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderNumber = table.Column<string>(type: "text", nullable: false),
                    FactoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    DocumentNo = table.Column<string>(type: "text", nullable: false),
                    DocumentType = table.Column<string>(type: "text", nullable: false),
                    DocumentDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ApprovedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ApprovedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    PostedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    PostedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Reason = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionOrders", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PurchaseDocuments",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentNumber = table.Column<string>(type: "text", nullable: false),
                    PartyId = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentDate = table.Column<DateOnly>(type: "date", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "numeric", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchaseDocuments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "release_manifests",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    version = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    manifest_json = table.Column<string>(type: "text", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_release_manifests", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "restore_drills",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    detail = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true),
                    started_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    completed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    measured_duration_seconds = table.Column<long>(type: "bigint", nullable: true),
                    measured_rpo_minutes = table.Column<decimal>(type: "numeric(18,3)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_restore_drills", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "roles",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    NameAr = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roles", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "SalesDocuments",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentNumber = table.Column<string>(type: "text", nullable: false),
                    PartyId = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentDate = table.Column<DateOnly>(type: "date", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "numeric", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SalesDocuments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "stock_balances",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    warehouse_id = table.Column<Guid>(type: "uuid", nullable: false),
                    lot_id = table.Column<Guid>(type: "uuid", nullable: true),
                    on_hand_quantity = table.Column<decimal>(type: "numeric(18,3)", nullable: false),
                    on_hand_unit_code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    reserved_quantity = table.Column<decimal>(type: "numeric(18,3)", nullable: false, defaultValue: 0m),
                    reserved_unit_code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_balances", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StockCounts",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    CountDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Notes = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockCounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StockDocuments",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentType = table.Column<int>(type: "integer", nullable: false),
                    ReferenceId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReferenceType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    DocumentNo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockDocuments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Units",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    NameAr = table.Column<string>(type: "text", nullable: false),
                    Dimension = table.Column<string>(type: "text", nullable: false),
                    BaseConversionFactor = table.Column<decimal>(type: "numeric", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Units", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "users",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    normalized_login = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    mfa_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    access_profile = table.Column<string>(type: "text", nullable: false),
                    display_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    remote_eligible = table.Column<bool>(type: "boolean", nullable: false),
                    access_failed_count = table.Column<int>(type: "integer", nullable: false),
                    lockout_end_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    security_version = table.Column<long>(type: "bigint", nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "Warehouses",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    NameAr = table.Column<string>(type: "text", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Warehouses", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "JournalLine",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    JournalEntryId = table.Column<Guid>(type: "uuid", nullable: false),
                    LineNo = table.Column<int>(type: "integer", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    CostCenterId = table.Column<Guid>(type: "uuid", nullable: true),
                    Debit = table.Column<decimal>(type: "numeric", nullable: false),
                    Credit = table.Column<decimal>(type: "numeric", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JournalLine", x => x.Id);
                    table.ForeignKey(
                        name: "FK_JournalLine_JournalEntries_JournalEntryId",
                        column: x => x.JournalEntryId,
                        principalSchema: "friend_peanut",
                        principalTable: "JournalEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "asset_capabilities",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    asset_id = table.Column<Guid>(type: "uuid", nullable: false),
                    setting_code = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    is_readable = table.Column<bool>(type: "boolean", nullable: false),
                    is_writable = table.Column<bool>(type: "boolean", nullable: false),
                    unsupported_reason = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    observed_version = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    observed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_asset_capabilities", x => x.id);
                    table.ForeignKey(
                        name: "FK_asset_capabilities_managed_assets_asset_id",
                        column: x => x.asset_id,
                        principalSchema: "friend_peanut",
                        principalTable: "managed_assets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductionCost",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    StageId = table.Column<Guid>(type: "uuid", nullable: true),
                    CostKind = table.Column<string>(type: "text", nullable: false),
                    ExpenseDocumentId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProductionOrderId = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionCost", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductionCost_ProductionOrders_ProductionOrderId",
                        column: x => x.ProductionOrderId,
                        principalSchema: "friend_peanut",
                        principalTable: "ProductionOrders",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProductionInput",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionInput", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductionInput_ProductionOrders_ProductionOrderId",
                        column: x => x.ProductionOrderId,
                        principalSchema: "friend_peanut",
                        principalTable: "ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProductionLoss",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric", nullable: false),
                    Reason = table.Column<string>(type: "text", nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionLoss", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductionLoss_ProductionOrders_ProductionOrderId",
                        column: x => x.ProductionOrderId,
                        principalSchema: "friend_peanut",
                        principalTable: "ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProductionOutput",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionOutput", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductionOutput_ProductionOrders_ProductionOrderId",
                        column: x => x.ProductionOrderId,
                        principalSchema: "friend_peanut",
                        principalTable: "ProductionOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "role_permissions",
                schema: "friend_peanut",
                columns: table => new
                {
                    role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    permission_id = table.Column<Guid>(type: "uuid", nullable: false),
                    RoleId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    PermissionId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_role_permissions", x => new { x.role_id, x.permission_id });
                    table.ForeignKey(
                        name: "FK_role_permissions_permissions_PermissionId1",
                        column: x => x.PermissionId1,
                        principalSchema: "friend_peanut",
                        principalTable: "permissions",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_role_permissions_permissions_permission_id",
                        column: x => x.permission_id,
                        principalSchema: "friend_peanut",
                        principalTable: "permissions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_role_permissions_roles_RoleId1",
                        column: x => x.RoleId1,
                        principalSchema: "friend_peanut",
                        principalTable: "roles",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_role_permissions_roles_role_id",
                        column: x => x.role_id,
                        principalSchema: "friend_peanut",
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StockDocumentLine",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StockDocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockDocumentLine", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StockDocumentLine_StockDocuments_StockDocumentId",
                        column: x => x.StockDocumentId,
                        principalSchema: "friend_peanut",
                        principalTable: "StockDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "devices",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    owner_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    label = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    status = table.Column<string>(type: "text", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    approved_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revoked_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_devices", x => x.id);
                    table.ForeignKey(
                        name: "FK_devices_users_owner_user_id",
                        column: x => x.owner_user_id,
                        principalSchema: "friend_peanut",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "diagnostic_bundle_jobs",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    filter_summary = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    event_count = table.Column<int>(type: "integer", nullable: false),
                    content = table.Column<string>(type: "text", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_diagnostic_bundle_jobs", x => x.id);
                    table.ForeignKey(
                        name: "FK_diagnostic_bundle_jobs_users_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalSchema: "friend_peanut",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "import_batches",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    source_fingerprint = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    accepted_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    accepted_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_import_batches", x => x.id);
                    table.ForeignKey(
                        name: "FK_import_batches_users_accepted_by_user_id",
                        column: x => x.accepted_by_user_id,
                        principalSchema: "friend_peanut",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_import_batches_users_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalSchema: "friend_peanut",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "network_change_plans",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    target_asset_id = table.Column<Guid>(type: "uuid", nullable: false),
                    desired_configuration_json = table.Column<string>(type: "text", nullable: false),
                    expected_observed_version = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    plan_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_network_change_plans", x => x.id);
                    table.ForeignKey(
                        name: "FK_network_change_plans_managed_assets_target_asset_id",
                        column: x => x.target_asset_id,
                        principalSchema: "friend_peanut",
                        principalTable: "managed_assets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_network_change_plans_users_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalSchema: "friend_peanut",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "release_jobs",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    manifest_id = table.Column<Guid>(type: "uuid", nullable: false),
                    state = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_release_jobs", x => x.id);
                    table.ForeignKey(
                        name: "FK_release_jobs_release_manifests_manifest_id",
                        column: x => x.manifest_id,
                        principalSchema: "friend_peanut",
                        principalTable: "release_manifests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_release_jobs_users_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalSchema: "friend_peanut",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "resource_grants",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    resource_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ResourceIds = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    role_id = table.Column<Guid>(type: "uuid", nullable: true),
                    dimension = table.Column<string>(type: "text", nullable: false),
                    PermissionId = table.Column<Guid>(type: "uuid", nullable: false),
                    permission_name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Scope = table.Column<string>(type: "text", nullable: true),
                    GrantedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    GrantedBy = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_resource_grants", x => x.id);
                    table.ForeignKey(
                        name: "FK_resource_grants_roles_role_id",
                        column: x => x.role_id,
                        principalSchema: "friend_peanut",
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_resource_grants_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "friend_peanut",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "user_roles",
                schema: "friend_peanut",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId1 = table.Column<Guid>(type: "uuid", nullable: false),
                    RoleId1 = table.Column<Guid>(type: "uuid", nullable: true),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_roles", x => new { x.user_id, x.role_id });
                    table.ForeignKey(
                        name: "FK_user_roles_AppUser_UserId1",
                        column: x => x.UserId1,
                        principalSchema: "friend_peanut",
                        principalTable: "AppUser",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_user_roles_roles_RoleId1",
                        column: x => x.RoleId1,
                        principalSchema: "friend_peanut",
                        principalTable: "roles",
                        principalColumn: "id");
                    table.ForeignKey(
                        name: "FK_user_roles_roles_role_id",
                        column: x => x.role_id,
                        principalSchema: "friend_peanut",
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_user_roles_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "friend_peanut",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "client_log_events",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    device_id = table.Column<Guid>(type: "uuid", nullable: false),
                    stream_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    sequence = table.Column<long>(type: "bigint", nullable: false),
                    session_id = table.Column<Guid>(type: "uuid", nullable: true),
                    app_version = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    platform = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    component = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    level = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    event_code = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    message = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    properties_json = table.Column<string>(type: "text", nullable: true),
                    trace_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    client_occurred_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    server_received_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_client_log_events", x => x.id);
                    table.ForeignKey(
                        name: "FK_client_log_events_devices_device_id",
                        column: x => x.device_id,
                        principalSchema: "friend_peanut",
                        principalTable: "devices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "device_certificates",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    device_id = table.Column<Guid>(type: "uuid", nullable: false),
                    public_fingerprint = table.Column<string>(type: "text", nullable: false),
                    expires_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    revoked_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_device_certificates", x => x.id);
                    table.ForeignKey(
                        name: "FK_device_certificates_devices_device_id",
                        column: x => x.device_id,
                        principalSchema: "friend_peanut",
                        principalTable: "devices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "device_enrollments",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    device_id = table.Column<Guid>(type: "uuid", nullable: false),
                    requested_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_device_enrollments", x => x.id);
                    table.ForeignKey(
                        name: "FK_device_enrollments_devices_device_id",
                        column: x => x.device_id,
                        principalSchema: "friend_peanut",
                        principalTable: "devices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_device_enrollments_users_requested_by_user_id",
                        column: x => x.requested_by_user_id,
                        principalSchema: "friend_peanut",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "device_heartbeats",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    device_id = table.Column<Guid>(type: "uuid", nullable: false),
                    app_version = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    agent_version = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    client_observed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    server_received_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_device_heartbeats", x => x.id);
                    table.ForeignKey(
                        name: "FK_device_heartbeats_devices_device_id",
                        column: x => x.device_id,
                        principalSchema: "friend_peanut",
                        principalTable: "devices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sessions",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    device_id = table.Column<Guid>(type: "uuid", nullable: true),
                    token_family_id = table.Column<Guid>(type: "uuid", nullable: false),
                    access_token_hash = table.Column<string>(type: "text", nullable: false),
                    access_expires_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    refresh_expires_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    security_version_at_issue = table.Column<long>(type: "bigint", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    revoked_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sessions", x => x.id);
                    table.ForeignKey(
                        name: "FK_sessions_devices_device_id",
                        column: x => x.device_id,
                        principalSchema: "friend_peanut",
                        principalTable: "devices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sessions_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "friend_peanut",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "telemetry_ingest_receipts",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    device_id = table.Column<Guid>(type: "uuid", nullable: false),
                    stream_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    highest_contiguous_sequence = table.Column<long>(type: "bigint", nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_telemetry_ingest_receipts", x => x.id);
                    table.ForeignKey(
                        name: "FK_telemetry_ingest_receipts_devices_device_id",
                        column: x => x.device_id,
                        principalSchema: "friend_peanut",
                        principalTable: "devices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "telemetry_streams",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    device_id = table.Column<Guid>(type: "uuid", nullable: false),
                    stream_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_telemetry_streams", x => x.id);
                    table.ForeignKey(
                        name: "FK_telemetry_streams_devices_device_id",
                        column: x => x.device_id,
                        principalSchema: "friend_peanut",
                        principalTable: "devices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "import_errors",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    batch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    row_reference = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    error_code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    detail = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_import_errors", x => x.id);
                    table.ForeignKey(
                        name: "FK_import_errors_import_batches_batch_id",
                        column: x => x.batch_id,
                        principalSchema: "friend_peanut",
                        principalTable: "import_batches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "import_mapping_rows",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    batch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    entity_type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    source_key = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    target_key = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    payload_json = table.Column<string>(type: "text", nullable: false),
                    row_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_import_mapping_rows", x => x.id);
                    table.ForeignKey(
                        name: "FK_import_mapping_rows_import_batches_batch_id",
                        column: x => x.batch_id,
                        principalSchema: "friend_peanut",
                        principalTable: "import_batches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "reconciliation_reports",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    batch_id = table.Column<Guid>(type: "uuid", nullable: false),
                    report_json = table.Column<string>(type: "text", nullable: false),
                    discrepancy_count = table.Column<int>(type: "integer", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reconciliation_reports", x => x.id);
                    table.ForeignKey(
                        name: "FK_reconciliation_reports_import_batches_batch_id",
                        column: x => x.batch_id,
                        principalSchema: "friend_peanut",
                        principalTable: "import_batches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_reconciliation_reports_users_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalSchema: "friend_peanut",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "operations_jobs",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    operation_type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    target_asset_id = table.Column<Guid>(type: "uuid", nullable: false),
                    actor_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    session_id = table.Column<Guid>(type: "uuid", nullable: true),
                    plan_id = table.Column<Guid>(type: "uuid", nullable: true),
                    parameters_json = table.Column<string>(type: "text", nullable: false),
                    plan_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    reason = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    state = table.Column<string>(type: "text", nullable: false),
                    error_code = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    step_code = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    rollback_armed = table.Column<bool>(type: "boolean", nullable: false),
                    confirmation_required = table.Column<bool>(type: "boolean", nullable: false),
                    confirmation_nonce_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    started_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    completed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_operations_jobs", x => x.id);
                    table.ForeignKey(
                        name: "FK_operations_jobs_managed_assets_target_asset_id",
                        column: x => x.target_asset_id,
                        principalSchema: "friend_peanut",
                        principalTable: "managed_assets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_operations_jobs_network_change_plans_plan_id",
                        column: x => x.plan_id,
                        principalSchema: "friend_peanut",
                        principalTable: "network_change_plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_operations_jobs_users_actor_user_id",
                        column: x => x.actor_user_id,
                        principalSchema: "friend_peanut",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "refresh_tokens",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_family_id = table.Column<Guid>(type: "uuid", nullable: false),
                    token_hash = table.Column<string>(type: "text", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    replaced_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    replaced_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                    revoked_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_refresh_tokens", x => x.id);
                    table.ForeignKey(
                        name: "FK_refresh_tokens_refresh_tokens_replaced_by_id",
                        column: x => x.replaced_by_id,
                        principalSchema: "friend_peanut",
                        principalTable: "refresh_tokens",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_refresh_tokens_sessions_session_id",
                        column: x => x.session_id,
                        principalSchema: "friend_peanut",
                        principalTable: "sessions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "operations_job_steps",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    job_id = table.Column<Guid>(type: "uuid", nullable: false),
                    step_code = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    detail = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    occurred_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_operations_job_steps", x => x.id);
                    table.ForeignKey(
                        name: "FK_operations_job_steps_operations_jobs_job_id",
                        column: x => x.job_id,
                        principalSchema: "friend_peanut",
                        principalTable: "operations_jobs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "used_operation_nonces",
                schema: "friend_peanut",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    job_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nonce_hash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    used_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_used_operation_nonces", x => x.id);
                    table.ForeignKey(
                        name: "FK_used_operation_nonces_operations_jobs_job_id",
                        column: x => x.job_id,
                        principalSchema: "friend_peanut",
                        principalTable: "operations_jobs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_agri_stages_WorkUnitId_sequence_no",
                schema: "friend_peanut",
                table: "agri_stages",
                columns: new[] { "WorkUnitId", "sequence_no" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_asset_capabilities_asset_setting",
                schema: "friend_peanut",
                table: "asset_capabilities",
                columns: new[] { "asset_id", "setting_code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_audit_events_occurred_at_utc",
                schema: "friend_peanut",
                table: "audit_events",
                column: "occurred_at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_client_log_events_server_received_at_utc",
                schema: "friend_peanut",
                table: "client_log_events",
                column: "server_received_at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_client_log_events_trace_id",
                schema: "friend_peanut",
                table: "client_log_events",
                column: "trace_id");

            migrationBuilder.CreateIndex(
                name: "ux_client_log_events_device_stream_sequence",
                schema: "friend_peanut",
                table: "client_log_events",
                columns: new[] { "device_id", "stream_id", "sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_device_certificates_device_id",
                schema: "friend_peanut",
                table: "device_certificates",
                column: "device_id");

            migrationBuilder.CreateIndex(
                name: "ux_device_certificates_public_fingerprint",
                schema: "friend_peanut",
                table: "device_certificates",
                column: "public_fingerprint",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_device_enrollments_device_id",
                schema: "friend_peanut",
                table: "device_enrollments",
                column: "device_id");

            migrationBuilder.CreateIndex(
                name: "IX_device_enrollments_requested_by_user_id",
                schema: "friend_peanut",
                table: "device_enrollments",
                column: "requested_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_device_heartbeats_device_seen",
                schema: "friend_peanut",
                table: "device_heartbeats",
                columns: new[] { "device_id", "server_received_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_devices_owner_user_id",
                schema: "friend_peanut",
                table: "devices",
                column: "owner_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_diagnostic_bundle_jobs_created_by_user_id",
                schema: "friend_peanut",
                table: "diagnostic_bundle_jobs",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_import_batches_accepted_by_user_id",
                schema: "friend_peanut",
                table: "import_batches",
                column: "accepted_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_import_batches_created_by_user_id",
                schema: "friend_peanut",
                table: "import_batches",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_import_errors_batch_id",
                schema: "friend_peanut",
                table: "import_errors",
                column: "batch_id");

            migrationBuilder.CreateIndex(
                name: "ux_import_rows_batch_entity_key",
                schema: "friend_peanut",
                table: "import_mapping_rows",
                columns: new[] { "batch_id", "entity_type", "source_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JournalLine_JournalEntryId",
                schema: "friend_peanut",
                table: "JournalLine",
                column: "JournalEntryId");

            migrationBuilder.CreateIndex(
                name: "IX_network_change_plans_created_by_user_id",
                schema: "friend_peanut",
                table: "network_change_plans",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_network_change_plans_target_asset_id",
                schema: "friend_peanut",
                table: "network_change_plans",
                column: "target_asset_id");

            migrationBuilder.CreateIndex(
                name: "IX_operations_job_steps_job_id",
                schema: "friend_peanut",
                table: "operations_job_steps",
                column: "job_id");

            migrationBuilder.CreateIndex(
                name: "IX_operations_jobs_actor_user_id",
                schema: "friend_peanut",
                table: "operations_jobs",
                column: "actor_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_operations_jobs_plan_id",
                schema: "friend_peanut",
                table: "operations_jobs",
                column: "plan_id");

            migrationBuilder.CreateIndex(
                name: "ix_operations_jobs_state",
                schema: "friend_peanut",
                table: "operations_jobs",
                column: "state");

            migrationBuilder.CreateIndex(
                name: "IX_operations_jobs_target_asset_id",
                schema: "friend_peanut",
                table: "operations_jobs",
                column: "target_asset_id");

            migrationBuilder.CreateIndex(
                name: "ix_outbox_messages_due",
                schema: "friend_peanut",
                table: "outbox_messages",
                columns: new[] { "available_at_utc", "occurred_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ux_permissions_name",
                schema: "friend_peanut",
                table: "permissions",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionCost_ProductionOrderId",
                schema: "friend_peanut",
                table: "ProductionCost",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionInput_ProductionOrderId",
                schema: "friend_peanut",
                table: "ProductionInput",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionLoss_ProductionOrderId",
                schema: "friend_peanut",
                table: "ProductionLoss",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOutput_ProductionOrderId",
                schema: "friend_peanut",
                table: "ProductionOutput",
                column: "ProductionOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_reconciliation_reports_batch_id",
                schema: "friend_peanut",
                table: "reconciliation_reports",
                column: "batch_id");

            migrationBuilder.CreateIndex(
                name: "IX_reconciliation_reports_created_by_user_id",
                schema: "friend_peanut",
                table: "reconciliation_reports",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_refresh_tokens_replaced_by_id",
                schema: "friend_peanut",
                table: "refresh_tokens",
                column: "replaced_by_id");

            migrationBuilder.CreateIndex(
                name: "IX_refresh_tokens_session_id",
                schema: "friend_peanut",
                table: "refresh_tokens",
                column: "session_id");

            migrationBuilder.CreateIndex(
                name: "ix_refresh_tokens_token_family_id",
                schema: "friend_peanut",
                table: "refresh_tokens",
                column: "token_family_id");

            migrationBuilder.CreateIndex(
                name: "ux_refresh_tokens_token_hash",
                schema: "friend_peanut",
                table: "refresh_tokens",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_release_jobs_created_by_user_id",
                schema: "friend_peanut",
                table: "release_jobs",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_release_jobs_manifest_id",
                schema: "friend_peanut",
                table: "release_jobs",
                column: "manifest_id");

            migrationBuilder.CreateIndex(
                name: "ux_resource_grants_role_scope",
                schema: "friend_peanut",
                table: "resource_grants",
                columns: new[] { "role_id", "dimension", "resource_id", "permission_name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_resource_grants_user_scope",
                schema: "friend_peanut",
                table: "resource_grants",
                columns: new[] { "user_id", "dimension", "resource_id", "permission_name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_role_permissions_permission_id",
                schema: "friend_peanut",
                table: "role_permissions",
                column: "permission_id");

            migrationBuilder.CreateIndex(
                name: "IX_role_permissions_PermissionId1",
                schema: "friend_peanut",
                table: "role_permissions",
                column: "PermissionId1");

            migrationBuilder.CreateIndex(
                name: "IX_role_permissions_RoleId1",
                schema: "friend_peanut",
                table: "role_permissions",
                column: "RoleId1");

            migrationBuilder.CreateIndex(
                name: "ux_roles_code",
                schema: "friend_peanut",
                table: "roles",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sessions_device_id",
                schema: "friend_peanut",
                table: "sessions",
                column: "device_id");

            migrationBuilder.CreateIndex(
                name: "ix_sessions_token_family_id",
                schema: "friend_peanut",
                table: "sessions",
                column: "token_family_id");

            migrationBuilder.CreateIndex(
                name: "ix_sessions_user_id",
                schema: "friend_peanut",
                table: "sessions",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ux_sessions_access_token_hash",
                schema: "friend_peanut",
                table: "sessions",
                column: "access_token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_stock_balances_item_id",
                schema: "friend_peanut",
                table: "stock_balances",
                column: "item_id");

            migrationBuilder.CreateIndex(
                name: "IX_stock_balances_item_warehouse_lot",
                schema: "friend_peanut",
                table: "stock_balances",
                columns: new[] { "item_id", "warehouse_id", "lot_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_stock_balances_warehouse_id",
                schema: "friend_peanut",
                table: "stock_balances",
                column: "warehouse_id");

            migrationBuilder.CreateIndex(
                name: "IX_StockDocumentLine_StockDocumentId",
                schema: "friend_peanut",
                table: "StockDocumentLine",
                column: "StockDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_StockDocuments_DocumentNo",
                schema: "friend_peanut",
                table: "StockDocuments",
                column: "DocumentNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockDocuments_WarehouseId_DocumentDate",
                schema: "friend_peanut",
                table: "StockDocuments",
                columns: new[] { "WarehouseId", "DocumentDate" });

            migrationBuilder.CreateIndex(
                name: "ux_telemetry_receipts_device_stream",
                schema: "friend_peanut",
                table: "telemetry_ingest_receipts",
                columns: new[] { "device_id", "stream_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_telemetry_streams_device_stream",
                schema: "friend_peanut",
                table: "telemetry_streams",
                columns: new[] { "device_id", "stream_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_used_operation_nonces_job_id",
                schema: "friend_peanut",
                table: "used_operation_nonces",
                column: "job_id");

            migrationBuilder.CreateIndex(
                name: "ux_used_operation_nonces_nonce_hash",
                schema: "friend_peanut",
                table: "used_operation_nonces",
                column: "nonce_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_user_roles_role_id",
                schema: "friend_peanut",
                table: "user_roles",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "IX_user_roles_RoleId1",
                schema: "friend_peanut",
                table: "user_roles",
                column: "RoleId1");

            migrationBuilder.CreateIndex(
                name: "IX_user_roles_UserId1",
                schema: "friend_peanut",
                table: "user_roles",
                column: "UserId1");

            migrationBuilder.CreateIndex(
                name: "ux_users_normalized_login",
                schema: "friend_peanut",
                table: "users",
                column: "normalized_login",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "agri_stages",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "AgriculturalCosts",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "AgriculturalSeasons",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "AgriSeasons",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "AgriWorkUnits",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "asset_capabilities",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "audit_events",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "AuditEvents",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "AuthSession",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "backup_runs",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "CashBankAccounts",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "client_log_events",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "CostCenters",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "device_certificates",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "device_enrollments",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "device_heartbeats",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "diagnostic_bundle_jobs",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "Expenses",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "HarvestReceipts",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "import_errors",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "import_mapping_rows",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "ItemCategories",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "Items",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "JournalLine",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "Lots",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "operations_job_steps",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "outbox_messages",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "ProductionCost",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "ProductionInput",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "ProductionLoss",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "ProductionOutput",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "PurchaseDocuments",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "reconciliation_reports",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "refresh_tokens",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "release_jobs",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "resource_grants",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "restore_drills",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "role_permissions",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "SalesDocuments",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "stock_balances",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "StockCounts",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "StockDocumentLine",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "telemetry_ingest_receipts",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "telemetry_streams",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "Units",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "used_operation_nonces",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "user_roles",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "Warehouses",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "JournalEntries",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "ProductionOrders",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "import_batches",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "sessions",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "release_manifests",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "permissions",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "StockDocuments",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "operations_jobs",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "AppUser",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "roles",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "devices",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "network_change_plans",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "managed_assets",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "users",
                schema: "friend_peanut");
        }
    }
}
