using AlMuasasa.Application.Common.Exceptions;
using AlMuasasa.Application.Features.Customers.DTOs;
using AlMuasasa.Application.Features.Invoices.DTOs;
using AlMuasasa.Domain.Common;
using AlMuasasa.Domain.Entities;
using AlMuasasa.Domain.Interfaces;

namespace AlMuasasa.Application.Features.Customers
{
    public class CustomerService : ICustomerService
    {
        private readonly IUnitOfWork _uow;

        public CustomerService(IUnitOfWork uow)
        {
            _uow = uow;
        }

        public async Task<IEnumerable<CustomerDto>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            var customers = await _uow.Customers.GetAllAsync(cancellationToken);

            return customers.Select(c => new CustomerDto
            {
                Id = c.Id,
                Name = c.Name,
                PhoneNumber = c.PhoneNumber,
                Email = c.Email,
                Address = c.Address,
                Notes = c.Notes,
                IsActive = c.IsActive,
                CurrentDebt = c.CurrentDebt,
                TotalInvoices = c.Invoices?.Count ?? 0,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt
            });
        }

        public async Task<CustomerDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var customer = await _uow.Customers.GetByIdAsync(id, cancellationToken);
            if (customer == null)
                throw new NotFoundException(nameof(Customer), id);

            var invoices = await _uow.Invoices.FindAsync(i => i.CustomerId == id && i.IsActive, cancellationToken);

            return new CustomerDto
            {
                Id = customer.Id,
                Name = customer.Name,
                PhoneNumber = customer.PhoneNumber,
                Email = customer.Email,
                Address = customer.Address,
                Notes = customer.Notes,
                IsActive = customer.IsActive,
                CreatedAt = customer.CreatedAt,
                CurrentDebt = customer.CurrentDebt,
                TotalInvoices = customer.Invoices?.Count ?? 0,
                TotalRevenue = invoices.Sum(i => i.TotalAmount)
            };
        }

        public async Task<int> CreateAsync(string name, string phoneNumber, string? email, string? address, string? notes, decimal openingDebt, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("اسم العميل مطلوب ولا يمكن أن يكون فارغاً.");

            if (string.IsNullOrWhiteSpace(phoneNumber))
                throw new ArgumentException("رقم هاتف العميل مطلوب.");

            var customer = new Customer
            {
                Name = name,
                PhoneNumber = phoneNumber,
                Email = email,
                Address = address,
                Notes = notes,
                CurrentDebt = openingDebt,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _uow.Customers.Add(customer);
            await _uow.SaveChangesAsync(cancellationToken);

            return customer.Id;
        }

        public async Task<int> UpdateAsync(int id, string name, string? email, string? phoneNumber, string? address, string? notes, decimal currentDebt, bool isActive, CancellationToken cancellationToken = default)
        {
            var customer = await _uow.Customers.GetByIdAsync(id, cancellationToken);
            if (customer == null)
                throw new NotFoundException(nameof(Customer), id);

            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("اسم العميل مطلوب ولا يمكن أن يكون فارغاً.");

            customer.Name = name;
            customer.Email = email;
            customer.PhoneNumber = phoneNumber ?? customer.PhoneNumber;
            customer.Address = address;
            customer.Notes = notes;
            customer.CurrentDebt = currentDebt;
            customer.IsActive = isActive;
            customer.UpdatedAt = DateTime.UtcNow;

            _uow.Customers.Update(customer);
            await _uow.SaveChangesAsync(cancellationToken);

            return customer.Id;
        }

        public async Task DeleteAsync(int id, bool permanent, CancellationToken cancellationToken = default)
        {
            var customer = await _uow.Customers.GetByIdAsync(id, cancellationToken);
            if (customer == null)
                throw new NotFoundException(nameof(Customer), id);

            var relatedInvoices = await _uow.Invoices.FindAsync(i => i.CustomerId == id, cancellationToken);
            bool hasRelatedInvoices = relatedInvoices.Any();
            bool hasBalance = customer.CurrentDebt != 0;

            if (permanent)
            {
                if (hasRelatedInvoices || hasBalance)
                {
                    throw new InvalidOperationException("لا يمكن الحذف نهائيا لوجود حركات مالية او ديون مرتبطة بالعميل.");
                }
                _uow.Customers.Delete(customer);
            }
            else
            {
                customer.IsActive = false;
                customer.UpdatedAt = DateTime.UtcNow;
                _uow.Customers.Update(customer);
            }

            await _uow.SaveChangesAsync(cancellationToken);
        }

        public async Task<CustomerAccountStatementDto> GetAccountStatementAsync(int customerId, DateTime? startDate, DateTime? endDate, CancellationToken cancellationToken = default)
        {
            var customer = await _uow.Customers.GetByIdAsync(customerId, cancellationToken);
            if (customer == null)
                throw new NotFoundException(nameof(Customer), customerId);

            var start = startDate ?? DateTime.MinValue;
            var end = endDate ?? DateTime.MaxValue;

            // استدعاء الفواتير والمدفوعات
            var customerInvoices = await _uow.Invoices.FindAsync(
                i => i.CustomerId == customerId && i.Status != InvoiceStatus.Cancelled && i.IsActive,
                cancellationToken);

            var customerPayments = await _uow.Payments.FindAsync(
                p => p.CustomerId == customerId,
                cancellationToken);

            // حساب الرصيد الافتتاحي
            var invBefore = customerInvoices.Where(i => i.CreatedAt < start).Sum(i => i.TotalAmount);
            var payBefore = customerPayments.Where(p => p.PaymentDate < start).Sum(p => p.Amount);
            var openingBalance = invBefore - payBefore;

            var handledPaymentIds = new HashSet<int>();
            var lines = new List<AccountStatementItemDto>();

            var invoicesInRange = customerInvoices.Where(i => i.CreatedAt >= start && i.CreatedAt <= end).OrderBy(i => i.CreatedAt).ToList();
            var paymentsInRange = customerPayments.Where(p => p.PaymentDate >= start && p.PaymentDate <= end).ToList();

            // 1. معالجة الفواتير (بنفس منطق الموردين)
            foreach (var inv in invoicesInRange)
            {
                if (inv.PaymentType == PaymentType.Cash)
                {
                    lines.Add(new AccountStatementItemDto
                    {
                        Date = inv.CreatedAt,
                        Type = "Invoice",
                        Reference = inv.Id,
                        Description = $"فاتورة مبيعات نقدية رقم {inv.Id}",
                        TotalAmount = inv.TotalAmount,     // 👈 إضافة الحقول الناقصة
                        PaidAmount = inv.TotalAmount,      // 👈
                        RemainingAmount = 0,               // 👈
                        Debit = inv.TotalAmount,
                        Credit = inv.TotalAmount,
                        Notes = inv.Notes
                    });

                    var cashPayments = customerPayments.Where(p => p.InvoiceId == inv.Id).Select(p => p.Id);
                    foreach (var pId in cashPayments) handledPaymentIds.Add(pId);
                }
                else
                {
                    var sameDayPayment = customerPayments.FirstOrDefault(p => p.InvoiceId == inv.Id && !handledPaymentIds.Contains(p.Id));

                    if (sameDayPayment != null)
                    {
                        lines.Add(new AccountStatementItemDto
                        {
                            Date = inv.CreatedAt,
                            Type = "Invoice",
                            Reference = inv.Id,
                            Description = $"فاتورة مبيعات آجلة رقم {inv.Id}",
                            TotalAmount = inv.TotalAmount,
                            PaidAmount = sameDayPayment.Amount,
                            RemainingAmount = inv.TotalAmount - sameDayPayment.Amount,
                            Debit = inv.TotalAmount,
                            Credit = sameDayPayment.Amount,
                            Notes = inv.Notes
                        });
                        handledPaymentIds.Add(sameDayPayment.Id);
                    }
                    else
                    {
                        lines.Add(new AccountStatementItemDto
                        {
                            Date = inv.CreatedAt,
                            Type = "Invoice",
                            Reference = inv.Id,
                            Description = $"فاتورة مبيعات آجلة رقم {inv.Id}",
                            TotalAmount = inv.TotalAmount,
                            PaidAmount = 0,
                            RemainingAmount = inv.TotalAmount,
                            Debit = inv.TotalAmount,
                            Credit = 0,
                            Notes = inv.Notes
                        });
                    }
                }
            }

            // 2. معالجة المدفوعات اللاحقة
            foreach (var pay in paymentsInRange)
            {
                if (handledPaymentIds.Contains(pay.Id)) continue;

                lines.Add(new AccountStatementItemDto
                {
                    Date = pay.PaymentDate,
                    Type = "Payment",
                    Reference = pay.InvoiceId,
                    Description = pay.InvoiceId.HasValue ? $"سداد مستحق لفاتورة رقم {pay.InvoiceId.Value}" : "سداد مستحق حساب",
                    TotalAmount = 0,
                    PaidAmount = pay.Amount,
                    RemainingAmount = 0,
                    Debit = 0,
                    Credit = pay.Amount,
                    Notes = pay.Notes
                });
            }

            // 3. ترتيب زمني وحساب الرصيد التراكمي
            lines = lines.OrderBy(l => l.Date)
                         .ThenBy(l => l.Type == "Invoice" ? 0 : 1) // عشان الفاتورة تنزل قبل السداد في نفس اليوم
                         .ToList();

            var runningBalance = openingBalance;
            foreach (var item in lines)
            {
                runningBalance += item.Debit - item.Credit;
                item.RunningBalance = runningBalance;
            }

            return new CustomerAccountStatementDto
            {
                CustomerId = customer.Id,
                CustomerName = customer.Name,
                PhoneNumber = customer.PhoneNumber,
                StartDate = startDate,
                EndDate = endDate,
                OpeningBalance = openingBalance,
                TotalDebit = lines.Sum(l => l.Debit),
                TotalCredit = lines.Sum(l => l.Credit),
                ClosingBalance = runningBalance,
                Items = lines
            };
        }
        public async Task<IEnumerable<InvoiceDto>> GetPendingInvoicesAsync(int customerId, CancellationToken cancellationToken = default)
        {
            var invoices = await _uow.Invoices.FindAsync(
                i => i.CustomerId == customerId && i.IsActive && i.PaymentType == PaymentType.Credit && i.IsPendingPayment,
                cancellationToken);

            return invoices.Select(i => new InvoiceDto
            {
                Id = i.Id,
                RemainingAmount = i.RemainingAmount
            });
        }

        public async Task ProcessCustomerPaymentAsync(int customerId, int invoiceId, decimal amount, string? notes, CancellationToken cancellationToken = default)
        {
            // 1. جلب الفاتورة والتحقق منها
            var invoice = (await _uow.Invoices.FindAsync(i => i.Id == invoiceId && i.CustomerId == customerId && i.IsActive, cancellationToken))
                .FirstOrDefault();

            if (invoice == null)
                throw new KeyNotFoundException("الفاتورة المحددة غير موجودة أو غير تابعة لهذا العميل.");

            if (amount > invoice.RemainingAmount)
                throw new InvalidOperationException($"المبلغ المدخل ({amount}) أكبر من المبلغ المتبقي على الفاتورة ({invoice.RemainingAmount}).");

            // 2. تحديث حسابات الفاتورة
            invoice.PaidAmount += amount;
            invoice.RemainingAmount -= amount;

            if (invoice.RemainingAmount <= 0.01m)
            {
                invoice.RemainingAmount = 0;
                invoice.IsPendingPayment = false;
                invoice.Status = InvoiceStatus.Finalized;
            }
            invoice.UpdatedAt = DateTime.UtcNow;
            _uow.Invoices.Update(invoice);

            // 3. تحديث مديونية العميل الإجمالي (خصم السداد من مديونيته)
            var customer = await _uow.Customers.GetByIdAsync(customerId, cancellationToken);
            if (customer != null)
            {
                customer.CurrentDebt -= amount;
                customer.UpdatedAt = DateTime.UtcNow;
                _uow.Customers.Update(customer);
            }

            // 4. تسجيل حركة السداد باستخدام الـ Factory Method
            var newPayment = Payment.CreateForCustomer(
                invoiceId: invoiceId,
                customerId: customerId,
                amount: amount,
                paymentDate: DateTime.UtcNow,
                paymentMethod: "Cash",
                referenceNumber: invoiceId,
                notes: notes
            );
            _uow.Payments.Add(newPayment);

            // 5. تأثير حركة الخزينة (زيادة رصيد النقدية بالخزنة)
            // نجلب الخزنة الرئيسية (بافتراض إنها الخزنة الأولى أو الوحيدة في المحل)
            var allSafes = await _uow.StoreSafes.GetAllAsync(cancellationToken);
            var mainSafe = allSafes.FirstOrDefault();

            if (mainSafe == null)
            {
                // لو السيستم جديد ومفيش خزنة متسجلة، هنكريت واحدة جديدة ونعمل إيداع
                mainSafe = StoreSafe.Create("خزنة المحل");
                mainSafe.Deposit(amount);
                _uow.StoreSafes.Add(mainSafe);
            }
            else
            {
                // لو الخزنة موجودة، نعمل إيداع للمبلغ ونعمل Update
                mainSafe.Deposit(amount);
                _uow.StoreSafes.Update(mainSafe);
            }

            // 6. حفظ كل التغييرات السابقة في Transaction واحد عبر الـ Unit of Work
            await _uow.SaveChangesAsync(cancellationToken);
        }

    }
}