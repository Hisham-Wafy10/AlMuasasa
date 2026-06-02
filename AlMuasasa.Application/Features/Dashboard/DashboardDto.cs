using AlMuasasa.Domain.Common;
using System;
using System.Collections.Generic;

namespace AlMuasasa.Application.Features.Dashboard
{
    public class DashboardDto
    {
        public List<PendingCreditInvoiceDto> PendingSalesInvoices { get; set; } = new();
        public List<PendingCreditInvoiceDto> PendingPurchaseInvoices { get; set; } = new();
        public List<LowStockProductDto> LowStockProducts { get; set; } = new();
    }

    public class PendingCreditInvoiceDto
    {
        public int InvoiceId { get; set; }
        public string ContactName { get; set; } = string.Empty;
        public string? ContactPhone { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal RemainingAmount { get; set; }
        public DateTime InvoiceDate { get; set; }
        public InvoiceType InvoiceType { get; set; }
        public PaymentType PaymentType { get; set; }
        public string TypeLabel => InvoiceType switch
        {
            InvoiceType.Sales => "مبيعات",
            InvoiceType.Purchase => "مشتريات",
            InvoiceType.Return => "مرتجع",
            _ => "غير معروف"
        };
    }

    public class LowStockProductDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal CurrentStock { get; set; }
        public decimal MinStockLevel { get; set; }
        public decimal Shortage => MinStockLevel - CurrentStock;
    }
}
