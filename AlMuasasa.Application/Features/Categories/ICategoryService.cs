using AlMuasasa.Application.Features.Categories.Dto;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AlMuasasa.Application.Features.Categories
{
    public interface ICategoryService
    {
        Task<List<CategoryTreeNodeDto>> GetTreeAsync(int? parentId, CancellationToken cancellationToken = default);
        Task<List<CategoryFlatDto>> GetFlatAsync(int? id, CancellationToken cancellationToken = default);
        Task<List<ProductListItemVm>> GetProductsAsync(int categoryId, CancellationToken cancellationToken = default);
        Task<int> CreateAsync(string name, string? description, int? parentCategoryId, CancellationToken cancellationToken = default);
        Task UpdateAsync(int id, string name, string? description, int? parentCategoryId, CancellationToken cancellationToken = default);
        Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    }
}
