using AlMuasasa.Application.Features.Invoices.DTOs;
using AlMuasasa.Domain.Common;


namespace AlMuasasa.Application.Features.Invoices.SalesInvoice.CreateSalesInvoice
{

    public interface ISalesInvoiceService
    {
        Task<int> CreateAsync(CreateSalesInvoiceDto request, CancellationToken cancellationToken = default);
        Task UpdateAsync(int invoiceId, CreateSalesInvoiceDto request, CancellationToken cancellationToken = default);
    }
    public class CreateSalesInvoiceDto
    {
        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
        public InvoiceStatus Status { get; set; }
        public PaymentType PaymentType { get; set; }
        public decimal PaidAmount { get; set; }
        
        public List<InvoiceItemDto> Items { get; set; } = new();
    }

    
}
