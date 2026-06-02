using AlMuasasa.Web.Models.Invoices;
using System;
using System.Collections.Generic;

namespace AlMuasasa.Application.Features.Invoices.DTOs
{
    public class InvoiceDetailsViewModel
    {
        public int Id { get; set; }
        public DateTime InvoiceDate { get; set; }
        public DateTime? DueDate { get; set; }
        public string InvoiceType { get; set; } = string.Empty;
        public string PaymentType { get; set; } = string.Empty;
        public decimal TaxAmount { get; set; }
        public decimal DiscountAmount { get; set; }
        public string? Notes { get; set; }

        public string CustomerName { get; set; } = string.Empty;
        public string? CustomerPhone { get; set; }
        public string? CustomerAddress { get; set; }
        public string? EmployeeName { get; set; }

        public decimal SubTotal { get; set; }
        public decimal GrandTotal { get; set; }

        public List<InvoiceItemViewModel> Items { get; set; } = new();

        // 🔹 معلومات المتجر للطباعة
        public string StoreName { get; set; } = string.Empty;
        public string StorePhone { get; set; } = string.Empty;
        public string PrintDate { get; set; } = string.Empty;
    }
}

