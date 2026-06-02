using AlMuasasa.Application.Features.Invoices.DTOs;
using AlMuasasa.Domain.Common;

namespace AlMuasasa.Application.Features.Invoices.ReturnInvoice
{
    public class CreateReturnInvoiceDto
    {
        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
        public int? ParentInvoiceId { get; set; }
        public InvoiceStatus Status { get; set; }
        public List<InvoiceItemDto> Items { get; set; } = new();
    }
}
