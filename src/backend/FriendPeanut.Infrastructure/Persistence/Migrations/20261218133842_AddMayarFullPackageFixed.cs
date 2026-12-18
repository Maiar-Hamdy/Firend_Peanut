using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FriendPeanut.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMayarFullPackageFixed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_JournalLine_JournalEntries_JournalEntryId",
                schema: "friend_peanut",
                table: "JournalLine");

            migrationBuilder.DropPrimaryKey(
                name: "PK_JournalLine",
                schema: "friend_peanut",
                table: "JournalLine");

            migrationBuilder.DropPrimaryKey(
                name: "PK_JournalEntries",
                schema: "friend_peanut",
                table: "JournalEntries");

            migrationBuilder.DropColumn(
                name: "CostCenterId",
                schema: "friend_peanut",
                table: "JournalLine");

            migrationBuilder.DropColumn(
                name: "LineNo",
                schema: "friend_peanut",
                table: "JournalLine");

            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                schema: "friend_peanut",
                table: "JournalEntries");

            migrationBuilder.DropColumn(
                name: "ApprovedBy",
                schema: "friend_peanut",
                table: "JournalEntries");

            migrationBuilder.DropColumn(
                name: "DocumentDate",
                schema: "friend_peanut",
                table: "JournalEntries");

            migrationBuilder.DropColumn(
                name: "DocumentNo",
                schema: "friend_peanut",
                table: "JournalEntries");

            migrationBuilder.DropColumn(
                name: "DocumentType",
                schema: "friend_peanut",
                table: "JournalEntries");

            migrationBuilder.DropColumn(
                name: "PostedAt",
                schema: "friend_peanut",
                table: "JournalEntries");

            migrationBuilder.DropColumn(
                name: "PostedBy",
                schema: "friend_peanut",
                table: "JournalEntries");

            migrationBuilder.DropColumn(
                name: "Reason",
                schema: "friend_peanut",
                table: "JournalEntries");

            migrationBuilder.RenameTable(
                name: "JournalLine",
                schema: "friend_peanut",
                newName: "finance_journal_lines",
                newSchema: "friend_peanut");

            migrationBuilder.RenameTable(
                name: "JournalEntries",
                schema: "friend_peanut",
                newName: "finance_journal_entries",
                newSchema: "friend_peanut");

            migrationBuilder.RenameIndex(
                name: "IX_JournalLine_JournalEntryId",
                schema: "friend_peanut",
                table: "finance_journal_lines",
                newName: "IX_finance_journal_lines_JournalEntryId");

            migrationBuilder.RenameColumn(
                name: "SourceDocumentId",
                schema: "friend_peanut",
                table: "finance_journal_entries",
                newName: "ReversesJournalId");

            migrationBuilder.RenameColumn(
                name: "CreatedBy",
                schema: "friend_peanut",
                table: "finance_journal_entries",
                newName: "AccountingPeriodId");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                schema: "friend_peanut",
                table: "finance_journal_entries",
                newName: "TransactionDateUtc");

            migrationBuilder.AlterColumn<decimal>(
                name: "Debit",
                schema: "friend_peanut",
                table: "finance_journal_lines",
                type: "numeric(18,4)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric");

            migrationBuilder.AlterColumn<decimal>(
                name: "Credit",
                schema: "friend_peanut",
                table: "finance_journal_lines",
                type: "numeric(18,4)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric");

            migrationBuilder.AddColumn<string>(
                name: "Narration",
                schema: "friend_peanut",
                table: "finance_journal_lines",
                type: "text",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                schema: "friend_peanut",
                table: "finance_journal_entries",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "friend_peanut",
                table: "finance_journal_entries",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<string>(
                name: "IdempotencyKey",
                schema: "friend_peanut",
                table: "finance_journal_entries",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenceNumber",
                schema: "friend_peanut",
                table: "finance_journal_entries",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddPrimaryKey(
                name: "PK_finance_journal_lines",
                schema: "friend_peanut",
                table: "finance_journal_lines",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_finance_journal_entries",
                schema: "friend_peanut",
                table: "finance_journal_entries",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "ai_conversations",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ai_conversations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "finance_accounting_templates",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplateCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SourceOperationType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsApproved = table.Column<bool>(type: "boolean", nullable: false),
                    ApprovedBy = table.Column<string>(type: "text", nullable: true),
                    ApprovedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_finance_accounting_templates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "finance_accounts",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    NameAr = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    IsPostingAllowed = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    ParentAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_finance_accounts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "finance_asset_registers",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssetTag = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    AcquisitionCost = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    AcquisitionDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_finance_asset_registers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "finance_cash_documents",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentNumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CashAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    CounterpartyAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    PartyId = table.Column<Guid>(type: "uuid", nullable: true),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    TransactionDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AccountingPeriodId = table.Column<Guid>(type: "uuid", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_finance_cash_documents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "finance_opening_balances",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BatchId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    DebitBalance = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    CreditBalance = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    SourceEvidenceReference = table.Column<string>(type: "text", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_finance_opening_balances", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "finance_partner_capital_movements",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PartyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    MovementType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    MovementDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EvidenceReference = table.Column<string>(type: "text", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_finance_partner_capital_movements", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "report_export_jobs",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReportType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    FileUrl = table.Column<string>(type: "text", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_report_export_jobs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "trade_documents",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentNumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    PartyId = table.Column<Guid>(type: "uuid", nullable: false),
                    WarehouseId = table.Column<Guid>(type: "uuid", nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    DocumentDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    AllocatedAmount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_trade_documents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "trade_settlements",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TradeDocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    CashDocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    AllocatedAmount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    SettledAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_trade_settlements", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ai_messages",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AiConversationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Role = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Content = table.Column<string>(type: "text", nullable: false),
                    SentAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ToolSourceReference = table.Column<string>(type: "text", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ai_messages", x => new { x.AiConversationId, x.Id });
                    table.ForeignKey(
                        name: "FK_ai_messages_ai_conversations_AiConversationId",
                        column: x => x.AiConversationId,
                        principalSchema: "friend_peanut",
                        principalTable: "ai_conversations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "finance_accounting_template_lines",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TemplateId = table.Column<Guid>(type: "uuid", nullable: false),
                    LineKey = table.Column<string>(type: "text", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    DebitOrCredit = table.Column<string>(type: "text", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_finance_accounting_template_lines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_finance_accounting_template_lines_finance_accounting_templa~",
                        column: x => x.TemplateId,
                        principalSchema: "friend_peanut",
                        principalTable: "finance_accounting_templates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "trade_document_lines",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TradeDocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    LineTotal = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_trade_document_lines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_trade_document_lines_trade_documents_TradeDocumentId",
                        column: x => x.TradeDocumentId,
                        principalSchema: "friend_peanut",
                        principalTable: "trade_documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_finance_journal_entries_IdempotencyKey",
                schema: "friend_peanut",
                table: "finance_journal_entries",
                column: "IdempotencyKey",
                unique: true,
                filter: "\"IdempotencyKey\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ai_conversations_OwnerUserId",
                schema: "friend_peanut",
                table: "ai_conversations",
                column: "OwnerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_finance_accounting_template_lines_TemplateId",
                schema: "friend_peanut",
                table: "finance_accounting_template_lines",
                column: "TemplateId");

            migrationBuilder.CreateIndex(
                name: "IX_finance_accounting_templates_TemplateCode_Version",
                schema: "friend_peanut",
                table: "finance_accounting_templates",
                columns: new[] { "TemplateCode", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_finance_accounts_Code",
                schema: "friend_peanut",
                table: "finance_accounts",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_finance_asset_registers_AssetTag",
                schema: "friend_peanut",
                table: "finance_asset_registers",
                column: "AssetTag",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_finance_cash_documents_DocumentNumber",
                schema: "friend_peanut",
                table: "finance_cash_documents",
                column: "DocumentNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_finance_cash_documents_IdempotencyKey",
                schema: "friend_peanut",
                table: "finance_cash_documents",
                column: "IdempotencyKey",
                unique: true,
                filter: "\"IdempotencyKey\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_report_export_jobs_OwnerUserId",
                schema: "friend_peanut",
                table: "report_export_jobs",
                column: "OwnerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_trade_document_lines_TradeDocumentId",
                schema: "friend_peanut",
                table: "trade_document_lines",
                column: "TradeDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_trade_documents_DocumentNumber",
                schema: "friend_peanut",
                table: "trade_documents",
                column: "DocumentNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_trade_settlements_TradeDocumentId_CashDocumentId",
                schema: "friend_peanut",
                table: "trade_settlements",
                columns: new[] { "TradeDocumentId", "CashDocumentId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_finance_journal_lines_finance_journal_entries_JournalEntryId",
                schema: "friend_peanut",
                table: "finance_journal_lines",
                column: "JournalEntryId",
                principalSchema: "friend_peanut",
                principalTable: "finance_journal_entries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_finance_journal_lines_finance_journal_entries_JournalEntryId",
                schema: "friend_peanut",
                table: "finance_journal_lines");

            migrationBuilder.DropTable(
                name: "ai_messages",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "finance_accounting_template_lines",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "finance_accounts",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "finance_asset_registers",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "finance_cash_documents",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "finance_opening_balances",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "finance_partner_capital_movements",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "report_export_jobs",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "trade_document_lines",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "trade_settlements",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "ai_conversations",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "finance_accounting_templates",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "trade_documents",
                schema: "friend_peanut");

            migrationBuilder.DropPrimaryKey(
                name: "PK_finance_journal_lines",
                schema: "friend_peanut",
                table: "finance_journal_lines");

            migrationBuilder.DropPrimaryKey(
                name: "PK_finance_journal_entries",
                schema: "friend_peanut",
                table: "finance_journal_entries");

            migrationBuilder.DropIndex(
                name: "IX_finance_journal_entries_IdempotencyKey",
                schema: "friend_peanut",
                table: "finance_journal_entries");

            migrationBuilder.DropColumn(
                name: "Narration",
                schema: "friend_peanut",
                table: "finance_journal_lines");

            migrationBuilder.DropColumn(
                name: "IdempotencyKey",
                schema: "friend_peanut",
                table: "finance_journal_entries");

            migrationBuilder.DropColumn(
                name: "ReferenceNumber",
                schema: "friend_peanut",
                table: "finance_journal_entries");

            migrationBuilder.RenameTable(
                name: "finance_journal_lines",
                schema: "friend_peanut",
                newName: "JournalLine",
                newSchema: "friend_peanut");

            migrationBuilder.RenameTable(
                name: "finance_journal_entries",
                schema: "friend_peanut",
                newName: "JournalEntries",
                newSchema: "friend_peanut");

            migrationBuilder.RenameIndex(
                name: "IX_finance_journal_lines_JournalEntryId",
                schema: "friend_peanut",
                table: "JournalLine",
                newName: "IX_JournalLine_JournalEntryId");

            migrationBuilder.RenameColumn(
                name: "TransactionDateUtc",
                schema: "friend_peanut",
                table: "JournalEntries",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "ReversesJournalId",
                schema: "friend_peanut",
                table: "JournalEntries",
                newName: "SourceDocumentId");

            migrationBuilder.RenameColumn(
                name: "AccountingPeriodId",
                schema: "friend_peanut",
                table: "JournalEntries",
                newName: "CreatedBy");

            migrationBuilder.AlterColumn<decimal>(
                name: "Debit",
                schema: "friend_peanut",
                table: "JournalLine",
                type: "numeric",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)");

            migrationBuilder.AlterColumn<decimal>(
                name: "Credit",
                schema: "friend_peanut",
                table: "JournalLine",
                type: "numeric",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)");

            migrationBuilder.AddColumn<Guid>(
                name: "CostCenterId",
                schema: "friend_peanut",
                table: "JournalLine",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LineNo",
                schema: "friend_peanut",
                table: "JournalLine",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<int>(
                name: "Status",
                schema: "friend_peanut",
                table: "JournalEntries",
                type: "integer",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                schema: "friend_peanut",
                table: "JournalEntries",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(1000)",
                oldMaxLength: 1000);

            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedAt",
                schema: "friend_peanut",
                table: "JournalEntries",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ApprovedBy",
                schema: "friend_peanut",
                table: "JournalEntries",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "DocumentDate",
                schema: "friend_peanut",
                table: "JournalEntries",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<string>(
                name: "DocumentNo",
                schema: "friend_peanut",
                table: "JournalEntries",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "DocumentType",
                schema: "friend_peanut",
                table: "JournalEntries",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "PostedAt",
                schema: "friend_peanut",
                table: "JournalEntries",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PostedBy",
                schema: "friend_peanut",
                table: "JournalEntries",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Reason",
                schema: "friend_peanut",
                table: "JournalEntries",
                type: "text",
                nullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_JournalLine",
                schema: "friend_peanut",
                table: "JournalLine",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_JournalEntries",
                schema: "friend_peanut",
                table: "JournalEntries",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_JournalLine_JournalEntries_JournalEntryId",
                schema: "friend_peanut",
                table: "JournalLine",
                column: "JournalEntryId",
                principalSchema: "friend_peanut",
                principalTable: "JournalEntries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
