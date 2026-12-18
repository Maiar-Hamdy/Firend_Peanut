using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FriendPeanut.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Yara43Tasks_Final_20261218_042937 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StockDocumentLine_StockDocuments_StockDocumentId",
                schema: "friend_peanut",
                table: "StockDocumentLine");

            migrationBuilder.DropPrimaryKey(
                name: "PK_StockDocumentLine",
                schema: "friend_peanut",
                table: "StockDocumentLine");

            migrationBuilder.RenameTable(
                name: "StockDocumentLine",
                schema: "friend_peanut",
                newName: "StockDocumentLines",
                newSchema: "friend_peanut");

            migrationBuilder.RenameIndex(
                name: "IX_StockDocumentLine_StockDocumentId",
                schema: "friend_peanut",
                table: "StockDocumentLines",
                newName: "IX_StockDocumentLines_StockDocumentId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_StockDocumentLines",
                schema: "friend_peanut",
                table: "StockDocumentLines",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "Factories",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "text", nullable: false),
                    NameAr = table.Column<string>(type: "text", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Factories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "idempotency_records",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Endpoint = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ResponsePayload = table.Column<string>(type: "text", nullable: false),
                    HttpStatusCode = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_idempotency_records", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RunDefinitions",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RunCode = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    FactoryType = table.Column<string>(type: "text", nullable: false),
                    InputItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    OutputItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    WasteItemId = table.Column<Guid>(type: "uuid", nullable: true),
                    StandardYieldPercentage = table.Column<decimal>(type: "numeric", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RunDefinitions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StockLedgerEntries",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StockDocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    LotNumber = table.Column<string>(type: "text", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric", nullable: false),
                    BalanceAfter = table.Column<decimal>(type: "numeric", nullable: false),
                    UnitCost = table.Column<decimal>(type: "numeric", nullable: false),
                    TransactionType = table.Column<string>(type: "text", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReversesEntryId = table.Column<Guid>(type: "uuid", nullable: true),
                    ItemCodeSnapshot = table.Column<string>(type: "text", nullable: false),
                    WarehouseCodeSnapshot = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StockLedgerEntries", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_idempotency_records_ExpiresAtUtc",
                schema: "friend_peanut",
                table: "idempotency_records",
                column: "ExpiresAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_idempotency_records_IdempotencyKey",
                schema: "friend_peanut",
                table: "idempotency_records",
                column: "IdempotencyKey",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_StockDocumentLines_StockDocuments_StockDocumentId",
                schema: "friend_peanut",
                table: "StockDocumentLines",
                column: "StockDocumentId",
                principalSchema: "friend_peanut",
                principalTable: "StockDocuments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StockDocumentLines_StockDocuments_StockDocumentId",
                schema: "friend_peanut",
                table: "StockDocumentLines");

            migrationBuilder.DropTable(
                name: "Factories",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "idempotency_records",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "RunDefinitions",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "StockLedgerEntries",
                schema: "friend_peanut");

            migrationBuilder.DropPrimaryKey(
                name: "PK_StockDocumentLines",
                schema: "friend_peanut",
                table: "StockDocumentLines");

            migrationBuilder.RenameTable(
                name: "StockDocumentLines",
                schema: "friend_peanut",
                newName: "StockDocumentLine",
                newSchema: "friend_peanut");

            migrationBuilder.RenameIndex(
                name: "IX_StockDocumentLines_StockDocumentId",
                schema: "friend_peanut",
                table: "StockDocumentLine",
                newName: "IX_StockDocumentLine_StockDocumentId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_StockDocumentLine",
                schema: "friend_peanut",
                table: "StockDocumentLine",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_StockDocumentLine_StockDocuments_StockDocumentId",
                schema: "friend_peanut",
                table: "StockDocumentLine",
                column: "StockDocumentId",
                principalSchema: "friend_peanut",
                principalTable: "StockDocuments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
