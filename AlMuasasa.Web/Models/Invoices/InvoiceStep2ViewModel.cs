using System;
using System.ComponentModel.DataAnnotations;

namespace AlMuasasa.Web.ViewModels.Invoices
{
    public class InvoiceStep2ViewModel
    {
        // 🔹 بيانات العميل (مطلوبة)
        [Required(ErrorMessage = "اسم العميل مطلوب")]
        [StringLength(100)]
        [Display(Name = "اسم العميل")]
        public string CustomerName { get; set; } = null!;

        [Phone(ErrorMessage = "رقم الهاتف غير صالح")]
        [StringLength(20)]
        [Display(Name = "هاتف العميل")]
        public string? CustomerPhone { get; set; }

        [StringLength(100)]
        [Display(Name = "اسم الشركة")]
        public string? CompanyName { get; set; }

        [Phone]
        [StringLength(20)]
        [Display(Name = "هاتف الشركة")]
        public string? CompanyPhone { get; set; }

        // 🔹 بيانات الفاتورة
        [Required(ErrorMessage = "تاريخ الفاتورة مطلوب")]
        [DataType(DataType.Date)]
        [Display(Name = "تاريخ الفاتورة")]
        public DateTime InvoiceDate { get; set; } = DateTime.UtcNow;

        [DataType(DataType.Date)]
        [Display(Name = "تاريخ الاستحقاق")]
        public DateTime? DueDate { get; set; }

        [Required(ErrorMessage = "نوع الدفع مطلوب")]
        [Display(Name = "نوع الدفع")]
        public string PaymentType { get; set; } = "فوري"; // فوري / مؤجل

        // 🔹 إضافات
        [StringLength(500)]
        [Display(Name = "ملاحظات")]
        [DataType(DataType.MultilineText)]
        public string? Notes { get; set; }

        // 🔹 بيانات من الخطوة 1 (مخفية)
        [ScaffoldColumn(false)]
        public string? ItemsJson { get; set; }  // JSON string of items

        [ScaffoldColumn(false)]
        public decimal SubTotal { get; set; }

        [ScaffoldColumn(false)]
        public decimal TaxAmount { get; set; }

        [ScaffoldColumn(false)]
        public decimal DiscountAmount { get; set; }

        [ScaffoldColumn(false)]
        [DataType(DataType.Currency)]
        public decimal GrandTotal => SubTotal + TaxAmount - DiscountAmount;
    }
}