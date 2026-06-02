using AlMuasasa.Application.Common.Exceptions;
using AlMuasasa.Application.Common.Interfaces;
using AlMuasasa.Application.Features.Suppliers.DTOs;
using AlMuasasa.Domain.Common;
using AlMuasasa.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AlMuasasa.Application.Features.Suppliers
{
    public class SupplierService : ISupplierService
    {
        private readonly IApplicationDbContext _context;

        // اكتفينا بـ _context لتسهيل العمليات والـ Queries السريعة
        public SupplierService(IApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<SupplierDto>> GetAllAsync(string? nameFilter = null, string? phoneFilter = null, CancellationToken cancellationToken = default)
        {
            // تم تغييرها لـ IQueryable لكي تتم الفلترة داخل السيرفر (SQL) وليس في الميموري
            var query = _context.Suppliers.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(nameFilter))
            {
                query = query.Where(s => s.Name.Contains(nameFilter));
            }

            if (!string.IsNullOrWhiteSpace(phoneFilter))
            {
                query = query.Where(s => s.PhoneNumber != null && s.PhoneNumber.Contains(phoneFilter));
            }

            var suppliers = await query.ToListAsync(cancellationToken);

            return suppliers.Select(s => s.ToDto()).ToList().AsReadOnly();
        }

        public async Task<SupplierDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var supplier = await _context.Suppliers
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

            if (supplier == null)
                throw new NotFoundException(nameof(Supplier), id);

            return supplier.ToDto();
        }

        public async Task<SupplierDto> CreateAsync(string name, string? companyName, string? phoneNumber, string? email, string? address, string? notes, decimal openingBalance = 0, CancellationToken cancellationToken = default)
        {
            // إنشاء كائن عادي وبسيط بدون دوام الدومين المعقدة وبإسناد مباشر للقيم
            var supplier = new Supplier
            {
                Name = name,
                CompanyName = companyName,
                PhoneNumber = phoneNumber,
                Email = email,
                Address = address,
                Notes = notes,
                CurrentBalance = openingBalance, // إسناد مباشر بدل الـ Reflection
                IsActive = true
            };

            _context.Suppliers.Add(supplier);
            await _context.SaveChangesAsync(cancellationToken);

            return supplier.ToDto();
        }

        public async Task<SupplierDto> UpdateAsync(int id, string name, string? companyName, string? phoneNumber, string? email, string? address, string? notes, decimal currentBalance, bool isActive, CancellationToken cancellationToken = default)
        {
            var supplier = await _context.Suppliers.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
            if (supplier == null)
                throw new NotFoundException(nameof(Supplier), id);

            // تحديث مباشر للبيانات (Anemic Domain Model) وهو الأنسب للمشاريع السريعة والمبسطة
            supplier.Name = name;
            supplier.CompanyName = companyName;
            supplier.PhoneNumber = phoneNumber;
            supplier.Email = email;
            supplier.Address = address;
            supplier.Notes = notes;
            supplier.CurrentBalance = currentBalance; // الغاء الـ Reflection تماماً
            supplier.IsActive = isActive;

            _context.Suppliers.Update(supplier);
            await _context.SaveChangesAsync(cancellationToken);

            return supplier.ToDto();
        }

        public async Task DeleteAsync(int id, bool permanent, CancellationToken cancellationToken = default)
        {
            var supplier = await _context.Suppliers
                .Include(s => s.Invoices)
                .FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

            if (supplier == null)
                throw new NotFoundException(nameof(Supplier), id);

            var hasRelatedInvoices = supplier.Invoices.Any();
            bool hasBalance = supplier.CurrentBalance != 0;

            if (permanent)
            {
                if (hasRelatedInvoices || hasBalance)
                {
                    throw new InvalidOperationException("لا يمكن الحذف نهائيا لوجود فواتير او مديونية مرتبطة بالمورد.");
                }
                _context.Suppliers.Remove(supplier);
            }
            else
            {
                supplier.IsActive = false; // تحديث مباشر بدلاً من ميثود الـ Deactivate() الخاصة بالـ DDD
                _context.Suppliers.Update(supplier);
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<SupplierAccountStatementDto> GetAccountStatementAsync(int supplierId, DateTime? startDate, DateTime? endDate, CancellationToken cancellationToken = default)
        {
            var supplier = await _context.Suppliers
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == supplierId, cancellationToken);

            if (supplier == null)
                throw new InvalidOperationException("المورد غير موجود");

            var start = startDate ?? DateTime.MinValue;
            var end = endDate ?? DateTime.UtcNow;

            // 1. حساب الرصيد الافتتاحي التاريخي
            var invBefore = await _context.Invoices
                .Where(i => i.SupplierId == supplierId && i.InvoiceDate < start && i.Status != InvoiceStatus.Cancelled)
                .SumAsync(i => i.TotalAmount, cancellationToken);

            var payBefore = await _context.Payments
                .Where(p => p.SupplierId == supplierId && p.PaymentDate < start)
                .SumAsync(p => p.Amount, cancellationToken);

            var openingBalance = invBefore - payBefore;

            // 2. جلب الفواتير والمدفوعات داخل الفترة المحددة
            var invoices = await _context.Invoices
                .Where(i => i.SupplierId == supplierId && i.InvoiceDate >= start && i.InvoiceDate <= end && i.Status != InvoiceStatus.Cancelled)
                .OrderBy(i => i.InvoiceDate)
                .ToListAsync(cancellationToken);

            var payments = await _context.Payments
                .Where(p => p.SupplierId == supplierId && p.PaymentDate >= start && p.PaymentDate <= end)
                .OrderBy(p => p.PaymentDate)
                .ToListAsync(cancellationToken);

            var items = new List<SupplierStatementItemDto>();
            var handledPaymentIds = new HashSet<int>();

            // 3. معالجة الفواتير ودمج الدفعات الفورية في الـ Memory
            foreach (var i in invoices)
            {
                if (i.PaymentType == PaymentType.Cash)
                {
                    items.Add(new SupplierStatementItemDto
                    {
                        Date = i.InvoiceDate,
                        Type = "Invoice",
                        Reference = i.Id,
                        Description = $"فاتورة مشتريات نقدية رقم {i.Id}", 
                        TotalAmount = i.TotalAmount,
                        PaidAmount = i.TotalAmount, // في الكاش المدفوع هو الإجمالي بالكامل
                        RemainingAmount = 0,
                        Debit = i.TotalAmount,
                        Credit = i.TotalAmount,
                        Notes = $"فاتورة {i.Type}"
                    });

                    var cashPayments = payments.Where(p => p.InvoiceId == i.Id).Select(p => p.Id);
                    foreach (var pId in cashPayments)
                    {
                        handledPaymentIds.Add(pId);
                    }
                }
                else
                {
                    var sameDayPayment = payments.FirstOrDefault(p => p.InvoiceId == i.Id
                                                                   && !handledPaymentIds.Contains(p.Id));

                    if (sameDayPayment != null)
                    {
                        items.Add(new SupplierStatementItemDto
                        {
                            Date = i.InvoiceDate,
                            Type = "Invoice",
                            Reference = (long?)i.Id,
                            Description = $"فاتورة مشتريات آجلة رقم {i.Id}",
                            TotalAmount = i.TotalAmount,
                            PaidAmount = sameDayPayment.Amount,
                            RemainingAmount = i.TotalAmount - sameDayPayment.Amount,
                            Debit = i.TotalAmount,
                            Credit = sameDayPayment.Amount,
                            Notes = $"فاتورة {i.Type}"
                        });

                        handledPaymentIds.Add(sameDayPayment.Id);
                    }
                    else
                    {
                        items.Add(new SupplierStatementItemDto
                        {
                            Date = i.InvoiceDate,
                            Type = "Invoice",
                            Reference = (long?)i.Id,
                            Description = $"فاتورة مشتريات آجلة رقم {i.Id}",
                            TotalAmount = i.TotalAmount,
                            PaidAmount = 0,
                            RemainingAmount = i.TotalAmount,
                            Debit = i.TotalAmount,
                            Credit = 0,
                            Notes = $"فاتورة {i.Type}"
                        });
                    }
                }
            }

            // 4. معالجة السدادات اللاحقة
            foreach (var p in payments)
            {
                if (handledPaymentIds.Contains(p.Id))
                    continue;

                items.Add(new SupplierStatementItemDto
                {
                    Date = p.PaymentDate,
                    Type = "Payment",
                    Reference = p.ReferenceNumber,
                    InvoiceReference = p.InvoiceId.HasValue ? (long?)p.InvoiceId.Value : null,
                    Description = p.InvoiceId.HasValue ? $"سداد مستحق لفاتورة رقم {p.InvoiceId.Value}" : "سداد مستحق",
                    TotalAmount = 0,
                    PaidAmount = p.Amount,
                    RemainingAmount = 0,
                    Debit = 0,
                    Credit = p.Amount,
                    Notes = $"دفع {p.PaymentMethod}"
                });
            }

            // 5. ترتيب الحركات تاريخياً وحساب الرصيد التراكمي المتحرك
            items = items
                .OrderBy(item => item.Date)
                .ThenBy(item => item.Type == "Invoice" ? 0 : 1)
                .ToList();

            var runningBalance = openingBalance;
            foreach (var item in items)
            {
                runningBalance += item.Debit - item.Credit;
                item.RunningBalance = runningBalance;
            }

            var totalDebit = items.Sum(i => i.Debit);
            var totalCredit = items.Sum(i => i.Credit);

            return new SupplierAccountStatementDto
            {
                SupplierId = supplier.Id,
                SupplierName = supplier.Name,
                PhoneNumber = supplier.PhoneNumber,
                StartDate = startDate,
                EndDate = endDate,
                OpeningBalance = openingBalance,
                TotalDebit = totalDebit,
                TotalCredit = totalCredit,
                ClosingBalance = runningBalance,
                Items = items
            };
        }
    }
}