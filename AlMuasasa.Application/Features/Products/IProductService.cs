using AlMuasasa.Application.Common;
using AlMuasasa.Application.Features.Products.DTOs;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AlMuasasa.Application.Features.Products
{
    public interface IProductService
    {
        Task<PaginatedResult<ProductDto>> GetAllAsync(int pageNumber, int pageSize, string? searchTerm, int? categoryId, bool? isActive, bool? isLowStock, string? sortBy, bool isDescending, CancellationToken cancellationToken = default);
        Task<ProductDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task<List<ProductSummaryDto>> GetByCategoryAsync(int categoryId, CancellationToken cancellationToken = default);
        Task<BulkPriceUpdateDto> GetBulkPriceUpdateAsync(int categoryId, int targetField, CancellationToken cancellationToken = default);
        Task<int> ApplyBulkPriceUpdateAsync(int categoryId, int targetField, IReadOnlyCollection<BulkPriceUpdateValueDto> items, CancellationToken cancellationToken = default);
        Task<int> CreateAsync(string name, string? description, decimal standardListPrice, decimal purchaseDiscountPercent, decimal salesDiscountPercent, decimal stockQuantity, decimal minStockLevel, string? unit, int categoryId, bool isActive, CancellationToken cancellationToken = default);
        Task UpdateAsync(int id, string name, string? description, decimal standardListPrice, decimal purchaseDiscountPercent, decimal salesDiscountPercent, decimal stockQuantity, decimal minStockLevel, string unit, int categoryId, bool isActive, CancellationToken cancellationToken = default);
        Task DeleteAsync(int id, bool permanent, CancellationToken cancellationToken = default);
    }
}
