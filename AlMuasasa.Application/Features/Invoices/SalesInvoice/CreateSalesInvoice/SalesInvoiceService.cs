using AlMuasasa.Domain.Common;
using AlMuasasa.Domain.Entities;
using AlMuasasa.Domain.Interfaces;

namespace AlMuasasa.Application.Features.Invoices.SalesInvoice.CreateSalesInvoice
{
    

    public class SalesInvoiceService : ISalesInvoiceService
    {
        private readonly IUnitOfWork _uow;

        public SalesInvoiceService(IUnitOfWork uow)
        {
            _uow = uow;
        }

        public async Task<int> CreateAsync(CreateSalesInvoiceDto request, CancellationToken cancellationToken = default)
        {
            await _uow.BeginTransactionAsync(cancellationToken);

            try
            {
                var customerId = await GetOrCreateCustomerAsync(request, cancellationToken);

                // تعبئة البيانات مباشرة بدون استخدام Factory Methods (Invoice.Create) للـ DDD
                var invoice = new Invoice
                {
                    CustomerId = customerId,
                    Type = InvoiceType.Sales,
                    Status = InvoiceStatus.Draft,
                    PaymentType = (PaymentType)request.PaymentType,
                    DueDate = DateTime.UtcNow.AddDays(30),
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    Items = new List<InvoiceItem>(),
                    Payments = new List<Payment>()
                };

                decimal calculatedTotal = 0;
                foreach (var item in request.Items)
                {
                    var lineTotal = item.Quantity * item.UnitPrice * (1 - (item.DiscountPct / 100));
                    calculatedTotal += lineTotal;

                    invoice.Items.Add(new InvoiceItem
                    {
                        ProductId = item.ProductId,
                        Description = item.ProductName,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        DiscountPercentage = item.DiscountPct,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });
                }

                invoice.TotalAmount = calculatedTotal;

                if (request.Status == InvoiceStatus.Finalized)
                {
                    invoice.PaidAmount = request.PaidAmount;
                    invoice.RemainingAmount = invoice.TotalAmount - invoice.PaidAmount;
                    invoice.Status = InvoiceStatus.Finalized;
                    invoice.IsPendingPayment = invoice.PaymentType == PaymentType.Credit && invoice.RemainingAmount > 0;
                    invoice.UpdatedAt = DateTime.UtcNow;
                }

                _uow.Invoices.Add(invoice);

                if (request.Status == InvoiceStatus.Finalized)
                {
                    await DeductStockAsync(invoice, cancellationToken);
                    await ProcessPaymentAndDebtAsync(invoice, customerId, request, cancellationToken);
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

        private async Task ProcessPaymentAndDebtAsync(Invoice invoice, int? customerId, CreateSalesInvoiceDto request, CancellationToken cancellationToken)
        {
            var safe = await _uow.StoreSafes.FirstOrDefaultAsync(s => s.IsActive, cancellationToken);
            if (safe is null)
                throw new InvalidOperationException("لا توجد خزنة نشطة في النظام. يرجى تفعيل خزنة أولاً.");

            var activeShift = await _uow.SafeShifts.FirstOrDefaultAsync(s => s.IsActive, cancellationToken);
            var paymentType = (PaymentType)request.PaymentType;

            if (paymentType == PaymentType.Cash)
            {
                safe.CurrentBalance += invoice.TotalAmount;
                _uow.StoreSafes.Update(safe);

                activeShift?.RecordTransaction(invoice.TotalAmount);

                if (customerId.HasValue)
                {
                    var payment = new Payment
                    {
                        CustomerId = customerId.Value,
                        Amount = invoice.TotalAmount,
                        PaymentDate = DateTime.UtcNow,
                        PaymentMethod = "Cash",
                        Notes = "سداد نقدي فاتورة مبيعات",
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };
                    invoice.Payments.Add(payment);
                }
            }
            else if (paymentType == PaymentType.Credit)
            {
                if (!customerId.HasValue) throw new InvalidOperationException("العميل مطلوب للبيع الآجل.");

                var customer = await _uow.Customers.GetByIdAsync(customerId.Value, cancellationToken);

                if (request.PaidAmount > 0)
                {
                    safe.CurrentBalance += request.PaidAmount;
                    _uow.StoreSafes.Update(safe);

                    activeShift?.RecordTransaction(request.PaidAmount);

                    var payment = new Payment
                    {
                        CustomerId = customerId.Value,
                        Amount = request.PaidAmount,
                        PaymentDate = DateTime.UtcNow,
                        PaymentMethod = "Cash",
                        Notes = "دفعة مقدمة فاتورة مبيعات",
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };
                    invoice.Payments.Add(payment);
                }

                var remainingDebt = invoice.TotalAmount - request.PaidAmount;
                if (remainingDebt > 0 && customer != null)
                {
                    customer.CurrentDebt += remainingDebt;
                    _uow.Customers.Update(customer);
                }
            }
        }

        private async Task<int?> GetOrCreateCustomerAsync(CreateSalesInvoiceDto request, CancellationToken cancellationToken)
        {
            if (request.PaymentType == PaymentType.Credit && string.IsNullOrWhiteSpace(request.CustomerName))
            {
                throw new InvalidOperationException("يجب إدخال اسم العميل في حالة الدفع الآجل.");
            }

            if (string.IsNullOrWhiteSpace(request.CustomerName) && string.IsNullOrWhiteSpace(request.CustomerPhone))
            {
                return null;
            }

            var customersList = await _uow.Customers.FindAsync(c =>
                (!string.IsNullOrEmpty(request.CustomerPhone) && c.PhoneNumber == request.CustomerPhone) ||
                (!string.IsNullOrEmpty(request.CustomerName) && c.Name == request.CustomerName),
                cancellationToken);

            var customer = customersList.FirstOrDefault();
            if (customer != null) return customer.Id;

            var newCustomer = new Customer
            {
                Name = string.IsNullOrWhiteSpace(request.CustomerName) ? null : request.CustomerName,
                PhoneNumber = string.IsNullOrWhiteSpace(request.CustomerPhone) ? null : request.CustomerPhone,
                CurrentDebt = 0,
                CreatedAt = DateTime.UtcNow
            };

            _uow.Customers.Add(newCustomer);
            await _uow.SaveChangesAsync(cancellationToken);

            return newCustomer.Id;
        }

        private async Task DeductStockAsync(Invoice invoice, CancellationToken cancellationToken)
        {
            foreach (var item in invoice.Items)
            {
                if (item.ProductId is null) continue;

                var product = await _uow.Products.GetByIdAsync(item.ProductId.Value, cancellationToken);
                if (product is null) throw new InvalidOperationException($"المنتج غير موجود: {item.ProductId}");

                if (product.StockQuantity < item.Quantity)
                    throw new InvalidOperationException($"المخزون غير كافٍ للمنتج: {product.Name}");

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
                    Notes = "فاتورة مبيعات",
                    MovementDate = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };
                _uow.StockMovements.Add(movement);
            }
        }

        public async Task UpdateAsync(int invoiceId, CreateSalesInvoiceDto request, CancellationToken cancellationToken = default)
        {
            await _uow.BeginTransactionAsync(cancellationToken);

            try
            {
                var invoice = await _uow.Invoices.GetByIdAsync(invoiceId, cancellationToken);
                if (invoice is null)
                    throw new InvalidOperationException("الفاتورة غير موجودة.");

                if (invoice.Type != InvoiceType.Sales)
                    throw new InvalidOperationException("هذه العملية مخصصة لفواتير المبيعات فقط.");

                if (invoice.Status == InvoiceStatus.Finalized)
                    throw new InvalidOperationException("لا يمكن تعديل فاتورة نهائية.");

                // تحميل الـ Items الحالية يدويًا (مفيش Include أو Lazy Loading متاحين)
                var existingItems = await _uow.InvoiceItems.FindAsync(i => i.InvoiceId == invoiceId, cancellationToken);

                var customerId = await GetOrCreateCustomerAsync(request, cancellationToken);

                invoice.CustomerId = customerId;
                invoice.PaymentType = (PaymentType)request.PaymentType;
                invoice.UpdatedAt = DateTime.UtcNow;

                // Soft Delete للعناصر القديمة كلها وإعادة بنائها من جديد
                _uow.InvoiceItems.DeleteRange(existingItems);

                var newItems = new List<InvoiceItem>();
                decimal calculatedTotal = 0;
                foreach (var item in request.Items)
                {
                    var lineTotal = item.Quantity * item.UnitPrice * (1 - (item.DiscountPct / 100));
                    calculatedTotal += lineTotal;

                    newItems.Add(new InvoiceItem
                    {
                        InvoiceId = invoice.Id,
                        ProductId = item.ProductId,
                        Description = item.ProductName,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        DiscountPercentage = item.DiscountPct,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    });
                }

                _uow.InvoiceItems.AddRange(newItems);
                invoice.Items = newItems; // عشان DeductStockAsync تلف عليها في نفس العملية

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
                    await DeductStockAsync(invoice, cancellationToken);
                    await ProcessPaymentAndDebtAsync(invoice, customerId, request, cancellationToken);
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


    }
}
