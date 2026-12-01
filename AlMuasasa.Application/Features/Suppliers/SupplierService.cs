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

            // 1. جلب كل فواتير المورد (مشتريات + مرتجعات)
            var allInvoices = await _context.Invoices
                .AsNoTracking()
                .Where(i => i.SupplierId == supplierId && i.Status != InvoiceStatus.Cancelled)
                .ToListAsync(cancellationToken);

            var returnInvoiceIds = allInvoices
                .Where(i => i.Type == InvoiceType.Return)
                .Select(i => i.Id)
                .ToList();

            // مدفوعات المورد + أي تسوية متسجلة على فاتورة مرتجع (حتى لو مش مربوطة بالمورد مباشرة)
            var allPayments = await _context.Payments
                .AsNoTracking()
                .Where(p => p.SupplierId == supplierId ||
                            (p.InvoiceId.HasValue && returnInvoiceIds.Contains(p.InvoiceId.Value)))
                .ToListAsync(cancellationToken);

            // تاريخ الفاتورة (لو المرتجع InvoiceDate بتاعه فاضي نستخدم CreatedAt)
            DateTime GetDate(Invoice inv) => inv.InvoiceDate == default ? inv.CreatedAt : inv.InvoiceDate;

            var allItems = new List<SupplierStatementItemDto>();
            var handledPaymentIds = new HashSet<int>();

            // 2. بناء سطور كل الفواتير من أول تعامل بنفس المنطق
            foreach (var i in allInvoices.OrderBy(GetDate))
            {
                // ===== المرتجعات =====
                if (i.Type == InvoiceType.Return)
                {
                    // المرتجع المسودة لا يؤثر على الحسابات
                    if (i.Status != InvoiceStatus.Finalized)
                        continue;

                    var parentInvoice = allInvoices.FirstOrDefault(p => p.Id == i.ParentInvoiceId);
                    var isCreditReturn = parentInvoice?.PaymentType == PaymentType.Credit;

                    // أي Payment على فاتورة المرتجع هو تسوية داخلية مش سداد جديد
                    var returnPayments = allPayments.Where(p => p.InvoiceId == i.Id).ToList();
                    foreach (var rp in returnPayments) handledPaymentIds.Add(rp.Id);

                    decimal paidAmount;
                    decimal remainingAmount;

                    if (!isCreditReturn)
                    {
                        // فاتورة نقدية: المرتجع بينقص الإجمالي والمدفوع بنفس القيمة، والمتبقي صفر
                        paidAmount = -i.TotalAmount;
                        remainingAmount = 0;
                    }
                    else
                    {
                        // فاتورة آجلة: الجزء اللي اتخصم من مديونيتي = قيمة الـ Payment التسوية (لو موجود)
                        // وإلا المرتجع كله اتخصم من المديونية
                        var offsetAgainstDebt = returnPayments.Any()
                            ? returnPayments.Sum(p => p.Amount)
                            : i.TotalAmount;

                        var refundedCash = i.TotalAmount - offsetAgainstDebt; // الزيادة اللي المورد رجّعها نقدي

                        paidAmount = -refundedCash;
                        remainingAmount = -offsetAgainstDebt;
                    }

                    allItems.Add(new SupplierStatementItemDto
                    {
                        Date = GetDate(i),
                        Type = "Return",
                        Reference = (long?)i.Id,
                        Description = $"مرتجع مشتريات رقم {i.Id}",
                        TotalAmount = -i.TotalAmount,
                        PaidAmount = paidAmount,
                        RemainingAmount = remainingAmount,
                        Debit = -i.TotalAmount,
                        Credit = paidAmount,
                        Notes = i.Notes
                    });
                    continue;
                }

                // ===== فواتير المشتريات فقط =====
                if (i.Type != InvoiceType.Purchase)
                    continue;

                if (i.PaymentType == PaymentType.Cash)
                {
                    allItems.Add(new SupplierStatementItemDto
                    {
                        Date = GetDate(i),
                        Type = "Invoice",
                        Reference = (long?)i.Id,
                        Description = $"فاتورة مشتريات نقدية رقم {i.Id}",
                        TotalAmount = i.TotalAmount,
                        PaidAmount = i.TotalAmount,
                        RemainingAmount = 0,
                        Debit = i.TotalAmount,
                        Credit = i.TotalAmount,
                        Notes = $"فاتورة {i.Type}"
                    });

                    foreach (var pId in allPayments.Where(p => p.InvoiceId == i.Id).Select(p => p.Id))
                        handledPaymentIds.Add(pId);
                }
                else
                {
                    var sameDayPayment = allPayments.FirstOrDefault(p => p.InvoiceId == i.Id && !handledPaymentIds.Contains(p.Id));
                    var paid = sameDayPayment?.Amount ?? 0;

                    allItems.Add(new SupplierStatementItemDto
                    {
                        Date = GetDate(i),
                        Type = "Invoice",
                        Reference = (long?)i.Id,
                        Description = $"فاتورة مشتريات آجلة رقم {i.Id}",
                        TotalAmount = i.TotalAmount,
                        PaidAmount = paid,
                        RemainingAmount = i.TotalAmount - paid,
                        Debit = i.TotalAmount,
                        Credit = paid,
                        Notes = $"فاتورة {i.Type}"
                    });

                    if (sameDayPayment != null)
                        handledPaymentIds.Add(sameDayPayment.Id);
                }
            }

            // 3. السدادات اللاحقة (اللي مش متسجلة جوه سطر فاتورة أو مرتجع)
            foreach (var p in allPayments)
            {
                if (handledPaymentIds.Contains(p.Id))
                    continue;

                allItems.Add(new SupplierStatementItemDto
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

            // 4. الرصيد الافتتاحي = صافي كل السطور قبل تاريخ البداية
            var openingBalance = allItems.Where(x => x.Date < start).Sum(x => x.Debit - x.Credit);

            // 5. سطور الفترة + ترتيب زمني + رصيد تراكمي
            var items = allItems
                .Where(x => x.Date >= start && x.Date <= end)
                .OrderBy(x => x.Date)
                .ThenBy(x => x.Type == "Invoice" ? 0 : 1) // الفاتورة قبل السداد/المرتجع في نفس اليوم
                .ToList();

            var runningBalance = openingBalance;
            foreach (var item in items)
            {
                runningBalance += item.Debit - item.Credit;
                item.RunningBalance = runningBalance;
            }

            return new SupplierAccountStatementDto
            {
                SupplierId = supplier.Id,
                SupplierName = supplier.Name,
                PhoneNumber = supplier.PhoneNumber,
                StartDate = startDate,
                EndDate = endDate,
                OpeningBalance = openingBalance,
                TotalDebit = items.Sum(x => x.Debit),
                TotalCredit = items.Sum(x => x.Credit),
                ClosingBalance = runningBalance,
                Items = items
            };
        }

    }
}