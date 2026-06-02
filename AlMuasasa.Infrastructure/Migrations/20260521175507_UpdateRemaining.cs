using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlMuasasa.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateRemaining : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "RemainingAmount",
                table: "Invoices",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.UpdateData(
                table: "StoreSafe",
                keyColumn: "Id",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 5, 21, 17, 54, 51, 375, DateTimeKind.Utc).AddTicks(9521));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RemainingAmount",
                table: "Invoices");

            migrationBuilder.UpdateData(
                table: "StoreSafe",
                keyColumn: "Id",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 5, 21, 9, 44, 5, 647, DateTimeKind.Utc).AddTicks(1002));
        }
    }
}
