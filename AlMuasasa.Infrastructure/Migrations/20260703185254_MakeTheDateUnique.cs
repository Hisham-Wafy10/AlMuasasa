using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlMuasasa.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MakeTheDateUnique : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AttendanceRecords_EmployeeId",
                table: "AttendanceRecords");

            migrationBuilder.UpdateData(
                table: "StoreSafe",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CreatedAt", "UpdatedAt" },
                values: new object[] { new DateTime(2026, 7, 3, 18, 52, 24, 824, DateTimeKind.Utc).AddTicks(1697), new DateTime(2026, 7, 3, 18, 52, 24, 824, DateTimeKind.Utc).AddTicks(1704) });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecords_EmployeeId_Date",
                table: "AttendanceRecords",
                columns: new[] { "EmployeeId", "Date" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AttendanceRecords_EmployeeId_Date",
                table: "AttendanceRecords");

            migrationBuilder.UpdateData(
                table: "StoreSafe",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CreatedAt", "UpdatedAt" },
                values: new object[] { new DateTime(2026, 6, 17, 22, 44, 5, 134, DateTimeKind.Utc).AddTicks(6330), new DateTime(2026, 6, 17, 22, 44, 5, 134, DateTimeKind.Utc).AddTicks(6339) });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecords_EmployeeId",
                table: "AttendanceRecords",
                column: "EmployeeId");
        }
    }
}
