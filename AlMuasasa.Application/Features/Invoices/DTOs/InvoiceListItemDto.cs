using AlMuasasa.Domain.Common;
using System;

namespace AlMuasasa.Application.Features.Invoices.DTOs
{
    public class InvoiceListItemDto
    {
        public int Id { get; set; }
        public DateTime InvoiceDate { get; set; }
        public DateTime? DueDate { get; set; }
        public decimal TotalAmount { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string? CustomerPhone { get; set; }
        public string PaymentType { get; set; } = string.Empty;
        public decimal GrandTotal { get; set; }
        public InvoiceStatus Status { get; set; }
        public string StatusArabic => Status switch
        {
            InvoiceStatus.Draft => "مسودة",
            InvoiceStatus.Finalized => "نهائية",
            InvoiceStatus.Cancelled => "ملغاة",
            _ => "غير معروف"
        };
        public InvoiceType InvoiceType { get; set; }
        public string TypeArabic => InvoiceType switch
        {
            InvoiceType.Sales => "مبيعات",
            InvoiceType.Purchase => "مشتريات",
            InvoiceType.Return => "مرتجع",
            _ => "غير معروف"
        };
        public int ItemsCount { get; set; }
    }
}