using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FriendPeanut.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnrichProductionOrderWithWarehouseAndLot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "LotId",
                schema: "friend_peanut",
                table: "ProductionOutput",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WarehouseId",
                schema: "friend_peanut",
                table: "ProductionOutput",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "LotId",
                schema: "friend_peanut",
                table: "ProductionInput",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WarehouseId",
                schema: "friend_peanut",
                table: "ProductionInput",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LotId",
                schema: "friend_peanut",
                table: "ProductionOutput");

            migrationBuilder.DropColumn(
                name: "WarehouseId",
                schema: "friend_peanut",
                table: "ProductionOutput");

            migrationBuilder.DropColumn(
                name: "LotId",
                schema: "friend_peanut",
                table: "ProductionInput");

            migrationBuilder.DropColumn(
                name: "WarehouseId",
                schema: "friend_peanut",
                table: "ProductionInput");
        }
    }
}
