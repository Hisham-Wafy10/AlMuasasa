using AlMuasasa.Application.Features.Invoices.DTOs;
using AlMuasasa.Domain.Common;
using AlMuasasa.Domain.Entities;
using AlMuasasa.Domain.Interfaces;

namespace AlMuasasa.Application.Features.Invoices.ReturnInvoice
{
    public class ProcessInvoiceReturnCommandHandler : IReturnInvoiceService
    {
        private readonly IUnitOfWork _uow;

        public ProcessInvoiceReturnCommandHandler(IUnitOfWork uow)
        {
            _uow = uow;
        }

        public async Task<int> CreateAsync(CreateReturnInvoiceDto request, CancellationToken cancellationToken = default)
        {
            // Validate request
            if (!request.ParentInvoiceId.HasValue)
                throw new InvalidOperationException("يجب تحديد الفاتورة الأصلية لإنشاء فاتورة مرتجع.");

            // Get parent invoice
            var parentInvoice = await _uow.Invoices.GetByIdAsync(request.ParentInvoiceId.Value, cancellationToken);
            if (parentInvoice is null)
                throw new InvalidOperationException($"الفاتورة الأصلية برقم التعريف {request.ParentInvoiceId.Value} غير موجودة.");

            // Validate parent invoice is finalized
            if (parentInvoice.Status != InvoiceStatus.Finalized)
                throw new InvalidOperationException(
                    $"لا يمكن إنشاء مرتجع لفاتورة غير مؤكدة. حالة الفاتورة الحالية: {parentInvoice.Status}");

            // Validate parent invoice is not already a return
            if (parentInvoice.Type == InvoiceType.Return)
                throw new InvalidOperationException("لا يمكن إنشاء فاتورة مرتجع على فاتورة مرتجع أخرى. يرجى اختيار فاتورة أصلية (مبيعات أو مشتريات).");

            // Begin transaction
            await _uow.BeginTransactionAsync(cancellationToken);

            try
            {
                // Determine contact IDs based on parent invoice type
                int? customerId = null;
                int? supplierId = null;

                if (parentInvoice.Type == InvoiceType.Sales)
                    customerId = parentInvoice.CustomerId;
                else if (parentInvoice.Type == InvoiceType.Purchase)
                    supplierId = parentInvoice.SupplierId;

                // Create return invoice
                var returnInvoice = new Invoice
                {
                    ParentInvoiceId = parentInvoice.Id,
                    CustomerId = customerId,
                    SupplierId = supplierId,
                    Type = InvoiceType.Return,
                    Status = InvoiceStatus.Finalized, // Always finalized immediately
                    PaymentType = PaymentType.Cash,   // Always cash
                    InvoiceDate = DateTime.UtcNow,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                // Add return invoice items
                foreach (var item in request.Items)
                {
                    // Validate return quantity
                    await ValidateReturnQuantityAsync(parentInvoice.Id, item, cancellationToken);

                    // Create invoice item for return
                    var returnItem = new InvoiceItem
                    {
                        InvoiceId = returnInvoice.Id, // Will be set after saving
                        ProductId = item.ProductId,
                        Description = $"[مرتجع] {item.ProductName}",
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        DiscountPercentage = item.DiscountPct,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };

                    returnInvoice.Items.Add(returnItem);
                }

                // Calculate totals for return invoice
                returnInvoice.SubTotal = returnInvoice.Items.Sum(i => i.TotalPrice);
                returnInvoice.TotalAmount = returnInvoice.SubTotal; // Simplified, no tax/discount for now
                returnInvoice.PaidAmount = 0; // Will be handled through treasury adjustments
                returnInvoice.RemainingAmount = returnInvoice.TotalAmount;

                // Add return invoice to context
                _uow.Invoices.Add(returnInvoice);
                await _uow.SaveChangesAsync(cancellationToken); // Save to get InvoiceId

                // Now update invoice items with correct InvoiceId
                foreach (var item in returnInvoice.Items)
                {
                    item.InvoiceId = returnInvoice.Id;
                }

                // Process stock movements
                await ProcessStockMovementsAsync(returnInvoice, parentInvoice, cancellationToken);

                // Process financials (treasury and debt settlement)
                await ProcessFinancialsAsync(returnInvoice, parentInvoice, cancellationToken);

                // Update parent invoice return status
                await UpdateParentReturnStatusAsync(parentInvoice, request.Items, cancellationToken);

                // Commit transaction
                await _uow.CommitTransactionAsync(cancellationToken);

                return returnInvoice.Id;
            }
            catch (Exception)
            {
                await _uow.RollbackTransactionAsync(cancellationToken);
                throw;
            }
        }

        private async Task ValidateReturnQuantityAsync(
            int parentInvoiceId,
            InvoiceItemDto returnItem,
            CancellationToken cancellationToken)
        {
            // Get original item from parent invoice
            var originalItems = await _uow.InvoiceItems.FindAsync(
                x => x.InvoiceId == parentInvoiceId && x.ProductId == returnItem.ProductId,
                cancellationToken);
            var originalItem = originalItems.FirstOrDefault();

            if (originalItem is null)
                throw new InvalidOperationException($"المنتج '{returnItem.ProductName}' غير موجود في الفاتورة الأصلية.");

            // Calculate already returned quantity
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
                throw new InvalidOperationException(
                    $"تم إرجاع الكمية كاملة من المنتج '{returnItem.ProductName}' مسبقاً. لا يمكن عمل مرتجع جديد لهذا الصنف.");

            if (returnItem.Quantity > availableToReturn)
                throw new InvalidOperationException(
                    $"الكمية المطلوب إرجاعها ({returnItem.Quantity}) أكبر من المتاح ({availableToReturn}). " +
                    $"الكمية الأصلية: {originalItem.Quantity} | تم إرجاعها سابقاً: {alreadyReturnedQty}");
        }

        private async Task ProcessStockMovementsAsync(
            Invoice returnInvoice,
            Invoice parentInvoice,
            CancellationToken cancellationToken)
        {
            foreach (var item in returnInvoice.Items)
            {
                if (item.ProductId is null) continue;

                // Get product
                var product = await _uow.Products.GetByIdAsync(item.ProductId.Value, cancellationToken);
                if (product is null)
                    throw new InvalidOperationException($"لم يتم العثور على المنتج برقم التعريف: {item.ProductId}");

                var previousQty = product.StockQuantity;

                // Determine stock movement direction based on parent invoice type
                bool isStockIn = parentInvoice.Type switch
                {
                    InvoiceType.Sales => true,  // Sales return: add stock
                    InvoiceType.Purchase => false, // Purchase return: remove stock
                    _ => throw new InvalidOperationException($"نوع الفاتورة '{parentInvoice.Type}' غير مدعوم للمرتجعات.")
                };

                // Update stock quantity
                if (isStockIn)
                {
                    product.StockQuantity += item.Quantity;
                }
                else
                {
                    if (product.StockQuantity < item.Quantity)
                        throw new InvalidOperationException(
                            $"الكمية المتاحة من المنتج '{product.Name}' غير كافية للمرتجع. " +
                            $"المتوفر: {product.StockQuantity}, المطلوب: {item.Quantity}");

                    product.StockQuantity -= item.Quantity;
                }

                // Update product
                _uow.Products.Update(product);

                // Create stock movement record
                var movement = new StockMovement
                {
                    ProductId = product.Id,
                    MovementType = isStockIn ? "IN" : "OUT",
                    Quantity = item.Quantity,
                    PreviousQuantity = previousQty,
                    NewQuantity = product.StockQuantity,
                    ReferenceType = "ReturnInvoice",
                    ReferenceId = returnInvoice.Id,
                    Notes = $"مرتجع {(isStockIn ? "وارد" : "صارف")}",
                    MovementDate = DateTime.UtcNow,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                _uow.StockMovements.Add(movement);
            }
        }

        private async Task ProcessFinancialsAsync(
            Invoice returnInvoice,
            Invoice parentInvoice,
            CancellationToken cancellationToken)
        {
            // Get active store safe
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
                // Cash invoice return
                if (parentInvoice.Type == InvoiceType.Sales)
                {
                    // Sales return: customer returning goods -> we give them money back
                    storeSafe.CurrentBalance -= returnAmount;
                }
                else if (parentInvoice.Type == InvoiceType.Purchase)
                {
                    // Purchase return: returning goods to supplier -> we get money back from supplier
                    storeSafe.CurrentBalance += returnAmount;
                }
            }
            else if (parentInvoice.PaymentType == PaymentType.Credit)
            {
                // Credit invoice return
                if (returnAmount > remainingDebt)
                {
                    // Return amount exceeds remaining debt - settle excess in cash
                    decimal excessAmount = returnAmount - remainingDebt;

                    // For sales return: we owe customer money (excess) -> withdraw from safe
                    // For purchase return: supplier owes us money (excess) -> deposit to safe
                    decimal depositChange = parentInvoice.Type == InvoiceType.Sales ? -excessAmount : excessAmount;
                    storeSafe.CurrentBalance += depositChange;

                    // Create payment for the portion that settles the invoice debt
                    var payment = new Payment
                    {
                        InvoiceId = parentInvoice.Type == InvoiceType.Purchase ? returnInvoice.Id : parentInvoice.Id,
                        CustomerId = parentInvoice.Type == InvoiceType.Sales ? parentInvoice.CustomerId : null,
                        SupplierId = parentInvoice.Type == InvoiceType.Purchase ? parentInvoice.SupplierId : null,
                        Amount = remainingDebt,
                        PaymentDate = DateTime.UtcNow,
                        PaymentMethod = "Cash",
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };

                    _uow.Payments.Add(payment);

                    // Update parent invoice: debt is now fully settled
                    parentInvoice.PaidAmount += remainingDebt;
                    parentInvoice.RemainingAmount = 0;
                }
                else
                {
                    // Return amount is less than or equal to remaining debt - just reduce debt
                    parentInvoice.RemainingAmount -= returnAmount;
                }
            }

            // Update entities
            _uow.StoreSafes.Update(storeSafe);
            _uow.Invoices.Update(parentInvoice);
        }

        private async Task UpdateParentReturnStatusAsync(
            Invoice parentInvoice,
            List<InvoiceItemDto> currentReturnItems,
            CancellationToken cancellationToken)
        {
            // Create dictionary of current return quantities by product ID
            var currentReturnDict = currentReturnItems.ToDictionary(i => i.ProductId, i => i.Quantity);
            bool isFullReturn = true;

            // Check each item in parent invoice
            foreach (var originalItem in parentInvoice.Items)
            {
                if (!originalItem.ProductId.HasValue) continue;

                // Get total returned quantity for this product
                var prevReturned = await _uow.InvoiceItems.FindAsync(
                    x => x.ProductId == originalItem.ProductId &&
                         x.Invoice.ParentInvoiceId == parentInvoice.Id &&
                         x.Invoice.Type == InvoiceType.Return &&
                         x.Invoice.Status == InvoiceStatus.Finalized,
                    cancellationToken);

                decimal totalReturned = prevReturned.Sum(x => x.Quantity);

                // Add current return quantity if applicable
                if (currentReturnDict.TryGetValue(originalItem.ProductId.Value, out var currentQty))
                {
                    totalReturned += currentQty;
                }

                // Check if fully returned
                if (totalReturned < originalItem.Quantity)
                {
                    isFullReturn = false;
                    break;
                }
            }

            // Update parent invoice return status
            parentInvoice.ReturnedType = isFullReturn ? ReturnedType.Fully : ReturnedType.Partially;
            _uow.Invoices.Update(parentInvoice);
        }
    }
}
