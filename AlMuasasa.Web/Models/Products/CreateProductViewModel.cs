using AlMuasasa.Web.Models.Products;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AlMuasasa.Web.ViewModels.Products
{
    public class CreateProductViewModel : IProductViewModel
    {


        public int Id { get; set; }

        [Required(ErrorMessage = "اسم المنتج مطلوب")]
        [StringLength(100, ErrorMessage = "اسم المنتج لا يتجاوز 100 حرف")]
        [Display(Name = "اسم المنتج")]
        public string Name { get; set; } = null!;

        [StringLength(500)]
        [Display(Name = "الوصف")]
        public string? Description { get; set; }


        [Range(0, double.MaxValue, ErrorMessage = "سعر اللستة لا يمكن أن يكون سالب")]
        [Display(Name = "سعر اللستة")]
        [DataType(DataType.Currency)]
        public decimal StandardListPrice { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "خصم الشراء لا يمكن أن يكون سالب")]
        [Display(Name = "خصم الشراء")]
        [DataType(DataType.Currency)]
        public decimal PurchaseDiscountPercent { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "خصم البيع لا يمكن أن يكون سالب")]
        [Display(Name = "خصم البيع")]
        [DataType(DataType.Currency)]
        public decimal SalesDiscountPercent { get; set; }

        [Range(0, double.MaxValue, ErrorMessage = "الكمية لا يمكن أن تكون سالبة")]
        [Display(Name = "الكمية الأولية")]
        public decimal StockQuantity { get; set; }

        [Range(0, double.MaxValue)]
        [Display(Name = "حد التنبيه للمخزون")]
        public decimal MinStockLevel { get; set; } = 10;

        [StringLength(20)]
        [Display(Name = "وحدة القياس")]
        public string? Unit { get; set; }

        [Required(ErrorMessage = "يرجى اختيار تصنيف للمنتج")]
        [Display(Name = "التصنيف")]
        public int CategoryId { get; set; }

        [Display(Name = "مسار التصنيف")]
        public string? CategoryPath { get; set; }  // للعرض فقط

        [Display(Name = "منتج نشط")]
        public bool IsActive { get; set; } = true;

        [ScaffoldColumn(false)]
        public object? CategoryTreeData { get; set; }  // تحمل نتيجة الـ API كـ JSON

        // 🔹 جديد: للعرض فقط - مسار التصنيف المحدد
        [Display(Name = "المسار")]
        public string? DisplayCategoryPath { get; set; }

    }
}