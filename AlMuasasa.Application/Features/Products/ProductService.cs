using AlMuasasa.Application.Common;
using AlMuasasa.Application.Common.Exceptions;
using AlMuasasa.Application.Common.Interfaces;
using AlMuasasa.Application.Features.Products.DTOs;
using AlMuasasa.Domain.Entities;
using AlMuasasa.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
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