using AlMuasasa.Web.Models.Invoices;
using System;
using System.Collections.Generic;

namespace AlMuasasa.Web.ViewModels.Invoices
{
    public class InvoicePreviewViewModel
    {
        // 🔹 Header
        public DateTime InvoiceDate { get; set; }
        public DateTime? DueDate { get; set; }
        public string PaymentType { get; set; } = null!;
        public string? Notes { get; set; }

        // 🔹 Customer
        public string CustomerName { get; set; } = null!;
        public string? CustomerPhone { get; set; }
        public string? CompanyName { get; set; }
        public string? CompanyPhone { get; set; }

        // 🔹 Items
        public List<InvoiceItemViewModel> Items { get; set; } = new();

        // 🔹 Totals
        public decimal SubTotal { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal GrandTotal { get; set; }

        // 🔹 Meta
        public string StoreName { get; set; } = "معرض الإخوة للأدوات الصحية";
        public string StorePhone { get; set; } = "01113682186";
        public string PrintDate => DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
    }
}