using System.ComponentModel.DataAnnotations;

namespace AlMuasasa.Web.Models.Customers
{
    /// <summary>
    /// ViewModel for creating a new customer
    /// </summary>
    public class CreateCustomerViewModel
    {

        public int Id { get; set; }

        [Required(ErrorMessage = "اسم العميل مطلوب")]
        [Display(Name = "اسم العميل")]
        [StringLength(200, ErrorMessage = "اسم العميل يجب ألا يتجاوز 200 حرف")]
        public string Name { get; set; } = null!;

        [Required(ErrorMessage = "رقم الهاتف مطلوب")]
        [Display(Name = "رقم الهاتف")]
        [Phone(ErrorMessage = "رقم الهاتف غير صحيح")]
        public string PhoneNumber { get; set; } = null!;

        [EmailAddress(ErrorMessage = "البريد الإلكتروني غير صحيح")]
        [Display(Name = "البريد الإلكتروني")]
        public string? Email { get; set; }

        [Display(Name = "العنوان")]
        [StringLength(500, ErrorMessage = "العنوان يجب ألا يتجاوز 500 حرف")]
        public string? Address { get; set; }

        [Display(Name = "ملاحظات")]
        [StringLength(1000, ErrorMessage = "الملاحظات يجب ألا تتجاوز 1000 حرف")]
        public string? Notes { get; set; }
        [Display(Name = "الرصيد الافتتاحي")]
    [Range(0, double.MaxValue, ErrorMessage = "الرصيد يجب أن يكون 0 أو أكثر")]
    public decimal OpeningDebt { get; set; } = 0; // القيمة الافتراضية صفر
    }
}
