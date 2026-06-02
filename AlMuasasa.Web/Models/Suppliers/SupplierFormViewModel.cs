using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace AlMuasasa.Web.Models.Suppliers
{
    public class SupplierFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "اسم المورد مطلوب")]
        public string Name { get; set; } = string.Empty;

        public string? CompanyName { get; set; }

        public string? PhoneNumber { get; set; }

        [EmailAddress(ErrorMessage = "البريد الإلكتروني غير صالح")]
        public string? Email { get; set; }

        public string? Address { get; set; }

        public string? Notes { get; set; }

        [Display(Name = "الرصيد الافتتاحي")]
        [Range(0, double.MaxValue, ErrorMessage = "الرصيد يجب أن يكون 0 أو أكثر")]
        public decimal OpeningBalance { get; set; } = 0;
    }

    public class ProcessSupplierPaymentViewModel
    {
        public int SupplierId { get; set; }

        [Required(ErrorMessage = "يجب اختيار الفاتورة المراد سدادها")]
        public int InvoiceId { get; set; }

        [Required(ErrorMessage = "المبلغ مطلوب")]
        [Range(0.01, double.MaxValue, ErrorMessage = "المبلغ يجب أن يكون أكبر من صفر")]
        public decimal Amount { get; set; }

        public string? Notes { get; set; }

        // قائمة الفواتير المتاحة للمورد في الـ Dropdown
        public List<SelectListItem>? AvailableInvoices { get; set; }
    }
}
