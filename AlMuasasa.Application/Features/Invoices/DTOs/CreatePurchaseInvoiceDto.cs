using AlMuasasa.Application.Features.Invoices.SalesInvoice.CreateSalesInvoice;
using AlMuasasa.Domain.Common;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace AlMuasasa.Application.Features.Invoices.DTOs
{
    public class CreatePurchaseInvoiceDto
    {
        [JsonPropertyName("supplierName")]
        public string? SupplierName { get; set; }
        [JsonPropertyName("supplierPhone")]
        public string? SupplierPhone { get; set; }
        public InvoiceStatus Status { get; set; }
        public PaymentType PaymentType { get; set; }
        public InvoiceType Type { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal TotalAmount { get; set; }
        public List<InvoiceItemDto> Items { get; set; } = new();
    }
}
