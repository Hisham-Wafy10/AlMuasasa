using AlMuasasa.Application.Features.Products;
using AlMuasasa.Application.Features.Products.DTOs;
using AlMuasasa.Application.Common.Exceptions;
using AlMuasasa.Web.Models.Products;
using AlMuasasa.Web.ViewModels.Products;
using Microsoft.AspNetCore.Mvc;

namespace AlMuasasa.Web.Controllers
{
    public class ProductsController : BaseController
    {
        private readonly ILogger<ProductsController> _logger;
        private readonly IProductService _productService;

        public ProductsController(ILogger<ProductsController> logger, IProductService productService)
        {
            _logger = logger;
            _productService = productService;
        }

        [HttpGet]
        public async Task<IActionResult> Index([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 20, [FromQuery] string? searchTerm = null, [FromQuery] int? categoryId = null, [FromQuery] bool? isActive = null, [FromQuery] bool? isLowStock = null, [FromQuery] string? sortBy = null, [FromQuery] bool isDescending = false)
        {
            var result = await _productService.GetAllAsync(pageNumber, pageSize, searchTerm, categoryId, isActive, isLowStock, sortBy, isDescending);
            return View(result);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var result = await _productService.GetByIdAsync(id);
            if (result == null)
                return NotFound();
            return View(result);
        }

        [HttpGet]
        public async Task<IActionResult> GetByCategoryId([FromQuery] int categoryId)
        {
            var products = await _productService.GetByCategoryAsync(categoryId);
            return Ok(products);
        }

        [HttpGet]
        public async Task<IActionResult> UpdatePrices(int categoryId, int targetField)
        {
            try
            {
                var result = await _productService.GetBulkPriceUpdateAsync(categoryId, targetField);
                var viewModel = new UpdatePricesViewModel
                {
                    CategoryId = result.CategoryId,
                    TargetField = result.TargetField,
                    CategoryPath = result.CategoryPath,
                    TargetFieldDisplayName = result.TargetFieldDisplayName,
                    Items = result.Items.Select(item => new UpdatePriceItemViewModel
                    {
                        ProductId = item.ProductId,
                        ProductName = item.ProductName,
                        Unit = item.Unit,
                        CategoryPath = item.CategoryPath,
                        OldValue = item.OldValue,
                        NewValue = item.OldValue
                    }).ToList()
                };

                return View(viewModel);
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
            catch (NotFoundException)
            {
                return NotFound();
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplyBulkPrices(UpdatePricesViewModel model)
        {
            try
            {
                var updatedCount = await _productService.ApplyBulkPriceUpdateAsync(
                    model.CategoryId,
                    model.TargetField,
                    (model.Items ?? new List<UpdatePriceItemViewModel>())
                        .Select(item => new BulkPriceUpdateValueDto
                        {
                            ProductId = item.ProductId,
                            NewValue = item.NewValue
                        })
                        .ToList());

                return Json(new { success = true, data = new { updatedCount } });
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is NotFoundException)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        public IActionResult Create()
        {
            return View(new CreateProductViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateProductViewModel viewModel)
        {
            if (!ModelState.IsValid)
                return View(viewModel);

            try
            {
                await _productService.CreateAsync(
                    name: viewModel.Name,
                    description: viewModel.Description,
                    standardListPrice: viewModel.StandardListPrice,
                    purchaseDiscountPercent: viewModel.PurchaseDiscountPercent,
                    salesDiscountPercent: viewModel.SalesDiscountPercent,
                    stockQuantity: viewModel.StockQuantity,
                    minStockLevel: viewModel.MinStockLevel,
                    unit: viewModel.Unit,
                    categoryId: viewModel.CategoryId,
                    isActive: viewModel.IsActive
                );

                TempData["Success"] = "Product created successfully";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating product");
                ModelState.AddModelError(string.Empty, "An error occurred while saving the product");
                return View(viewModel);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _productService.GetByIdAsync(id);
            if (product == null)
                return NotFound();

            var viewModel = new UpdateProductViewModel
            {
                Id = product.Id,
                Name = product.Name,
                Description = product.Description,
                StandardListPrice = product.StandardListPrice,
                PurchaseDiscountPercent = product.PurchaseDiscountPercent,
                SalesDiscountPercent = product.SalesDiscountPercent,
                StockQuantity = product.StockQuantity,
                MinStockLevel = product.MinStockLevel,
                Unit = product.Unit,
                CategoryId = product.CategoryId,
                CategoryPath = product.CategoryName,
                IsActive = product.IsActive
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, UpdateProductViewModel viewModel)
        {
            if (!ModelState.IsValid) return View(viewModel);

            await _productService.UpdateAsync(
                id: viewModel.Id,
                name: viewModel.Name,
                description: viewModel.Description,
                standardListPrice: viewModel.StandardListPrice,
                purchaseDiscountPercent: viewModel.PurchaseDiscountPercent,
                salesDiscountPercent: viewModel.SalesDiscountPercent,
                stockQuantity: viewModel.StockQuantity,
                minStockLevel: viewModel.MinStockLevel,
                unit: viewModel.Unit,
                categoryId: viewModel.CategoryId,
                isActive: viewModel.IsActive
            );

            TempData["Success"] = "تم تحديث المنتج بنجاح";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                await _productService.DeleteAsync(id, permanent: false);
                TempData["Success"] = "Product deleted successfully";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting product {ProductId}", id);
                TempData["Error"] = "Cannot delete product: related invoices exist";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
