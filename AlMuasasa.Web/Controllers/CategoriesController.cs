using AlMuasasa.Application.Features.Categories;
using AlMuasasa.Application.Features.Categories.Dto;
using Microsoft.AspNetCore.Mvc;

namespace AlMuasasa.Web.Controllers
{
    public class CategoriesController : BaseController
    {
        private readonly ICategoryService _categoryService;
        private readonly ILogger<CategoriesController> _logger;

        public CategoriesController(ICategoryService categoryService, ILogger<CategoriesController> logger)
        {
            _categoryService = categoryService;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> GetCategoryTree([FromQuery] int? parentId)
        {
            var nodes = await _categoryService.GetTreeAsync(parentId);
            return Ok(nodes);
        }

        [HttpGet]
        public async Task<IActionResult> GetFlatCategories([FromQuery] int? id)
        {
            var result = await _categoryService.GetFlatAsync(id);
            return Ok(result);
        }

        [HttpGet]
        public async Task<IActionResult> GetCategoryProducts(int id)
        {
            var products = await _categoryService.GetProductsAsync(id);
            return Ok(new { success = true, products });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([FromBody] CreateCategoryRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, errors = GetModelErrors() });

            try
            {
                var newId = await _categoryService.CreateAsync(request.Name, request.Description, request.ParentCategoryId);
                return Ok(new { success = true, id = newId, message = "تم إضافة التصنيف بنجاح" });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating category");
                return StatusCode(500, new { success = false, message = "حدث خطأ أثناء الإنشاء" });
            }
        }

        [HttpPut("Categories/Update/{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateCategoryRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, errors = GetModelErrors() });

            try
            {
                await _categoryService.UpdateAsync(id, request.Name, request.Description, request.ParentCategoryId);
                return Ok(new { success = true, message = "تم تعديل التصنيف بنجاح" });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating category {Id}", id);
                return StatusCode(500, new { success = false, message = "حدث خطأ أثناء التعديل" });
            }
        }

        [HttpDelete("Categories/Delete/{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                await _categoryService.DeleteAsync(id);
                return Ok(new { success = true, message = "تم حذف التصنيف بنجاح" });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting category {Id}", id);
                return StatusCode(500, new { success = false, message = "حدث خطأ أثناء الحذف" });
            }
        }

        private Dictionary<string, string[]> GetModelErrors()
            => ModelState
                .Where(x => x.Value?.Errors.Count > 0)
                .ToDictionary(
                    k => k.Key,
                    v => v.Value!.Errors.Select(e => e.ErrorMessage).ToArray());
    }

    public class CreateCategoryRequest
    {
        public string Name { get; set; } = null!;
        public string? Description { get; set; }
        public int? ParentCategoryId { get; set; }
    }

    public class UpdateCategoryRequest
    {
        public string Name { get; set; } = null!;
        public string? Description { get; set; }
        public int? ParentCategoryId { get; set; }
    }
}
