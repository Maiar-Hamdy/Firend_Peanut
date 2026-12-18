using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FriendPeanut.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBalanceEffectAndRateHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "finance_balance_effects",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceDocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceDocumentType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    EffectType = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    EffectiveDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_finance_balance_effects", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "finance_currency_rate_history",
                schema: "friend_peanut",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CurrencyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Rate = table.Column<decimal>(type: "numeric(18,6)", nullable: false),
                    EffectiveFromUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EffectiveToUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    IsApproved = table.Column<bool>(type: "boolean", nullable: false),
                    ApprovedBy = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ApprovedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_finance_currency_rate_history", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_finance_balance_effects_SourceDocumentId",
                schema: "friend_peanut",
                table: "finance_balance_effects",
                column: "SourceDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_finance_currency_rate_history_CurrencyId",
                schema: "friend_peanut",
                table: "finance_currency_rate_history",
                column: "CurrencyId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "finance_balance_effects",
                schema: "friend_peanut");

            migrationBuilder.DropTable(
                name: "finance_currency_rate_history",
                schema: "friend_peanut");
        }
    }
}
