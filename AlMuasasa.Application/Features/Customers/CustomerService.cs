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
        private const string StatementClearancePaymentMethod = "__STATEMENT_CLEARANCE__";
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

        public async Task<CustomerAccountStatementDto> GetAccountStatementAsync(int customerId, DateTime? startDate, DateTime? endDate, CancellationToken cancellationToken = default, int? clearanceId = null)
        {
            var customer = await _uow.Customers.GetByIdAsync(customerId, cancellationToken);
            if (customer == null)
                throw new NotFoundException(nameof(Customer), customerId);

            // استدعاء الفواتير والمدفوعات
            var customerInvoices = (await _uow.Invoices.FindAsync(
                i => i.CustomerId == customerId && i.Status != InvoiceStatus.Cancelled && i.IsActive,
                cancellationToken)).ToList();

            var customerPayments = (await _uow.Payments.FindAsync(
                p => p.CustomerId == customerId,
                cancellationToken)).ToList();

            var clearances = customerPayments
                .Where(IsStatementClearance)
                .OrderBy(p => p.PaymentDate)
                .ThenBy(p => p.Id)
                .ToList();

            var selectedClearanceIndex = clearanceId.HasValue
                ? clearances.FindIndex(p => p.Id == clearanceId.Value)
                : -1;
            if (clearanceId.HasValue && selectedClearanceIndex < 0)
                throw new NotFoundException("CustomerStatementClearance", clearanceId.Value);

            DateTime? periodStartExclusive;
            DateTime? periodEndInclusive;
            if (clearanceId.HasValue)
            {
                var selectedClearance = clearances[selectedClearanceIndex];
                periodStartExclusive = selectedClearanceIndex > 0
                    ? clearances[selectedClearanceIndex - 1].PaymentDate
                    : null;
                periodEndInclusive = selectedClearance.PaymentDate;
            }
            else
            {
                periodStartExclusive = clearances.LastOrDefault()?.PaymentDate;
                periodEndInclusive = endDate;
            }

            var effectiveStart = startDate ?? periodStartExclusive;
            if (periodStartExclusive.HasValue && (!effectiveStart.HasValue || effectiveStart <= periodStartExclusive))
                effectiveStart = periodStartExclusive;
            var effectiveEnd = periodEndInclusive;

            var handledPaymentIds = new HashSet<int>();
            var allLines = new List<AccountStatementItemDto>();

            // 1. بناء سطور كل الفواتير من أول تعامل (عشان الرصيد الافتتاحي يطلع بنفس المنطق)
            foreach (var inv in customerInvoices.OrderBy(i => i.CreatedAt))
            {
                if (inv.Type == InvoiceType.Return)
                {
                    // المرتجع المسودة لا يؤثر على الحسابات
                    if (inv.Status != InvoiceStatus.Finalized)
                        continue;

                    var parentInvoice = customerInvoices.FirstOrDefault(parent => parent.Id == inv.ParentInvoiceId);
                    var isCreditReturn = parentInvoice?.PaymentType == PaymentType.Credit;

                    // أي Payment متسجل على فاتورة المرتجع هو تسوية داخلية، مش سداد جديد
                    var returnPayments = customerPayments.Where(p => p.InvoiceId == inv.Id).ToList();
                    foreach (var rp in returnPayments) handledPaymentIds.Add(rp.Id);

                    decimal paidAmount;
                    decimal remainingAmount;

                    if (!isCreditReturn)
                    {
                        // فاتورة نقدية: المرتجع بينقص الإجمالي والمدفوع بنفس القيمة، والمتبقي صفر
                        paidAmount = -inv.TotalAmount;
                        remainingAmount = 0;
                    }
                    else
                    {
                        // فاتورة آجلة: الجزء اللي اتخصم من المديونية = قيمة الـ Payment التسوية (لو موجود)
                        // وإلا المرتجع كله اتخصم من المديونية
                        var offsetAgainstDebt = returnPayments.Any()
                            ? returnPayments.Sum(p => p.Amount)
                            : inv.TotalAmount;

                        var refundedCash = inv.TotalAmount - offsetAgainstDebt; // الزيادة اللي اتردت للعميل نقدي

                        paidAmount = -refundedCash;
                        remainingAmount = -offsetAgainstDebt;
                    }

                    allLines.Add(new AccountStatementItemDto
                    {
                        Date = inv.CreatedAt,
                        Type = "Return",
                        Reference = inv.Id,
                        Description = $"مرتجع مبيعات رقم {inv.Id}",
                        TotalAmount = -inv.TotalAmount,
                        PaidAmount = paidAmount,
                        RemainingAmount = remainingAmount,
                        Debit = -inv.TotalAmount,
                        Credit = paidAmount,
                        Notes = inv.Notes
                    });
                    continue;
                }

                if (inv.Type != InvoiceType.Sales)
                    continue;

                if (inv.PaymentType == PaymentType.Cash)
                {
                    allLines.Add(new AccountStatementItemDto
                    {
                        Date = inv.CreatedAt,
                        Type = "Invoice",
                        Reference = inv.Id,
                        Description = $"فاتورة مبيعات نقدية رقم {inv.Id}",
                        TotalAmount = inv.TotalAmount,
                        PaidAmount = inv.TotalAmount,
                        RemainingAmount = 0,
                        Debit = inv.TotalAmount,
                        Credit = inv.TotalAmount,
                        Notes = inv.Notes
                    });

                    foreach (var pId in customerPayments.Where(p => p.InvoiceId == inv.Id).Select(p => p.Id))
                        handledPaymentIds.Add(pId);
                }
                else
                {
                    var sameDayPayment = customerPayments.FirstOrDefault(p => p.InvoiceId == inv.Id && !handledPaymentIds.Contains(p.Id));
                    var paid = sameDayPayment?.Amount ?? 0;

                    allLines.Add(new AccountStatementItemDto
                    {
                        Date = inv.CreatedAt,
                        Type = "Invoice",
                        Reference = inv.Id,
                        Description = $"فاتورة مبيعات آجلة رقم {inv.Id}",
                        TotalAmount = inv.TotalAmount,
                        PaidAmount = paid,
                        RemainingAmount = inv.TotalAmount - paid,
                        Debit = inv.TotalAmount,
                        Credit = paid,
                        Notes = inv.Notes
                    });

                    if (sameDayPayment != null)
                        handledPaymentIds.Add(sameDayPayment.Id);
                }
            }

            // 2. المدفوعات اللاحقة (اللي مش متسجلة جوه سطر فاتورة أو مرتجع)
            foreach (var pay in customerPayments.Where(p => !IsStatementClearance(p)))
            {
                if (handledPaymentIds.Contains(pay.Id)) continue;

                allLines.Add(new AccountStatementItemDto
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

            // 3. الرصيد الافتتاحي = صافي كل السطور قبل تاريخ البداية
            var periodLines = allLines
                .Where(l => (!periodStartExclusive.HasValue || l.Date > periodStartExclusive.Value) &&
                            (!effectiveEnd.HasValue || l.Date <= effectiveEnd.Value))
                .ToList();

            var openingBalance = periodLines
                .Where(l => effectiveStart.HasValue && l.Date < effectiveStart.Value)
                .Sum(l => l.Debit - l.Credit);

            // 4. سطور الفترة المطلوبة + ترتيب زمني وحساب الرصيد التراكمي
            var lines = periodLines
                .Where(l => (!effectiveStart.HasValue || l.Date >= effectiveStart.Value) &&
                            (!effectiveEnd.HasValue || l.Date <= effectiveEnd.Value))
                .OrderBy(l => l.Date)
                .ThenBy(l => l.Type == "Invoice" ? 0 : 1) // الفاتورة قبل السداد/المرتجع في نفس اليوم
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
                ClearanceId = clearanceId,
                CustomerName = customer.Name,
                PhoneNumber = customer.PhoneNumber,
                StartDate = effectiveStart,
                EndDate = effectiveEnd,
                OpeningBalance = openingBalance,
                TotalDebit = lines.Sum(l => l.Debit),
                TotalCredit = lines.Sum(l => l.Credit),
                ClosingBalance = runningBalance,
                Items = lines
            };
        }

        public async Task<IReadOnlyList<CustomerStatementClearanceDto>> GetStatementClearancesAsync(
            int customerId,
            CancellationToken cancellationToken = default)
        {
            var customer = await _uow.Customers.GetByIdAsync(customerId, cancellationToken);
            if (customer is null)
                throw new NotFoundException(nameof(Customer), customerId);

            var payments = (await _uow.Payments.FindAsync(
                p => p.CustomerId == customerId,
                cancellationToken))
                .Where(IsStatementClearance)
                .OrderBy(p => p.PaymentDate)
                .ThenBy(p => p.Id)
                .ToList();

            return payments.Select((payment, index) => new CustomerStatementClearanceDto
            {
                Id = payment.Id,
                Date = payment.PaymentDate,
                PreviousClearanceDate = index > 0 ? payments[index - 1].PaymentDate : null
            }).Reverse().ToList();
        }

        public async Task SettleAccountStatementAsync(int customerId, CancellationToken cancellationToken = default)
        {
            await _uow.BeginTransactionAsync(cancellationToken);
            try
            {
                var customer = await _uow.Customers.GetByIdAsync(customerId, cancellationToken);
                if (customer is null)
                    throw new NotFoundException(nameof(Customer), customerId);

                var statement = await GetAccountStatementAsync(customerId, null, null, cancellationToken);
                if (Math.Abs(statement.ClosingBalance) > 0.01m || Math.Abs(customer.CurrentDebt) > 0.01m)
                    throw new InvalidOperationException(
                        $"لا يمكن تصفية الحساب؛ رصيد الكشف {statement.ClosingBalance:N2} جنيه، والمديونية المسجلة {customer.CurrentDebt:N2} جنيه. يجب تسوية الرصيدين أولاً.");

                var now = DateTime.UtcNow;
                _uow.Payments.Add(new Payment
                {
                    CustomerId = customerId,
                    Amount = 0,
                    PaymentDate = now,
                    PaymentMethod = StatementClearancePaymentMethod,
                    Notes = "تصفية كشف حساب العميل",
                    CreatedAt = now,
                    UpdatedAt = now,
                    IsActive = true
                });

                await _uow.SaveChangesAsync(cancellationToken);
                await _uow.CommitTransactionAsync(cancellationToken);
            }
            catch
            {
                await _uow.RollbackTransactionAsync(cancellationToken);
                throw;
            }
        }

        private static bool IsStatementClearance(Payment payment) =>
            payment.PaymentMethod == StatementClearancePaymentMethod;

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
