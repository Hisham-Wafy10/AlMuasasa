using System;
using System.Threading;
using System.Threading.Tasks;

namespace AlMuasasa.Application.Features.Payments
{
    public interface IPaymentService
    {
        Task<int> CreateAsync(int invoiceId, int customerId, decimal amount, DateTime paymentDate, string paymentMethod, int? referenceNumber, string? notes, CancellationToken cancellationToken = default);
    }
}
