using AlMuasasa.Domain.Common;
using AlMuasasa.Domain.Entities;
using AlMuasasa.Domain.Interfaces;

namespace AlMuasasa.Application.Features.Payments
{
    public class PaymentService : IPaymentService
    {
        private readonly IUnitOfWork _uow;

        public PaymentService(IUnitOfWork uow)
        {
            _uow = uow;
        }

        public async Task<int> CreateAsync(int invoiceId, int customerId, decimal amount, DateTime paymentDate, string paymentMethod, int? referenceNumber, string? notes, CancellationToken cancellationToken = default)
        {
            var invoice = await _uow.Invoices.GetByIdAsync(invoiceId, cancellationToken);
            if (invoice == null)
                throw new InvalidOperationException("الفاتورة غير موجودة");

            if (invoice.Status == InvoiceStatus.Cancelled)
                throw new InvalidOperationException("لا يمكن الدفع لفاتورة ملغاة");

            var remainingAmount = invoice.RemainingAmount;
            if (amount > remainingAmount)
                throw new InvalidOperationException($"المبلغ المدخل ({amount}) أكبر من المبلغ المتبقي ({remainingAmount})");

            if (Math.Abs(remainingAmount - amount) < 1m)
            {
                amount = remainingAmount;
            }

            var safe = await _uow.StoreSafes.FirstOrDefaultAsync(s => s.IsActive, cancellationToken);
            if (safe == null)
                throw new InvalidOperationException("لا توجد خزنة نشطة");

            Payment payment;

            if (invoice.Type == InvoiceType.Sales)
            {
                var customer = await _uow.Customers.GetByIdAsync(customerId, cancellationToken);
                if (customer == null)
                    throw new InvalidOperationException("العميل غير موجود");

                // Replace safe.Deposit(amount)
                safe.CurrentBalance += amount;
                _uow.StoreSafes.Update(safe);

                // Replace customer.ProcessPayment(amount)
                customer.CurrentDebt -= amount;
                _uow.Customers.Update(customer);

                payment = new Payment
                {
                    InvoiceId = invoiceId,
                    CustomerId = customerId,
                    Amount = amount,
                    PaymentDate = paymentDate,
                    PaymentMethod = paymentMethod,
                    ReferenceNumber = referenceNumber,
                    Notes = notes,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
            }
            else if (invoice.Type == InvoiceType.Purchase)
            {
                if (invoice.SupplierId == null)
                    throw new InvalidOperationException("فاتورة المشتريات لا تحتوي على مورد");

                var supplier = await _uow.Suppliers.GetByIdAsync(invoice.SupplierId.Value, cancellationToken);
                if (supplier == null)
                    throw new InvalidOperationException("المورد غير موجود");

                // Replace safe.Withdraw(amount)
                safe.CurrentBalance -= amount;
                _uow.StoreSafes.Update(safe);

                // Replace supplier.ProcessPayment(amount)
                supplier.CurrentBalance -= amount; // Note: Supplier.CurrentBalance is amount we owe them? Actually in Supplier we have CurrentBalance as amount we owe them? Let's check: In Supplier, CurrentBalance is the balance (positive means we owe them? Actually earlier we had ProcessPayment subtract from CurrentBalance meaning we reduce what we owe them. So if we pay them, we decrease what we owe them. So paying supplier reduces our liability => CurrentBalance decreases. That matches supplier.ProcessPayment which subtracts amount. So we do same: supplier.CurrentBalance -= amount;
                _uow.Suppliers.Update(supplier);

                payment = new Payment
                {
                    InvoiceId = invoiceId,
                    SupplierId = invoice.SupplierId.Value,
                    Amount = amount,
                    PaymentDate = paymentDate,
                    PaymentMethod = paymentMethod,
                    ReferenceNumber = referenceNumber,
                    Notes = notes,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
            }
            else
            {
                throw new InvalidOperationException("نوع الفاتورة غير مدعوم في عملية السداد");
            }

            // Replace invoice.RecordPayment(amount)
            invoice.PaidAmount += amount;
            invoice.RemainingAmount = invoice.TotalAmount - invoice.PaidAmount;
            if (invoice.RemainingAmount < 1m)
            {
                invoice.RemainingAmount = 0;
            }
            invoice.IsPendingPayment = invoice.PaymentType == PaymentType.Credit && invoice.RemainingAmount > 0;
            invoice.UpdatedAt = DateTime.UtcNow;
            _uow.Invoices.Update(invoice);

            _uow.Payments.Add(payment);
            await _uow.SaveChangesAsync(cancellationToken);

            return payment.Id;
        }
    }
}