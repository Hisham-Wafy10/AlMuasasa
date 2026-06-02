using System;
using System.ComponentModel.DataAnnotations;

namespace AlMuasasa.Web.Models.Invoices
{
    /// <summary>
    /// ViewModel لعرض بنود الفاتورة في الواجهة (مستخدم في كل من Wizard و Create التقليدي)
    /// </summary>
    public class InvoiceItemViewModel
    {
        public int ProductId { get; set; }

        [Required(ErrorMessage = "الوصف مطلوب")]
        [Display(Name = "الوصف")]
        public string Description { get; set; } = null!;

        [Required(ErrorMessage = "الكمية مطلوبة")]
        [Range(1, 9999, ErrorMessage = "الكمية يجب أن تكون بين 1 و 9999")]
        [Display(Name = "الكمية")]
        public decimal Quantity { get; set; } = 1;

        [Required(ErrorMessage = "سعر الوحدة مطلوب")]
        [Range(0, double.MaxValue, ErrorMessage = "سعر الوحدة لا يمكن أن يكون سالب")]
        [Display(Name = "سعر الوحدة")]
        [DataType(DataType.Currency)]
        public decimal UnitPrice { get; set; }

        [Range(0, 100, ErrorMessage = "الخصم يجب أن يكون بين 0% و 100%")]
        [Display(Name = "خصم %")]
        public decimal Discount { get; set; } = 0;

        // 🔹 Calculated properties (للعرض فقط - لا تُربط في الـ Model Binding)
        [DataType(DataType.Currency)]
        public decimal LineTotal => Quantity * UnitPrice * (1 - Discount / 100);

        // 🔹 للعرض فقط
        public string ProductName { get; set; } = string.Empty;
        public string? CategoryPath { get; set; }

        // 🔹 للتحويل إلى DTO
        public Application.Features.Invoices.DTOs.InvoiceItemDto ToDto()
        {
            return new Application.Features.Invoices.DTOs.InvoiceItemDto
            {
                ProductId = ProductId,
                Description = Description,
                Quantity = Quantity,
                UnitPrice = UnitPrice,
                DiscountAmount = LineTotal * (Discount / 100) // أو احسبها حسب منطقك
            };
        }
    }
}