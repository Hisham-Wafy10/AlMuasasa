using AlMuasasa.Domain.Common;

namespace AlMuasasa.Application.Features.Invoices.DTOs
{
    public class InvoicePreviewDto
    {
        public int Id { get; set; }
        public int? ParentInvoiceId { get; set; }

        public DateTime InvoiceDate { get; set; }
        public DateTime? DueDate { get; set; }
        public InvoiceStatus Status { get; set; }
        public InvoiceType Type { get; set; }
        public PaymentType PaymentType { get; set; }
        public string? Notes { get; set; }

        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
        public string? SupplierName { get; set; }
        public string? SupplierPhone { get; set; }

        public decimal SubTotal { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal RemainingAmount => TotalAmount - PaidAmount;

        public string StoreName { get; set; } = string.Empty;
        public string StorePhone { get; set; } = string.Empty;
        public string StoreAddress { get; set; } = string.Empty;
        public string CashierName { get; set; } = string.Empty;
        public string StoreTypeLabel { get; set; } = string.Empty;

        public List<InvoiceItemDto> Items { get; set; } = new();
        public List<PaymentDto> Payments { get; set; } = new();

        public string TypeLabel => Type switch
        {
            InvoiceType.Sales => "فاتورة مبيعات",
            InvoiceType.Purchase => "فاتورة مشتريات",
            InvoiceType.Return => "فاتورة مرتجع",
            _ => "فاتورة"
        };

        public string PaymentTypeLabel => PaymentType switch
        {
            PaymentType.Cash => "نقدي",
            PaymentType.Credit => "آجل",
            _ => "غير محدد"
        };

        public string StatusLabel => Status switch
        {
            InvoiceStatus.Draft => "مسودة",
            InvoiceStatus.Finalized => "نهائية",
            InvoiceStatus.Cancelled => "ملغية",
            _ => "غير معروف"
        };

        public string StatusBadgeColor => Status switch
        {
            InvoiceStatus.Draft => "warning",
            InvoiceStatus.Finalized => "success",
            InvoiceStatus.Cancelled => "danger",
            _ => "secondary"
        };
    }

    public class PaymentDto
    {
        public int Id { get; set; }
        public decimal Amount { get; set; }
        public DateTime PaymentDate { get; set; }
        public string? Notes { get; set; }
    }
}
