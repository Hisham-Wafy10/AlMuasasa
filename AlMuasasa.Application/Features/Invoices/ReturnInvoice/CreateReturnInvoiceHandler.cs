using AlMuasasa.Application.Features.Invoices.DTOs;
using AlMuasasa.Domain.Common;
using AlMuasasa.Domain.Entities;
using AlMuasasa.Domain.Interfaces;

namespace AlMuasasa.Application.Features.Invoices.ReturnInvoice
{
    public interface IReturnInvoiceService
    {
        Task<int> CreateAsync(CreateReturnInvoiceDto request, CancellationToken cancellationToken = default);
    }

    public class ReturnInvoiceService : IReturnInvoiceService
    {
        private readonly IUnitOfWork _uow;

        public ReturnInvoiceService(IUnitOfWork uow)
        {
            _uow = uow;
        }

        public async Task<int> CreateAsync(CreateReturnInvoiceDto request, CancellationToken cancellationToken = default)
        {
            if (!request.ParentInvoiceId.HasValue)
                throw new InvalidOperationException("يجب تحديد الفاتورة الأصلية لإنشاء فاتورة مرتجع.");

            var parentInvoice = await _uow.Invoices.GetByIdAsync(request.ParentInvoiceId.Value, cancellationToken);

            if (parentInvoice is null)
                throw new InvalidOperationException($"الفاتورة الأصلية برقم التعريف {request.ParentInvoiceId.Value} غير موجودة.");

            if (parentInvoice.Status != InvoiceStatus.Finalized)
                throw new InvalidOperationException($"لا يمكن إنشاء مرتجع لفاتورة غير مؤكدة. حالة الفاتورة الحالية: {parentInvoice.Status}");

            if (parentInvoice.Type == InvoiceType.Return)
                throw new InvalidOperationException("لا يمكن إنشاء فاتورة مرتجع على فاتورة مرتجع أخرى. يرجى اختيار فاتورة أصلية (مبيعات أو مشتريات).");

            await _uow.BeginTransactionAsync(cancellationToken);

            try
            {
                int? customerId = null;
                int? supplierId = null;

                if (parentInvoice.Type == InvoiceType.Sales)
                    customerId = parentInvoice.CustomerId;
                else if (parentInvoice.Type == InvoiceType.Purchase)
                    supplierId = parentInvoice.SupplierId;

                // 1. استقبال الحالة مباشرة من واجهة المستخدم (Request)
                var invoice = new Invoice
                {
                    ParentInvoiceId = parentInvoice.Id,
                    CustomerId = customerId,
                    SupplierId = supplierId,
                    Type = InvoiceType.Return,
                    Status = request.Status, // الحفظ حسب رغبة المستخدم (Draft أو Finalized)
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    Items = new List<InvoiceItem>(),
                    Payments = new List<Payment>()
                };

                decimal calculatedTotal = 0;
                foreach (var item in request.Items)
                {
                    // التحقق من الكمية مطلوب في الحالتين لضمان صحة البيانات الإدخالية
                    await ValidateReturnQuantityAsync(parentInvoice.Id, item, cancellationToken);

                    var lineTotal = item.Quantity * item.UnitPrice * (1 - (item.DiscountPct / 100));
                    calculatedTotal += lineTotal;

                    invoice.Items.Add(new InvoiceItem
                    {
                        ProductId = item.ProductId,
                        Description = $"[مرتجع] {item.ProductName}",
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        DiscountPercentage = item.DiscountPct,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });
                }

                invoice.TotalAmount = calculatedTotal;

                // ضبط تواريخ واستحقاق مبدئي
                invoice.PaymentType = PaymentType.Cash;
                invoice.DueDate = DateTime.UtcNow;

                // 2. إذا كانت الفاتورة نهائية فقط، نقوم بالتسوية المالية والمخزنية فوراً
                if (request.Status == InvoiceStatus.Finalized)
                {
                    invoice.PaidAmount = 0;
                    invoice.RemainingAmount = invoice.TotalAmount;

                    // أضف الفاتورة للـ Context لتجنب مشاكل التتبع (Change Tracker) مع الجداول المالية والمخازن
                    _uow.Invoices.Add(invoice);

                    await AdjustStockBasedOnParentAsync(invoice, parentInvoice, cancellationToken);
                    await HandleFinancialsAsync(invoice, parentInvoice, cancellationToken);

                    // تحديث حالة الفاتورة الأب إلى مسترجعة جزئياً/كلياً
                    _uow.Invoices.Update(parentInvoice);
                }
                else
                {
                    // إذا كانت مسودة (Draft)، لا تلمس الحسابات أو المخازن، فقط احفظ الفاتورة
                    invoice.PaidAmount = 0;
                    invoice.RemainingAmount = invoice.TotalAmount;

                    _uow.Invoices.Add(invoice);
                }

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

        private async Task ValidateReturnQuantityAsync(int parentInvoiceId, InvoiceItemDto returnItem, CancellationToken cancellationToken)
        {
            var originalItems = await _uow.InvoiceItems.FindAsync(
                x => x.InvoiceId == parentInvoiceId && x.ProductId == returnItem.ProductId,
                cancellationToken);
            var originalItem = originalItems.FirstOrDefault();

            if (originalItem is null)
                throw new InvalidOperationException($"المنتج '{returnItem.ProductName}' غير موجود في الفاتورة الأصلية.");

            var returnInvoices = await _uow.Invoices.FindAsync(
                x => x.ParentInvoiceId == parentInvoiceId &&
                     x.Type == InvoiceType.Return &&
                     x.Status == InvoiceStatus.Finalized,
                cancellationToken);
            var returnInvoiceIds = returnInvoices.Select(i => i.Id).ToList();

            decimal alreadyReturnedQty = 0;
            if (returnInvoiceIds.Any())
            {
                var returnedItems = await _uow.InvoiceItems.FindAsync(
                    x => returnInvoiceIds.Contains(x.InvoiceId) && x.ProductId == returnItem.ProductId,
                    cancellationToken);
                alreadyReturnedQty = returnedItems.Sum(x => x.Quantity);
            }

            var availableToReturn = originalItem.Quantity - alreadyReturnedQty;

            if (availableToReturn <= 0)
                throw new InvalidOperationException($"تم إرجاع الكمية كاملة من المنتج '{returnItem.ProductName}' مسبقاً.");

            if (returnItem.Quantity > availableToReturn)
                throw new InvalidOperationException($"الكمية المطلوب إرجاعها أكبر من المتاح ({availableToReturn}).");
        }

        private async Task AdjustStockBasedOnParentAsync(Invoice returnInvoice, Invoice parentInvoice, CancellationToken cancellationToken)
        {
            foreach (var item in returnInvoice.Items)
            {
                if (item.ProductId is null) continue;

                var product = await _uow.Products.GetByIdAsync(item.ProductId.Value, cancellationToken);
                if (product is null)
                    throw new InvalidOperationException($"لم يتم العثور على المنتج.");

                var previousQty = product.StockQuantity;
                bool isStockIn = parentInvoice.Type == InvoiceType.Sales;

                if (isStockIn)
                {
                    product.StockQuantity += item.Quantity;
                }
                else
                {
                    if (product.StockQuantity < item.Quantity)
                        throw new InvalidOperationException($"الكمية المتاحة من المنتج غير كافية للمرتجع.");

                    product.StockQuantity -= item.Quantity;
                }

                _uow.Products.Update(product);

                var movement = new StockMovement
                {
                    ProductId = product.Id,
                    MovementType = isStockIn ? "IN" : "OUT",
                    Quantity = item.Quantity,
                    PreviousQuantity = previousQty,
                    NewQuantity = product.StockQuantity,
                    ReferenceType = "ReturnInvoice",
                    ReferenceId = returnInvoice.Id,
                    Notes = isStockIn ? "مرتجع وارد" : "مرتجع صادر",
                    MovementDate = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                _uow.StockMovements.Add(movement);
            }
        }

        private async Task HandleFinancialsAsync(Invoice returnInvoice, Invoice parentInvoice, CancellationToken cancellationToken)
        {
            var storeSafe = await _uow.StoreSafes.FirstOrDefaultAsync(s => s.IsActive, cancellationToken);
            if (storeSafe is null)
                throw new InvalidOperationException("لا توجد خزنة نشطة.");

            decimal returnAmount = returnInvoice.TotalAmount;
            decimal remainingDebt = parentInvoice.RemainingAmount;

            if (parentInvoice.Type == InvoiceType.Sales &&
                parentInvoice.PaymentType == PaymentType.Credit &&
                parentInvoice.CustomerId.HasValue)
            {
                var customer = await _uow.Customers.GetByIdAsync(parentInvoice.CustomerId.Value, cancellationToken);
                if (customer is not null)
                {
                    customer.CurrentDebt -= Math.Min(returnAmount, Math.Max(remainingDebt, 0m));
                    _uow.Customers.Update(customer);
                }
            }
            else if (parentInvoice.Type == InvoiceType.Purchase &&
                     parentInvoice.PaymentType == PaymentType.Credit &&
                     parentInvoice.SupplierId.HasValue)
            {
                var supplier = await _uow.Suppliers.GetByIdAsync(parentInvoice.SupplierId.Value, cancellationToken);
                if (supplier is not null)
                {
                    supplier.CurrentBalance += Math.Min(returnAmount, Math.Max(remainingDebt, 0m));
                    _uow.Suppliers.Update(supplier);
                }
            }

            if (parentInvoice.PaymentType == PaymentType.Cash)
            {
                if (parentInvoice.Type == InvoiceType.Sales)
                {
                    storeSafe.CurrentBalance -= returnAmount;
                }
                else if (parentInvoice.Type == InvoiceType.Purchase)
                {
                    storeSafe.CurrentBalance += returnAmount;
                }
                _uow.StoreSafes.Update(storeSafe);
            }
            else if (parentInvoice.PaymentType == PaymentType.Credit)
            {
                if (returnAmount > remainingDebt)
                {
                    decimal excessAmount = returnAmount - remainingDebt;
                    decimal depositAmount = parentInvoice.Type == InvoiceType.Sales ? -excessAmount : excessAmount;

                    storeSafe.CurrentBalance += depositAmount;
                    _uow.StoreSafes.Update(storeSafe);

                    var payment = new Payment
                    {
                        Invoice = returnInvoice,
                        CustomerId = parentInvoice.Type == InvoiceType.Sales ? parentInvoice.CustomerId : null,
                        SupplierId = parentInvoice.Type == InvoiceType.Purchase ? parentInvoice.SupplierId : null,
                        Amount = remainingDebt,
                        PaymentDate = DateTime.UtcNow,
                        PaymentMethod = "Cash",
                        Notes = "قسط من فاتورة مرتجع (سداد من رصيد الآجل)",
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };
                    _uow.Payments.Add(payment);

                    parentInvoice.PaidAmount += remainingDebt;
                    parentInvoice.RemainingAmount = 0;
                    _uow.Invoices.Update(parentInvoice);
                }
                else
                {
                    parentInvoice.RemainingAmount -= returnAmount;
                    _uow.Invoices.Update(parentInvoice);
                }
            }
        }
    }
}
