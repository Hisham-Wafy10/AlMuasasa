using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlMuasasa.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateEmployeeTypefromFirst : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            //migrationBuilder.UpdateData(
            //    table: "StoreSafe",
            //    keyColumn: "Id",
            //    keyValue: 1,
            //    columns: new[] { "CreatedAt", "UpdatedAt" },
            //    values: new object[] { new DateTime(2026, 6, 17, 22, 44, 5, 134, DateTimeKind.Utc).AddTicks(6330), new DateTime(2026, 6, 17, 22, 44, 5, 134, DateTimeKind.Utc).AddTicks(6339) });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            //migrationBuilder.UpdateData(
            //    table: "StoreSafe",
            //    keyColumn: "Id",
            //    keyValue: 1,
            //    columns: new[] { "CreatedAt", "UpdatedAt" },
            //    values: new object[] { new DateTime(2026, 6, 17, 22, 28, 32, 958, DateTimeKind.Utc).AddTicks(3152), new DateTime(2026, 6, 17, 22, 28, 32, 958, DateTimeKind.Utc).AddTicks(3161) });
        }
    }
}
