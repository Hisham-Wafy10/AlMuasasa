using AlMuasasa.Application.Features.Invoices;
using AlMuasasa.Domain.Common;
using AlMuasasa.Domain.Entities;
using AlMuasasa.Domain.Interfaces;


public class InvoiceFinalizeService : IInvoiceFinalizeService
{
    private readonly IUnitOfWork _uow;

    public InvoiceFinalizeService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<bool> FinalizeAsync(FinalizeInvoiceDto request, CancellationToken cancellationToken = default)
    {
        await _uow.BeginTransactionAsync(cancellationToken);

        try
        {
            // 1. جلب الفاتورة 
            var invoice = await _uow.Invoices.GetByIdAsync(request.InvoiceId, cancellationToken);
            if (invoice is null)
                throw new InvalidOperationException("الفاتورة غير موجودة.");

            if (invoice.Status != InvoiceStatus.Draft)
                throw new InvalidOperationException("الفاتورة ليست مسودة.");

            // 2. الحل: تأمين جلب الأصناف بدون تكرار في الـ Context
            // إذا كانت الـ Items فاضية، بنجيبها من الداتابيز مباشرة ونساويها بالـ Collection بدون عمل Add يدوياً يسبب مضاعفة
            if (invoice.Items == null || !invoice.Items.Any())
            {
                var dbItems = await _uow.InvoiceItems.FindAsync(x => x.InvoiceId == invoice.Id, cancellationToken);
                invoice.Items = dbItems.ToList(); // إسناد مباشر للمجموعة المسحوبة
            }

            // تحديث بيانات الفاتورة الأساسية
            invoice.PaidAmount = request.PaidAmount;
            invoice.RemainingAmount = invoice.TotalAmount - invoice.PaidAmount;
            invoice.Status = InvoiceStatus.Finalized;
            invoice.IsPendingPayment = invoice.PaymentType == PaymentType.Credit && invoice.RemainingAmount > 0;
            invoice.UpdatedAt = DateTime.UtcNow;
            _uow.Invoices.Update(invoice);

            var safe = await _uow.StoreSafes
                .FirstOrDefaultAsync(s => s.IsActive, cancellationToken);
            if (safe is null)
                throw new InvalidOperationException("لا توجد خزنة نشطة.");

            // توجيه العملية حسب نوع الفاتورة
            if (invoice.Type == InvoiceType.Sales)
            {
                await HandleSalesFinalize(invoice, request.PaidAmount, safe, cancellationToken);
            }
            else if (invoice.Type == InvoiceType.Purchase)
            {
                await HandlePurchaseFinalize(invoice, request.PaidAmount, safe, cancellationToken);
            }
            else if (invoice.Type == InvoiceType.Return)
            {
                await HandleReturnFinalize(invoice, request.PaidAmount, safe, cancellationToken);
            }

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
    private async Task HandleSalesFinalize(
        Invoice invoice,
        decimal paidAmount,
        StoreSafe safe,
        CancellationToken cancellationToken)
    {
        // 1. التأثير على المخزون (سحب)
        foreach (var item in invoice.Items)
        {
            if (item.ProductId is null) continue;

            var product = await _uow.Products
                .GetByIdAsync(item.ProductId.Value, cancellationToken);
            if (product is null) continue;

            var previousQty = product.StockQuantity;
            product.StockQuantity -= item.Quantity;
            _uow.Products.Update(product);

            var movement = new StockMovement
            {
                ProductId = product.Id,
                MovementType = "OUT",
                Quantity = item.Quantity,
                PreviousQuantity = previousQty,
                NewQuantity = product.StockQuantity,
                ReferenceType = "SalesInvoice",
                ReferenceId = invoice.Id,
                Notes = $"تحويل مسودة لنهائية - فاتورة مبيعات",
                MovementDate = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            _uow.StockMovements.Add(movement);
        }

        // 2. التأثير على الخزنة والعميل
        if (invoice.PaymentType == PaymentType.Cash)
        {
            safe.CurrentBalance += invoice.TotalAmount;
            _uow.StoreSafes.Update(safe);

            var payment = new Payment
            {
                InvoiceId = invoice.Id,
                // إذا كان CustomerId غير موجود (عميل نقدي/طيار)، نتركه فارغاً أو نمرر 0 حسب تصميم الداتابيز عندك
                CustomerId = invoice.CustomerId,
                Amount = invoice.TotalAmount,
                PaymentDate = DateTime.UtcNow,
                PaymentMethod = "Cash",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            _uow.Payments.Add(payment);
        }
        else if (invoice.PaymentType == PaymentType.Credit)
        {
            // الدفع الآجل يتطلب عميل مسجل
            if (invoice.CustomerId is null)
                throw new InvalidOperationException("لا يمكن عمل فاتورة آجلة بدون تحديد العميل.");

            var customer = await _uow.Customers.GetByIdAsync(invoice.CustomerId.Value, cancellationToken);
            if (customer is null)
                throw new InvalidOperationException("العميل غير موجود.");

            if (paidAmount > 0)
            {
                safe.CurrentBalance += paidAmount;
                _uow.StoreSafes.Update(safe);

                var payment = new Payment
                {
                    InvoiceId = invoice.Id,
                    CustomerId = invoice.CustomerId.Value,
                    Amount = paidAmount,
                    PaymentDate = DateTime.UtcNow,
                    PaymentMethod = "Cash",
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                _uow.Payments.Add(payment);
            }

            var remainingDebt = invoice.TotalAmount - paidAmount;
            if (remainingDebt > 0)
            {
                customer.CurrentDebt += remainingDebt;
                _uow.Customers.Update(customer);
            }
        }
    }

    private async Task HandlePurchaseFinalize(
        Invoice invoice,
        decimal paidAmount,
        StoreSafe safe,
        CancellationToken cancellationToken)
    {
        // 1. التأثير على المخزون (إضافة)
        foreach (var item in invoice.Items)
        {
            if (item.ProductId is null) continue;

            var product = await _uow.Products
                .GetByIdAsync(item.ProductId.Value, cancellationToken);
            if (product is null) continue;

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
                Notes = $"تحويل مسودة لنهائية - فاتورة مشتريات",
                MovementDate = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            _uow.StockMovements.Add(movement);
        }

        // 2. التأثير على الخزنة والمورد
        if (invoice.PaymentType == PaymentType.Cash)
        {
            if (safe.CurrentBalance < invoice.TotalAmount)
                throw new InvalidOperationException("رصيد الخزنة غير كافٍ لإتمام عملية الشراء.");

            safe.CurrentBalance -= invoice.TotalAmount;
            _uow.StoreSafes.Update(safe);

            var payment = new Payment
            {
                InvoiceId = invoice.Id,
                SupplierId = invoice.SupplierId,
                Amount = invoice.TotalAmount,
                PaymentDate = DateTime.UtcNow,
                PaymentMethod = "Cash",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            _uow.Payments.Add(payment);
        }
        else if (invoice.PaymentType == PaymentType.Credit)
        {
            if (invoice.SupplierId is null)
                throw new InvalidOperationException("لا يمكن عمل فاتورة مشتريات آجلة بدون تحديد المورد.");

            if (paidAmount > 0)
            {
                if (safe.CurrentBalance < paidAmount)
                    throw new InvalidOperationException("رصيد الخزنة غير كافٍ لدفع المقدم.");

                safe.CurrentBalance -= paidAmount;
                _uow.StoreSafes.Update(safe);

                var payment = new Payment
                {
                    InvoiceId = invoice.Id,
                    SupplierId = invoice.SupplierId.Value,
                    Amount = paidAmount,
                    PaymentDate = DateTime.UtcNow,
                    PaymentMethod = "Cash",
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                _uow.Payments.Add(payment);
            }

            var remainingDebt = invoice.TotalAmount - paidAmount;
            if (remainingDebt > 0)
            {
                var supplier = await _uow.Suppliers
                    .GetByIdAsync(invoice.SupplierId.Value, cancellationToken);

                if (supplier is not null)
                {
                    // تحديث مديونية المورد
                    supplier.CurrentBalance += remainingDebt;
                    _uow.Suppliers.Update(supplier);
                }
            }
        }
    }

    private async Task HandleReturnFinalize(
        Invoice invoice,
        decimal paidAmount,
        StoreSafe safe,
        CancellationToken cancellationToken)
    {
        // بافتراض أن هذا مرتجع مبيعات (العميل يرجع البضاعة ونرد له أمواله)
        // 1. التأثير على المخزون (إرجاع الأصناف للمخزن -> زيادة الكمية)
        foreach (var item in invoice.Items)
        {
            if (item.ProductId is null) continue;

            var product = await _uow.Products
                .GetByIdAsync(item.ProductId.Value, cancellationToken);
            if (product is null) continue;

            var previousQty = product.StockQuantity;
            product.StockQuantity += item.Quantity; // استرداد الكمية
            _uow.Products.Update(product);

            var movement = new StockMovement
            {
                ProductId = product.Id,
                MovementType = "IN",
                Quantity = item.Quantity,
                PreviousQuantity = previousQty,
                NewQuantity = product.StockQuantity,
                ReferenceType = "ReturnInvoice",
                ReferenceId = invoice.Id,
                Notes = $"تحويل مسودة لنهائية - فاتورة مرتجع",
                MovementDate = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            _uow.StockMovements.Add(movement);
        }

        // 2. التأثير على الخزنة والعميل (سحب الأموال من الخزنة لردها للعميل)
        if (invoice.PaymentType == PaymentType.Cash)
        {
            if (safe.CurrentBalance < invoice.TotalAmount)
                throw new InvalidOperationException("رصيد الخزنة غير كافٍ لرد مبلغ المرتجع.");

            safe.CurrentBalance -= invoice.TotalAmount; // سحب لرد المال
            _uow.StoreSafes.Update(safe);

            var payment = new Payment
            {
                InvoiceId = invoice.Id,
                CustomerId = invoice.CustomerId,
                Amount = invoice.TotalAmount, // ممكن تسجلها بالسالب في الداتابيز لو نظامك يتطلب ذلك
                PaymentDate = DateTime.UtcNow,
                PaymentMethod = "Cash Refund",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            _uow.Payments.Add(payment);
        }
        else if (invoice.PaymentType == PaymentType.Credit)
        {
            // إذا كان المرتجع آجل (تخفيض من مديونية العميل)
            if (invoice.CustomerId is null) return;

            var customer = await _uow.Customers.GetByIdAsync(invoice.CustomerId.Value, cancellationToken);
            if (customer is not null)
            {
                // ننقص مديونية العميل بقيمة المرتجع
                customer.CurrentDebt -= invoice.TotalAmount;
                // يفضل إضافة تحقق هنا لضمان أن المديونية لا تصبح بالسالب إن أردت
                if (customer.CurrentDebt < 0) customer.CurrentDebt = 0;

                _uow.Customers.Update(customer);
            }
        }
    }
}