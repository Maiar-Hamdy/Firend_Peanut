using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FriendPeanut.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SupportPlatform : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "backup_runs",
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
                name: "client_log_events",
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
                        principalTable: "devices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "device_heartbeats",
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
                        principalTable: "devices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "diagnostic_bundle_jobs",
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
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "managed_assets",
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
                name: "release_manifests",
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
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    detail = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true),
                    started_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    completed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_restore_drills", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "telemetry_ingest_receipts",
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
                        principalTable: "devices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "telemetry_streams",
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
                        principalTable: "devices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "asset_capabilities",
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
                        principalTable: "managed_assets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "network_change_plans",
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
                        principalTable: "managed_assets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_network_change_plans_users_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "release_jobs",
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
                        principalTable: "release_manifests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_release_jobs_users_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "operations_jobs",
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
                        principalTable: "managed_assets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_operations_jobs_network_change_plans_plan_id",
                        column: x => x.plan_id,
                        principalTable: "network_change_plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_operations_jobs_users_actor_user_id",
                        column: x => x.actor_user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "operations_job_steps",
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
                        principalTable: "operations_jobs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "used_operation_nonces",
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
                        principalTable: "operations_jobs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ux_asset_capabilities_asset_setting",
                table: "asset_capabilities",
                columns: new[] { "asset_id", "setting_code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_client_log_events_server_received_at_utc",
                table: "client_log_events",
                column: "server_received_at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_client_log_events_trace_id",
                table: "client_log_events",
                column: "trace_id");

            migrationBuilder.CreateIndex(
                name: "ux_client_log_events_device_stream_sequence",
                table: "client_log_events",
                columns: new[] { "device_id", "stream_id", "sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_device_heartbeats_device_seen",
                table: "device_heartbeats",
                columns: new[] { "device_id", "server_received_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_diagnostic_bundle_jobs_created_by_user_id",
                table: "diagnostic_bundle_jobs",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_network_change_plans_created_by_user_id",
                table: "network_change_plans",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_network_change_plans_target_asset_id",
                table: "network_change_plans",
                column: "target_asset_id");

            migrationBuilder.CreateIndex(
                name: "IX_operations_job_steps_job_id",
                table: "operations_job_steps",
                column: "job_id");

            migrationBuilder.CreateIndex(
                name: "IX_operations_jobs_actor_user_id",
                table: "operations_jobs",
                column: "actor_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_operations_jobs_plan_id",
                table: "operations_jobs",
                column: "plan_id");

            migrationBuilder.CreateIndex(
                name: "ix_operations_jobs_state",
                table: "operations_jobs",
                column: "state");

            migrationBuilder.CreateIndex(
                name: "IX_operations_jobs_target_asset_id",
                table: "operations_jobs",
                column: "target_asset_id");

            migrationBuilder.CreateIndex(
                name: "IX_release_jobs_created_by_user_id",
                table: "release_jobs",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_release_jobs_manifest_id",
                table: "release_jobs",
                column: "manifest_id");

            migrationBuilder.CreateIndex(
                name: "ux_telemetry_receipts_device_stream",
                table: "telemetry_ingest_receipts",
                columns: new[] { "device_id", "stream_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_telemetry_streams_device_stream",
                table: "telemetry_streams",
                columns: new[] { "device_id", "stream_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_used_operation_nonces_job_id",
                table: "used_operation_nonces",
                column: "job_id");

            migrationBuilder.CreateIndex(
                name: "ux_used_operation_nonces_nonce_hash",
                table: "used_operation_nonces",
                column: "nonce_hash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "asset_capabilities");

            migrationBuilder.DropTable(
                name: "backup_runs");

            migrationBuilder.DropTable(
                name: "client_log_events");

            migrationBuilder.DropTable(
                name: "device_heartbeats");

            migrationBuilder.DropTable(
                name: "diagnostic_bundle_jobs");

            migrationBuilder.DropTable(
                name: "operations_job_steps");

            migrationBuilder.DropTable(
                name: "release_jobs");

            migrationBuilder.DropTable(
                name: "restore_drills");

            migrationBuilder.DropTable(
                name: "telemetry_ingest_receipts");

            migrationBuilder.DropTable(
                name: "telemetry_streams");

            migrationBuilder.DropTable(
                name: "used_operation_nonces");

            migrationBuilder.DropTable(
                name: "release_manifests");

            migrationBuilder.DropTable(
                name: "operations_jobs");

            migrationBuilder.DropTable(
                name: "network_change_plans");

            migrationBuilder.DropTable(
                name: "managed_assets");
        }
    }
}
