
namespace AlMuasasa.Application.Features.Invoices
{

    public interface IInvoiceFinalizeService
    {
        Task<bool> FinalizeAsync(FinalizeInvoiceDto request, CancellationToken cancellationToken = default);
    }

    public class FinalizeInvoiceDto
    {
        public int InvoiceId { get; set; }
        public decimal PaidAmount { get; set; }
    }
}
