using AlMuasasa.Application.Common.Exceptions;
using AlMuasasa.Application.Common.Interfaces;
using AlMuasasa.Application.Features.Categories.Dto;
using AlMuasasa.Domain.Entities;
using AlMuasasa.Domain.Interfaces;
using System.Linq;

namespace AlMuasasa.Application.Features.Categories
{
    public class CategoryService : ICategoryService
    {
        private const int MaxCategoryLevels = 3;
        private readonly IUnitOfWork _uow;

        public CategoryService(IUnitOfWork uow)
        {
            _uow = uow;
        }

        public async Task<List<CategoryTreeNodeDto>> GetTreeAsync(int? parentId, CancellationToken cancellationToken = default)
        {
            var categories = await _uow.Categories.FindAsync(c => c.ParentCategoryId == parentId && c.IsActive, cancellationToken);
            categories = categories.OrderBy(c => c.Name).ToList();

            var result = new List<CategoryTreeNodeDto>();
            foreach (var cat in categories)
            {
                var children = await _uow.Categories.FindAsync(c => c.ParentCategoryId == cat.Id && c.IsActive, cancellationToken);
                var products = await _uow.Products.FindAsync(p => p.CategoryId == cat.Id && p.IsActive, cancellationToken);

                result.Add(new CategoryTreeNodeDto
                {
                    Id = cat.Id.ToString(),
                    Text = cat.Name,
                    Children = children.Any(),
                    State = new CategoryNodeState { Opened = false, Selected = false },
                    Data = new CategoryNodeData
                    {
                        Level = cat.Level,
                        Path = cat.Path,
                        HasProducts = products.Any()
                    }
                });
            }

            return result;
        }

        public async Task<List<CategoryFlatDto>> GetFlatAsync(int? id, CancellationToken cancellationToken = default)
        {
            var categories = await _uow.Categories.FindAsync(c => c.IsActive, cancellationToken);
            categories = categories.OrderBy(c => c.Path).ToList();

            return categories.Select(c => new CategoryFlatDto
            {
                Id = c.Id.ToString(),
                Text = c.Path,
                Level = c.Level,
                HasChildren = categories.Any(x => x.ParentCategoryId == c.Id)
            }).ToList();
        }

        public async Task<List<ProductListItemVm>> GetProductsAsync(int categoryId, CancellationToken cancellationToken = default)
        {
            var products = await _uow.Products.FindAsync(p => p.CategoryId == categoryId && p.IsActive, cancellationToken);
            var category = await _uow.Categories.GetByIdAsync(categoryId, cancellationToken);

            return products.Select(p => new ProductListItemVm
            {
                Id = p.Id,
                Name = p.Name,
                Code = p.Id.ToString(),
                Price = p.StandardListPrice,
                StockQuantity = p.StockQuantity,
                CategoryName = category?.Name,
                CategoryId = p.CategoryId,
                IsActive = p.IsActive
            }).ToList();
        }

        public async Task<int> CreateAsync(string name, string? description, int? parentCategoryId, CancellationToken cancellationToken = default)
        {
            // 1. Validation & Logic
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("اسم التصنيف مطلوب.");

            var (level, path) = await CalculateLevelAndPathAsync(parentCategoryId, name, cancellationToken);

            if (level > MaxCategoryLevels)
                throw new InvalidOperationException($"لا يمكن إنشاء تصنيف في المستوى {level}. الحد الأقصى هو {MaxCategoryLevels} مستويات.");

            var existingCategories = await _uow.Categories.FindAsync(c => c.Name == name && c.ParentCategoryId == parentCategoryId && c.IsActive, cancellationToken);
            if (existingCategories.Any())
                throw new InvalidOperationException($"يوجد تصنيف بنفس الاسم تحت هذا المستوى: {name}");

            // 2. Data Preparation
            var category = new Category
            {
                Name = name,
                Path = path,
                Level = level,
                Description = description,
                ParentCategoryId = parentCategoryId,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            // 3. Execution
            _uow.Categories.Add(category);
            await _uow.SaveChangesAsync(cancellationToken);

            return category.Id;
        }

        public async Task UpdateAsync(int id, string name, string? description, int? parentCategoryId, CancellationToken cancellationToken = default)
        {
            var category = await _uow.Categories.GetByIdAsync(id, cancellationToken);
            if (category == null || !category.IsActive)
                throw new NotFoundException(nameof(Category), id);

            // 1. Validation & Logic
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("اسم التصنيف مطلوب.");

            if (parentCategoryId.HasValue)
            {
                var isCyclic = await IsCyclicAsync(parentCategoryId.Value, id, cancellationToken);
                if (isCyclic)
                    throw new InvalidOperationException("لا يمكن نقل التصنيف تحت أحد أبنائه");
            }

            var (newLevel, newPath) = await CalculateLevelAndPathAsync(parentCategoryId, name, cancellationToken);

            if (newLevel > MaxCategoryLevels)
                throw new InvalidOperationException($"لا يمكن نقل التصنيف إلى المستوى {newLevel}. الحد الأقصى هو {MaxCategoryLevels}");

            var existingCategories = await _uow.Categories.FindAsync(c => c.Name == name && c.ParentCategoryId == parentCategoryId && c.IsActive && c.Id != id, cancellationToken);
            if (existingCategories.Any())
                throw new InvalidOperationException($"يوجد تصنيف بنفس الاسم تحت هذا المستوى: {name}");

            // 2. Data Preparation
            category.Name = name;
            category.Description = description;
            category.UpdatedAt = DateTime.UtcNow;

            var parentChanged = category.ParentCategoryId != parentCategoryId;
            if (parentChanged || category.Path != newPath)
            {
                category.ParentCategoryId = parentCategoryId;
                category.Path = newPath;
                category.Level = newLevel;
            }

            // 3. Execution
            _uow.Categories.Update(category);
            await _uow.SaveChangesAsync(cancellationToken);
        }

        public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var category = await _uow.Categories.GetByIdAsync(id, cancellationToken);
            if (category == null)
                throw new NotFoundException(nameof(Category), id);

            var subCategories = await _uow.Categories.FindAsync(c => c.ParentCategoryId == id, cancellationToken);
            if (subCategories.Any())
                throw new InvalidOperationException("لا يمكن حذف التصنيف لوجود تصنيفات فرعية تابعة له.");

            var products = await _uow.Products.FindAsync(p => p.CategoryId == id, cancellationToken);
            if (products.Any())
                throw new InvalidOperationException("لا يمكن حذف التصنيف لوجود منتجات تابعة له.");

            // Soft Delete
            category.IsActive = false;
            category.UpdatedAt = DateTime.UtcNow;

            _uow.Categories.Update(category);
            await _uow.SaveChangesAsync(cancellationToken);
        }

        // Helpers
        private async Task<(int Level, string Path)> CalculateLevelAndPathAsync(int? parentCategoryId, string currentName, CancellationToken cancellationToken)
        {
            if (!parentCategoryId.HasValue)
            {
                return (Level: 1, Path: currentName.Trim());
            }

            var parent = await _uow.Categories.GetByIdAsync(parentCategoryId.Value, cancellationToken);
            if (parent == null || !parent.IsActive)
            {
                throw new NotFoundException(nameof(Category), parentCategoryId.Value);
            }

            if (parent.Level >= MaxCategoryLevels)
                throw new InvalidOperationException($"لا يمكن إضافة تصنيفات تحت المستوى {MaxCategoryLevels}");

            return (parent.Level + 1, $"{parent.Path} / {currentName}");
        }

        private async Task<bool> IsCyclicAsync(int candidateParentId, int categoryId, CancellationToken cancellationToken)
        {
            var currentId = candidateParentId;
            while (true)
            {
                if (currentId == categoryId) return true;

                var parentCategory = await _uow.Categories.GetByIdAsync(currentId, cancellationToken);
                if (parentCategory == null || !parentCategory.ParentCategoryId.HasValue) return false;

                currentId = parentCategory.ParentCategoryId.Value;
            }
        }
    }
}