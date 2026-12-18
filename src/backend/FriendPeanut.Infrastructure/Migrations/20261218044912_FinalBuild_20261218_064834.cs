using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FriendPeanut.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FinalBuild_20261218_064834 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreatedAt",
                schema: "friend_peanut",
                table: "CostCenters");

            migrationBuilder.RenameColumn(
                name: "Description",
                schema: "friend_peanut",
                table: "CostCenters",
                newName: "NameAr");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                schema: "friend_peanut",
                table: "AgriculturalSeasons",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsClosed",
                schema: "friend_peanut",
                table: "AgriculturalSeasons",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsActive",
                schema: "friend_peanut",
                table: "AgriculturalSeasons");

            migrationBuilder.DropColumn(
                name: "IsClosed",
                schema: "friend_peanut",
                table: "AgriculturalSeasons");

            migrationBuilder.RenameColumn(
                name: "NameAr",
                schema: "friend_peanut",
                table: "CostCenters",
                newName: "Description");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                schema: "friend_peanut",
                table: "CostCenters",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));
        }
    }
}
