using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FriendPeanut.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OperationsPlatform : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "measured_duration_seconds",
                table: "restore_drills",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "measured_rpo_minutes",
                table: "restore_drills",
                type: "numeric(18,3)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "import_batches",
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
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_import_batches_users_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "import_errors",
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
                        principalTable: "import_batches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "import_mapping_rows",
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
                        principalTable: "import_batches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "reconciliation_reports",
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
                        principalTable: "import_batches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_reconciliation_reports_users_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_import_batches_accepted_by_user_id",
                table: "import_batches",
                column: "accepted_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_import_batches_created_by_user_id",
                table: "import_batches",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_import_errors_batch_id",
                table: "import_errors",
                column: "batch_id");

            migrationBuilder.CreateIndex(
                name: "ux_import_rows_batch_entity_key",
                table: "import_mapping_rows",
                columns: new[] { "batch_id", "entity_type", "source_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_reconciliation_reports_batch_id",
                table: "reconciliation_reports",
                column: "batch_id");

            migrationBuilder.CreateIndex(
                name: "IX_reconciliation_reports_created_by_user_id",
                table: "reconciliation_reports",
                column: "created_by_user_id");

            // Seed OPS permissions (indices 35-36 continue the IdentityPlatform
            // catalog sequence) and grant them to BusinessAdmin only.
            var businessAdminRoleId = Guid.Parse("b0000000-0000-0000-0000-000000000001");
            var opsImportManageId = Guid.Parse("c0000000-0000-0000-0000-000000000035");
            var opsReconciliationAcceptId = Guid.Parse("c0000000-0000-0000-0000-000000000036");

            migrationBuilder.InsertData(
                table: "permissions",
                columns: new[] { "id", "name" },
                values: new object[,]
                {
                    { opsImportManageId, "ops.import.manage" },
                    { opsReconciliationAcceptId, "ops.reconciliation.accept" },
                });

            migrationBuilder.InsertData(
                table: "role_permissions",
                columns: new[] { "role_id", "permission_id" },
                values: new object[,]
                {
                    { businessAdminRoleId, opsImportManageId },
                    { businessAdminRoleId, opsReconciliationAcceptId },
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "import_errors");

            migrationBuilder.DropTable(
                name: "import_mapping_rows");

            migrationBuilder.DropTable(
                name: "reconciliation_reports");

            migrationBuilder.DropTable(
                name: "import_batches");

            migrationBuilder.DropColumn(
                name: "measured_duration_seconds",
                table: "restore_drills");

            migrationBuilder.DropColumn(
                name: "measured_rpo_minutes",
                table: "restore_drills");
        }
    }
}
