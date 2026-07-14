using AlMuasasa.Application.Common.Interfaces;
using AlMuasasa.Application.Features.Invoices.DTOs;
using AlMuasasa.Domain.Common;
using AlMuasasa.Domain.Entities;
using AlMuasasa.Domain.Interfaces;

namespace AlMuasasa.Application.Features.Invoices.PurchaseInvoice
{
    public interface IPurchaseInvoiceService
    {
        Task<int> CreateAsync(CreatePurchaseInvoiceDto request, CancellationToken cancellationToken = default);
        Task UpdateAsync(int invoiceId, CreatePurchaseInvoiceDto request, CancellationToken cancellationToken = default);

    }

    public class PurchaseInvoiceService : IPurchaseInvoiceService
    {
        private readonly IUnitOfWork _uow;
        private readonly IApplicationDbContext _context;

        public PurchaseInvoiceService(IUnitOfWork uow, IApplicationDbContext context)
        {
            _uow = uow;
            _context = context;
        }

        public async Task<int> CreateAsync(CreatePurchaseInvoiceDto request, CancellationToken cancellationToken = default)
        {
            await _uow.BeginTransactionAsync(cancellationToken);

            try
            {
                // 1. إنشاء رأس الفاتورة وتعبئة البيانات الأساسية (Anemic Model approach)
                var invoice = new Invoice
                {
                    Type = InvoiceType.Purchase,
                    Status = InvoiceStatus.Draft,
                    PaymentType = (PaymentType)request.PaymentType,
                    DueDate = DateTime.UtcNow.AddDays(30),
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    Items = new List<InvoiceItem>(),
                    Payments = new List<Payment>()
                };

                // 2. حساب تفاصيل السطور وإضافتها وحساب الإجمالي كلياً في الـ Service
                decimal calculatedTotal = 0;
                foreach (var cmd in request.Items)
                {
                    var lineTotal = cmd.Quantity * cmd.UnitPrice * (1 - (cmd.DiscountPct / 100));
                    calculatedTotal += lineTotal;

                    invoice.Items.Add(new InvoiceItem
                    {
                        ProductId = cmd.ProductId,
                        Description = cmd.ProductName,
                        Quantity = cmd.Quantity,
                        UnitPrice = cmd.UnitPrice,
                        DiscountPercentage = cmd.DiscountPct,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });
                }

                invoice.TotalAmount = calculatedTotal;

                // 3. تحديد المورد أو إنشاؤه
                var supplierId = await GetOrCreateSupplierAsync(request, cancellationToken);
                invoice.SupplierId = supplierId;

                // 4. معالجة حالة الفاتورة المؤكدة (Finalized)
                if (request.Status == InvoiceStatus.Finalized)
                {
                    invoice.PaidAmount = request.PaidAmount;
                    invoice.RemainingAmount = invoice.TotalAmount - invoice.PaidAmount;
                    invoice.Status = InvoiceStatus.Finalized;
                    invoice.IsPendingPayment = invoice.PaymentType == PaymentType.Credit && invoice.RemainingAmount > 0;
                    invoice.UpdatedAt = DateTime.UtcNow;

                    await AddStockAsync(invoice, cancellationToken);
                    await ProcessPaymentAndDebtAsync(invoice, supplierId, request, cancellationToken);
                }

                _uow.Invoices.Add(invoice);
                await _uow.SaveChangesAsync(cancellationToken);
                await _uow.CommitTransactionAsync(cancellationToken);

                return invoice.Id;
            }
            catch
            {
                await _uow.RollbackTransactionAsync(cancellationToken);
                throw;
            }
        }



        public async Task UpdateAsync(int invoiceId, CreatePurchaseInvoiceDto request, CancellationToken cancellationToken = default)
        {
            await _uow.BeginTransactionAsync(cancellationToken);

            try
            {
                var invoice = await _uow.Invoices.GetByIdAsync(invoiceId, cancellationToken);
                if (invoice is null)
                    throw new InvalidOperationException("الفاتورة غير موجودة.");

                if (invoice.Type != InvoiceType.Purchase)
                    throw new InvalidOperationException("هذه العملية مخصصة لفواتير المشتريات فقط.");

                if (invoice.Status == InvoiceStatus.Finalized)
                    throw new InvalidOperationException("لا يمكن تعديل فاتورة نهائية.");

                // تحميل الـ Items يدويًا بما إن مفيش Lazy Loading أو Include متاح في الـ Repository العام
                var existingItems = await _uow.InvoiceItems.FindAsync(i => i.InvoiceId == invoiceId, cancellationToken);

                var supplierId = await GetOrCreateSupplierAsync(request, cancellationToken);

                invoice.SupplierId = supplierId;
                invoice.PaymentType = (PaymentType)request.PaymentType;
                invoice.UpdatedAt = DateTime.UtcNow;

                // مسح العناصر القديمة كلها وإعادة بنائها من جديد
                _uow.InvoiceItems.DeleteRange(existingItems);

                var newItems = new List<InvoiceItem>();
                decimal calculatedTotal = 0;
                foreach (var cmd in request.Items)
                {
                    var lineTotal = cmd.Quantity * cmd.UnitPrice * (1 - (cmd.DiscountPct / 100));
                    calculatedTotal += lineTotal;

                    newItems.Add(new InvoiceItem
                    {
                        InvoiceId = invoice.Id,
                        ProductId = cmd.ProductId,
                        Description = cmd.ProductName,
                        Quantity = cmd.Quantity,
                        UnitPrice = cmd.UnitPrice,
                        DiscountPercentage = cmd.DiscountPct,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });
                }

                _uow.InvoiceItems.AddRange(newItems);
                invoice.Items = newItems; // عشان AddStockAsync يقدر يلف عليها زي ما هي

                invoice.TotalAmount = calculatedTotal;

                if (request.Status == InvoiceStatus.Finalized)
                {
                    invoice.PaidAmount = request.PaidAmount;
                    invoice.RemainingAmount = invoice.TotalAmount - invoice.PaidAmount;
                    invoice.Status = InvoiceStatus.Finalized;
                    invoice.IsPendingPayment = invoice.PaymentType == PaymentType.Credit && invoice.RemainingAmount > 0;
                }
                else
                {
                    invoice.Status = InvoiceStatus.Draft;
                    invoice.PaidAmount = 0;
                    invoice.RemainingAmount = 0;
                    invoice.IsPendingPayment = false;
                }

                _uow.Invoices.Update(invoice);

                if (request.Status == InvoiceStatus.Finalized)
                {
                    await AddStockAsync(invoice, cancellationToken);
                    await ProcessPaymentAndDebtAsync(invoice, supplierId, request, cancellationToken);
                }

                await _uow.SaveChangesAsync(cancellationToken);
                await _uow.CommitTransactionAsync(cancellationToken);
            }
            catch
            {
                await _uow.RollbackTransactionAsync(cancellationToken);
                throw;
            }
        }


        private async Task<int?> GetOrCreateSupplierAsync(CreatePurchaseInvoiceDto request, CancellationToken cancellationToken)
        {
            if (request.PaymentType == PaymentType.Credit && string.IsNullOrWhiteSpace(request.SupplierName))
            {
                throw new InvalidOperationException("يجب إدخال اسم المورد في حالة الدفع الآجل.");
            }

            if (string.IsNullOrWhiteSpace(request.SupplierName) && string.IsNullOrWhiteSpace(request.SupplierPhone))
            {
                return null;
            }

            var suppliersList = await _uow.Suppliers.FindAsync(s =>
                (!string.IsNullOrEmpty(request.SupplierPhone) && s.PhoneNumber == request.SupplierPhone) ||
                (!string.IsNullOrEmpty(request.SupplierName) && s.Name == request.SupplierName),
                cancellationToken);

            var supplier = suppliersList.FirstOrDefault();
            if (supplier != null) return supplier.Id;

            var newSupplier = new Supplier
            {
                Name = string.IsNullOrWhiteSpace(request.SupplierName) ? null : request.SupplierName,
                CompanyName = null,
                PhoneNumber = string.IsNullOrWhiteSpace(request.SupplierPhone) ? null : request.SupplierPhone,
                CurrentBalance = 0,
                CreatedAt = DateTime.UtcNow
            };

            _uow.Suppliers.Add(newSupplier);
            await _uow.SaveChangesAsync(cancellationToken);
            return newSupplier.Id;
        }

        private async Task ProcessPaymentAndDebtAsync(Invoice invoice, int? supplierId, CreatePurchaseInvoiceDto request, CancellationToken cancellationToken)
        {
            var safe = await _uow.StoreSafes.FirstOrDefaultAsync(s => s.IsActive, cancellationToken);
            if (safe is null)
                throw new InvalidOperationException("لا توجد خزنة نشطة في النظام. يرجى تفعيل خزنة أولاً.");

            var activeShift = await _uow.SafeShifts.FirstOrDefaultAsync(s => s.IsActive, cancellationToken);
            var paymentType = (PaymentType)request.PaymentType;

            if (paymentType == PaymentType.Cash)
            {
                safe.CurrentBalance -= invoice.TotalAmount;
                _uow.StoreSafes.Update(safe);

                activeShift?.RecordTransaction(-invoice.TotalAmount);

                if (supplierId.HasValue)
                {
                    var payment = new Payment
                    {
                        SupplierId = supplierId.Value,
                        Amount = invoice.TotalAmount,
                        PaymentDate = DateTime.UtcNow,
                        PaymentMethod = "Cash",
                        Notes = "سداد نقدي فاتورة مشتريات",
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };
                    invoice.Payments.Add(payment);
                }
            }
            else if (paymentType == PaymentType.Credit)
            {
                if (!supplierId.HasValue) throw new InvalidOperationException("المورد مطلوب للشراء الآجل.");

                var supplier = await _uow.Suppliers.GetByIdAsync(supplierId.Value, cancellationToken);

                if (request.PaidAmount > 0)
                {
                    safe.CurrentBalance -= request.PaidAmount;
                    _uow.StoreSafes.Update(safe);

                    activeShift?.RecordTransaction(-request.PaidAmount);

                    var payment = new Payment
                    {
                        SupplierId = supplierId.Value,
                        Amount = request.PaidAmount,
                        PaymentDate = DateTime.UtcNow,
                        PaymentMethod = "Cash",
                        Notes = "دفعة مقدمة فاتورة مشتريات",
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };
                    invoice.Payments.Add(payment);
                }

                var remainingDebt = invoice.TotalAmount - request.PaidAmount;
                if (remainingDebt > 0 && supplier != null)
                {
                    supplier.CurrentBalance -= remainingDebt; // زيادة مديونية المورد بالناقص حسب نظام حساباتك
                    _uow.Suppliers.Update(supplier);
                }
            }
        }

        private async Task AddStockAsync(Invoice invoice, CancellationToken cancellationToken)
        {
            foreach (var item in invoice.Items)
            {
                if (item.ProductId is null) continue;

                var product = await _uow.Products.GetByIdAsync(item.ProductId.Value, cancellationToken);
                if (product is null) throw new InvalidOperationException($"المنتج غير موجود: {item.ProductId}");

                var previousQty = product.StockQuantity;
                product.StockQuantity += item.Quantity;
                _uow.Products.Update(product);

                var movement = new StockMovement
                {
                    ProductId = product.Id,
                    MovementType = "IN",
                    Quantity = item.Quantity,
                    PreviousQuantity = previousQty,
                    NewQuantity = product.StockQuantity,
                    ReferenceType = "PurchaseInvoice",
                    ReferenceId = invoice.Id,
                    Notes = "فاتورة مشتريات",
                    MovementDate = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                _uow.StockMovements.Add(movement);
            }
        }
    }
}


