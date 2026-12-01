using AlMuasasa.Application.Common;
using AlMuasasa.Application.Common.Exceptions;
using AlMuasasa.Application.Common.Interfaces;
using AlMuasasa.Application.Features.Products.DTOs;
using AlMuasasa.Domain.Entities;
using AlMuasasa.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;

namespace AlMuasasa.Application.Features.Products
{
    public class ProductService : IProductService
    {
        private readonly IUnitOfWork _uow;
        private readonly IApplicationDbContext _context;

        public ProductService(IUnitOfWork uow , IApplicationDbContext context)
        {
            _uow = uow;
            _context = context;
        }

        public async Task<PaginatedResult<ProductDto>> GetAllAsync(int pageNumber, int pageSize, string? searchTerm, int? categoryId, bool? isActive, bool? isLowStock, string? sortBy, bool isDescending, CancellationToken cancellationToken = default)
        {
            // رجعنا استخدام AsNoTracking() مباشرة عشان الفلترة تتم في الداتا بيز
            var query = _context.Products.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var term = searchTerm.ToLower();
                query = query.Where(p => p.Name.ToLower().Contains(term));
            }

            if (categoryId.HasValue)
                query = query.Where(p => p.CategoryId == categoryId.Value);

            if (isActive.HasValue)
                query = query.Where(p => p.IsActive == isActive.Value);

            if (isLowStock == true)
                query = query.Where(p => p.StockQuantity <= p.MinStockLevel);

            query = sortBy?.ToLower() switch
            {
                "name" => isDescending ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name),
                "price" => isDescending ? query.OrderByDescending(p => p.StandardListPrice) : query.OrderBy(p => p.StandardListPrice),
                "stock" => isDescending ? query.OrderByDescending(p => p.StockQuantity) : query.OrderBy(p => p.StockQuantity),
                _ => query.OrderBy(p => p.Name)
            };

            var dtoQuery = query.Select(p => new ProductDto
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                StandardListPrice = p.StandardListPrice,
                PurchaseDiscountPercent = p.PurchaseDiscountPercent,
                SalesDiscountPercent = p.SalesDiscountPercent,
                NetCost = p.StandardListPrice - (p.StandardListPrice * (p.PurchaseDiscountPercent / 100)),
                StockQuantity = p.StockQuantity,
                MinStockLevel = p.MinStockLevel,
                Unit = p.Unit,
                CategoryId = p.CategoryId,
                CategoryName = p.Category != null ? p.Category.Name : "بدون تصنيف",
                IsActive = p.IsActive
            });

            // هنا الـ CreateAsync هتعمل الـ Count والـ Skip والـ Take في الداتا بيز مباشرة وبأعلى كفاءة
            return await PaginatedResult<ProductDto>.CreateAsync(dtoQuery, pageNumber, pageSize);
        }
        public async Task<ProductDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var product = await _uow.Products.GetByIdAsync(id, cancellationToken);
            if (product == null) return null;

            var category = await _uow.Categories.GetByIdAsync(product.CategoryId, cancellationToken);

            return new ProductDto
            {
                Id = product.Id,
                Name = product.Name,
                Description = product.Description,
                PurchaseDiscountPercent = product.PurchaseDiscountPercent,
                SalesDiscountPercent = product.SalesDiscountPercent,
                StandardListPrice = product.StandardListPrice,
                StockQuantity = product.StockQuantity,
                MinStockLevel = product.MinStockLevel,
                Unit = product.Unit,
                CategoryId = product.CategoryId,
                CategoryName = category?.Name,
                IsActive = product.IsActive
            };
        }

        public async Task<List<ProductSummaryDto>> GetByCategoryAsync(int categoryId, CancellationToken cancellationToken = default)
        {
            var products = await _uow.Products.FindAsync(p => p.CategoryId == categoryId && p.IsActive, cancellationToken);
            var category = await _uow.Categories.GetByIdAsync(categoryId, cancellationToken);

            return products.Select(p => new ProductSummaryDto
            {
                Id = p.Id,
                Name = p.Name,
                SalePrice = p.StandardListPrice,
                StockQuantity = p.StockQuantity,
                Unit = p.Unit,
                CategoryName = category?.Name
            }).ToList();
        }

        public async Task<BulkPriceUpdateDto> GetBulkPriceUpdateAsync(
            int categoryId,
            int targetField,
            CancellationToken cancellationToken = default)
        {
            var category = await _context.Categories
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == categoryId && c.IsActive, cancellationToken);
            if (category is null)
                throw new NotFoundException(nameof(Category), categoryId);

            var fieldName = GetPriceFieldName(targetField);
            var categories = await _context.Categories
                .AsNoTracking()
                .Where(c => c.IsActive)
                .Select(c => new CategoryNode(c.Id, c.ParentCategoryId, c.Path))
                .ToListAsync(cancellationToken);
            var categoryIds = GetDescendantCategoryIds(categoryId, categories);
            var categoryPaths = categories.ToDictionary(c => c.Id, c => c.Path);

            var products = await _context.Products
                .AsNoTracking()
                .Where(p => p.IsActive && categoryIds.Contains(p.CategoryId))
                .OrderBy(p => p.Name)
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Unit,
                    p.CategoryId,
                    p.StandardListPrice,
                    p.PurchaseDiscountPercent,
                    p.SalesDiscountPercent
                })
                .ToListAsync(cancellationToken);

            return new BulkPriceUpdateDto
            {
                CategoryId = categoryId,
                TargetField = targetField,
                CategoryPath = category.Path,
                TargetFieldDisplayName = fieldName,
                Items = products.Select(p => new BulkPriceUpdateItemDto
                {
                    ProductId = p.Id,
                    ProductName = p.Name,
                    Unit = p.Unit,
                    CategoryPath = categoryPaths.GetValueOrDefault(p.CategoryId, "بدون تصنيف"),
                    OldValue = GetProductPriceValue(p.StandardListPrice, p.PurchaseDiscountPercent, p.SalesDiscountPercent, targetField)
                }).ToList()
            };
        }

        public async Task<int> ApplyBulkPriceUpdateAsync(
            int categoryId,
            int targetField,
            IReadOnlyCollection<BulkPriceUpdateValueDto> items,
            CancellationToken cancellationToken = default)
        {
            GetPriceFieldName(targetField);
            if (items is null || items.Count == 0)
                throw new InvalidOperationException("أدخل قيمة جديدة لمنتج واحد على الأقل.");

            var values = items.Where(i => i.NewValue.HasValue).ToList();
            if (values.Count == 0)
                throw new InvalidOperationException("أدخل قيمة جديدة لمنتج واحد على الأقل.");
            if (values.Any(i => i.ProductId <= 0) || values.Select(i => i.ProductId).Distinct().Count() != values.Count)
                throw new InvalidOperationException("قائمة المنتجات غير صحيحة أو تحتوي على منتجات مكررة.");

            foreach (var item in values)
            {
                if (item.NewValue < 0 || (targetField != 1 && item.NewValue > 100))
                    throw new InvalidOperationException(targetField == 1
                        ? "السعر يجب أن يكون صفرًا أو أكبر."
                        : "نسبة الخصم يجب أن تكون بين 0 و100.");
            }

            var categoryExists = await _context.Categories
                .AnyAsync(c => c.Id == categoryId && c.IsActive, cancellationToken);
            if (!categoryExists)
                throw new NotFoundException(nameof(Category), categoryId);

            var categories = await _context.Categories
                .AsNoTracking()
                .Where(c => c.IsActive)
                .Select(c => new CategoryNode(c.Id, c.ParentCategoryId, c.Path))
                .ToListAsync(cancellationToken);
            var categoryIds = GetDescendantCategoryIds(categoryId, categories);

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                var productIds = values.Select(i => i.ProductId).ToList();
                var products = await _context.Products
                    .Where(p => p.IsActive && categoryIds.Contains(p.CategoryId) && productIds.Contains(p.Id))
                    .ToListAsync(cancellationToken);

                if (products.Count != values.Count)
                    throw new InvalidOperationException("تغيرت قائمة المنتجات أو يوجد منتج خارج التصنيف المحدد. حدّث الصفحة وحاول مرة أخرى.");

                var valuesByProductId = values.ToDictionary(i => i.ProductId, i => i.NewValue!.Value);
                foreach (var product in products)
                {
                    var newValue = valuesByProductId[product.Id];
                    switch (targetField)
                    {
                        case 1: product.StandardListPrice = newValue; break;
                        case 2: product.PurchaseDiscountPercent = newValue; break;
                        case 3: product.SalesDiscountPercent = newValue; break;
                    }
                    product.UpdatedAt = DateTime.UtcNow;
                }

                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return products.Count;
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        private static string GetPriceFieldName(int targetField) => targetField switch
        {
            1 => "سعر اللستة",
            2 => "خصم الشراء",
            3 => "خصم البيع",
            _ => throw new InvalidOperationException("حقل السعر المطلوب غير صحيح.")
        };

        private static decimal GetProductPriceValue(decimal listPrice, decimal purchaseDiscount, decimal salesDiscount, int targetField) => targetField switch
        {
            1 => listPrice,
            2 => purchaseDiscount,
            3 => salesDiscount,
            _ => throw new InvalidOperationException("حقل السعر المطلوب غير صحيح.")
        };

        private sealed record CategoryNode(int Id, int? ParentCategoryId, string Path);

        private static HashSet<int> GetDescendantCategoryIds(int rootCategoryId, IEnumerable<CategoryNode> categories)
        {
            var categoryInfo = categories.ToList();

            var ids = new HashSet<int> { rootCategoryId };
            var pending = new Queue<int>();
            pending.Enqueue(rootCategoryId);
            while (pending.Count > 0)
            {
                var parentId = pending.Dequeue();
                foreach (var child in categoryInfo.Where(c => c.ParentCategoryId == parentId))
                {
                    if (ids.Add(child.Id))
                        pending.Enqueue(child.Id);
                }
            }

            return ids;
        }

        public async Task<int> CreateAsync(string name, string? description, decimal standardListPrice, decimal purchaseDiscountPercent, decimal salesDiscountPercent, decimal stockQuantity, decimal minStockLevel, string? unit, int categoryId, bool isActive, CancellationToken cancellationToken = default)
        {
            // 1. Validation
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("اسم المنتج مطلوب.");

            if (categoryId != 0)
            {
                var category = await _uow.Categories.GetByIdAsync(categoryId, cancellationToken);
                if (category == null)
                    throw new InvalidOperationException("التصنيف المحدد غير موجود.");
            }

            // 2. Data Preparation
            var product = new Product
            {
                Name = name,
                Description = description,
                StandardListPrice = standardListPrice,
                PurchaseDiscountPercent = purchaseDiscountPercent,
                SalesDiscountPercent = salesDiscountPercent,
                StockQuantity = stockQuantity,
                MinStockLevel = minStockLevel,
                Unit = unit ?? "قطعة",
                CategoryId = categoryId,
                IsActive = isActive,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                StockMovements = new List<StockMovement>()
            };

            if (stockQuantity > 0)
            {
                product.StockMovements.Add(new StockMovement
                {
                    Quantity = stockQuantity,
                    PreviousQuantity = 0,
                    MovementType = "In" , 
                    ReferenceType = "Initial",
                    Notes = "رصيد افتتاحي عند التأسيس",
                    CreatedAt = DateTime.UtcNow
                });
            }

            // 3. Execution
            _uow.Products.Add(product);
            await _uow.SaveChangesAsync(cancellationToken);

            return product.Id;
        }

        public async Task UpdateAsync(int id, string name, string? description, decimal standardListPrice, decimal purchaseDiscountPercent, decimal salesDiscountPercent, decimal stockQuantity, decimal minStockLevel, string unit, int categoryId, bool isActive, CancellationToken cancellationToken = default)
        {
            var product = await _uow.Products.GetByIdAsync(id, cancellationToken);
            if (product == null)
                throw new NotFoundException(nameof(Product), id);

            // 1. Validation
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("اسم المنتج مطلوب.");

            if (categoryId != 0 && categoryId != product.CategoryId)
            {
                var category = await _uow.Categories.GetByIdAsync(categoryId, cancellationToken);
                if (category == null)
                    throw new InvalidOperationException("التصنيف المحدد غير موجود");
            }

            // 2. Data Preparation
            var stockDifference = stockQuantity - product.StockQuantity;

            product.Name = name;
            product.Description = description;
            product.Unit = unit;
            product.StandardListPrice = standardListPrice;
            product.PurchaseDiscountPercent = purchaseDiscountPercent;
            product.SalesDiscountPercent = salesDiscountPercent;
            product.StockQuantity = stockQuantity;
            product.MinStockLevel = minStockLevel;
            product.CategoryId = categoryId;
            product.IsActive = isActive;
            product.UpdatedAt = DateTime.UtcNow;

            if (stockDifference != 0)
            {
                var stockMovement = new StockMovement
                {
                    ProductId = product.Id,
                    Quantity = Math.Abs(stockDifference),
                    PreviousQuantity = product.StockQuantity - stockDifference, // الكمية قبل التعديل
                    MovementType = stockDifference > 0 ? "In" : "Out",
                    ReferenceType = "Adjustment",
                    Notes = stockDifference > 0
                        ? $"تعديل يدوي من شاشة التحديث: إضافة {Math.Abs(stockDifference)} وحدة"
                        : $"تعديل يدوي من شاشة التحديث: خصم {Math.Abs(stockDifference)} وحدة",
                    CreatedAt = DateTime.UtcNow
                };

                _uow.StockMovements.Add(stockMovement);
            }

            // 3. Execution
            _uow.Products.Update(product);
            await _uow.SaveChangesAsync(cancellationToken);
        }

        public async Task DeleteAsync(int id, bool permanent, CancellationToken cancellationToken = default)
        {
            var product = await _uow.Products.GetByIdAsync(id, cancellationToken);
            if (product == null)
                throw new NotFoundException(nameof(Product), id);

            // Check related invoices using UnitOfWork
            var relatedInvoices = await _uow.InvoiceItems.FindAsync(i => i.ProductId == id, cancellationToken);
            var hasRelatedInvoices = relatedInvoices.Any();

            if (hasRelatedInvoices && !permanent)
            {
                throw new InvalidOperationException($"لا يمكن حذف المنتج \"{product.Name}\" لوجود {relatedInvoices.Count()} بند فاتورة مرتبط به. يمكنك تعطيل المنتج بدلاً من حذفه.");
            }

            if (permanent)
            {
                _uow.Products.Delete(product);
            }
            else
            {
                product.IsActive = false;
                product.UpdatedAt = DateTime.UtcNow;
                _uow.Products.Update(product);
            }

            await _uow.SaveChangesAsync(cancellationToken);
        }
    }
}
