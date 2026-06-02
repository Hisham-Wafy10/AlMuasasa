using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlMuasasa.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateExistingInvoiceRemainingAmounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1.  ÕœÌÀ «·„ »ﬁÌ »‰«¡ ⁄·Ï «·≈Ã„«·Ì Ê«·„œ›Ê⁄ «·Õ«·Ì
            migrationBuilder.Sql(@"
                UPDATE Invoices 
                SET RemainingAmount = TotalAmount - PaidAmount
                WHERE Status = 3 AND IsActive = 1
            ");

            // 2.  ›⁄Ì· «·‹ Flag ··›Ê« Ì— «·¬Ã·… «·„⁄ „œ… «··Ì ·”Â ⁄·ÌÂ« „œÌÊ‰Ì…
            migrationBuilder.Sql(@"
                UPDATE Invoices 
                SET IsPendingPayment = 1 
                WHERE Status = 3 
                  AND PaymentType = 2 
                  AND RemainingAmount > 0
                  AND IsActive = 1
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // «·‹ Down „ÌÀÊœ · —«Ã⁄ «·»Ì«‰«  ·Ê Õ»Ì   ⁄„· Rollback ··„ÌÃ—Ì‘‰
            migrationBuilder.UpdateData(
                table: "StoreSafe",
                keyColumn: "Id",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 5, 21, 17, 54, 51, 375, DateTimeKind.Utc).AddTicks(9521));
        }
    }
}