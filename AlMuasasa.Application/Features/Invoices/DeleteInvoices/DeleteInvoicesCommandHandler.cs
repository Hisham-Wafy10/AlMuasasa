using AlMuasasa.Domain.Common;
using AlMuasasa.Domain.Interfaces;

namespace AlMuasasa.Application.Features.Invoices.DeleteInvoices
{
  
    public interface IInvoiceDeleteService
    {
        Task<bool> DeleteAsync(int invoiceId, CancellationToken cancellationToken = default);
    }

    public class InvoiceDeleteService : IInvoiceDeleteService
    {
        private readonly IUnitOfWork _uow;

        public InvoiceDeleteService(IUnitOfWork uow) => _uow = uow;

        public async Task<bool> DeleteAsync(int invoiceId, CancellationToken cancellationToken)
        {
            var invoice = (await _uow.Invoices.FindAsync(x => x.Id == invoiceId, cancellationToken)).FirstOrDefault();

            if (invoice is null)
                throw new InvalidOperationException("الفاتورة غير موجودة.");

            if (invoice.Status != InvoiceStatus.Draft)
                throw new InvalidOperationException("لا يمكن حذف فاتورة نهائية. الحذف مسموح للمسودات فقط.");

            await _uow.BeginTransactionAsync(cancellationToken);
            try
            {
                _uow.Invoices.Update(invoice);

                await _uow.SaveChangesAsync(cancellationToken);
                await _uow.CommitTransactionAsync(cancellationToken);

                return true;
            }
            catch
            {
                await _uow.RollbackTransactionAsync(cancellationToken);
                throw;
            }
        }
    }
}
