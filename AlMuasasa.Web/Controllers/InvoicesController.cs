using AlMuasasa.Application.Features.Invoices;
using AlMuasasa.Application.Features.Invoices.DeleteInvoices;
using AlMuasasa.Application.Features.Invoices.DTOs;
using AlMuasasa.Application.Features.Invoices.InvoicesIndex;
using AlMuasasa.Domain.Common;
using AlMuasasa.Domain.Entities;
using AlMuasasa.Domain.Interfaces;
using AlMuasasa.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlMuasasa.Web.Controllers
{
    
    public class InvoicesController : BaseController
    {
        private readonly IUnitOfWork _uow;
        private readonly ApplicationDbContext _context;
        private readonly IInvoiceSearchService _searchService;
        private readonly IInvoiceFinalizeService _finalizeService;
        private readonly IInvoiceDeleteService _deleteService;
        
        public InvoicesController(IUnitOfWork uow, ApplicationDbContext context, IInvoiceSearchService searchService, IInvoiceFinalizeService finalizeService, IInvoiceDeleteService deleteService)
        {
            _uow = uow;
            _context = context;
            _searchService = searchService;
            _finalizeService = finalizeService;
            _deleteService = deleteService;
           
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = await _searchService.SearchAsync(new SearchInvoicesDto { SearchTerm = "" });
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> SearchLive(string term)
        {
            var results = await _searchService.SearchAsync(new SearchInvoicesDto { SearchTerm = term });
            return Json(results);
        }

        [HttpGet]
        public async Task<IActionResult> Preview(int id)
        {
            var invoice = await _uow.Invoices.GetByIdAsync(id);
            if (invoice is null) return NotFound();

            var customer = invoice.CustomerId.HasValue
                ? await _uow.Customers.GetByIdAsync(invoice.CustomerId.Value)
                : null;

            var supplier = invoice.SupplierId.HasValue
                ? await _uow.Suppliers.GetByIdAsync(invoice.SupplierId.Value)
                : null;

            var items = await _context.Set<InvoiceItem>()
                .Include(i => i.Product)
                .Where(x => x.InvoiceId == id)
                .ToListAsync();

            var payments = await _context.Set<Payment>()
                .Where(p => p.InvoiceId == id)
                .OrderByDescending(p => p.PaymentDate)
                .ToListAsync();

            var store = (await _uow.StoreSettings.GetAllAsync()).FirstOrDefault();

            var dto = new InvoicePreviewDto
            {
                Id = invoice.Id,
                InvoiceDate = invoice.InvoiceDate,
                DueDate = invoice.DueDate,
                Status = invoice.Status,
                Type = invoice.Type,
                PaymentType = invoice.PaymentType,
                Notes = invoice.Notes,
                TotalAmount = invoice.TotalAmount,
                SubTotal = invoice.SubTotal,
                DiscountAmount = invoice.DiscountAmount,
                TaxAmount = invoice.TaxAmount,
                PaidAmount = invoice.PaidAmount,
                ParentInvoiceId = invoice.ParentInvoiceId,

                CustomerName = customer?.Name,
                CustomerPhone = customer?.PhoneNumber,

                SupplierName = supplier?.Name ?? supplier?.CompanyName,
                SupplierPhone = supplier?.PhoneNumber,

                StoreName = store?.StoreName ?? "معرض الاخوة للادوات الصحية",
                StorePhone = store?.StorePhone ?? "0111382186",
                StoreAddress = store?.Address ?? "العنوان غير محدد",
                CashierName = store?.CashierName ?? "-",
                StoreTypeLabel = store?.StoreType.ToString() ?? "عام",

                Items = items.Select(i => new AlMuasasa.Application.Features.Invoices.DTOs.InvoiceItemDto
                {
                    ProductId = i.ProductId,
                    ProductName = i.Product?.Name ?? "--",
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    TotalPrice = i.TotalPrice,
                    DiscountAmount = i.DiscountPercentage,
                    DiscountPct = i.DiscountPercentage
                }).ToList(),

                Payments = payments.Select(p => new PaymentDto
                {
                    Id = p.Id,
                    Amount = p.Amount,
                    PaymentDate = p.PaymentDate,
                    Notes = p.Notes
                }).ToList()
            };

            return View(dto);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var invoice = await _uow.Invoices.GetByIdAsync(id);
            if (invoice is null) return NotFound();

            var customer = invoice.CustomerId.HasValue
                ? await _uow.Customers.GetByIdAsync(invoice.CustomerId.Value)
                : null;

            var supplier = invoice.SupplierId.HasValue
                ? await _uow.Suppliers.GetByIdAsync(invoice.SupplierId.Value)
                : null;

            var items = await _context.Set<InvoiceItem>()
                .Include(i => i.Product)
                .Where(x => x.InvoiceId == id)
                .ToListAsync();

            var payments = await _context.Set<Payment>()
                .Where(p => p.InvoiceId == id)
                .OrderByDescending(p => p.PaymentDate)
                .ToListAsync();

            var store = (await _uow.StoreSettings.GetAllAsync()).FirstOrDefault();

            var dto = new InvoicePreviewDto
            {
                Id = invoice.Id,
                InvoiceDate = invoice.InvoiceDate,
                DueDate = invoice.DueDate,
                Status = invoice.Status,
                Type = invoice.Type,
                PaymentType = invoice.PaymentType,
                Notes = invoice.Notes,
                TotalAmount = invoice.TotalAmount,
                SubTotal = invoice.SubTotal,
                DiscountAmount = invoice.DiscountAmount,
                TaxAmount = invoice.TaxAmount,
                PaidAmount = invoice.PaidAmount,
                ParentInvoiceId = invoice.ParentInvoiceId,

                CustomerName = customer?.Name,
                CustomerPhone = customer?.PhoneNumber,

                SupplierName = supplier?.Name ?? supplier?.CompanyName,
                SupplierPhone = supplier?.PhoneNumber,

                StoreName = store?.StoreName ?? "معرض الاخوة للادوات الصحية",
                StorePhone = store?.StorePhone ?? "0111382186",
                StoreAddress = store?.Address ?? "العنوان غير محدد",
                CashierName = store?.CashierName ?? "-",
                StoreTypeLabel = store?.StoreType.ToString() ?? "عام",

                Items = items.Select(i => new AlMuasasa.Application.Features.Invoices.DTOs.InvoiceItemDto
                {
                    ProductId = i.ProductId,
                    ProductName = i.Product?.Name ?? "--",
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    TotalPrice = i.TotalPrice,
                    DiscountAmount = i.DiscountPercentage,
                    DiscountPct = i.DiscountPercentage
                }).ToList(),

                Payments = payments.Select(p => new PaymentDto
                {
                    Id = p.Id,
                    Amount = p.Amount,
                    PaymentDate = p.PaymentDate,
                    Notes = p.Notes
                }).ToList()
            };

            return View(dto);
        }

        [HttpGet]
        public async Task<IActionResult> GetInvoiceByNumber(int invoiceNumber)
        {
            if (invoiceNumber <= 0)
                return Json(new { success = false, message = "برجاء إدخال رقم فاتورة صحيح" });

            var invoice = await _context.Invoices
                .FirstOrDefaultAsync(i => i.Id == invoiceNumber);

            if (invoice == null)
                return Json(new { success = false, message = "عذراً، الفاتورة غير موجودة" });

            if (invoice.Status != InvoiceStatus.Finalized)
                return Json(new { success = false, message = "هذه الفاتورة لا تزال مسودة، لا يمكن عمل مرتجع عليها" });

            var items = await _context.Set<InvoiceItem>()
                .Include(i => i.Product)
                .Where(x => x.InvoiceId == invoice.Id)
                .ToListAsync();

            var customer = invoice.CustomerId.HasValue
                ? await _uow.Customers.GetByIdAsync(invoice.CustomerId.Value)
                : null;

            var result = new
            {
                success = true,
               
                customerName = customer?.Name ?? "---",
                customerPhone = customer?.PhoneNumber ?? "-",
                invoiceType = invoice.Type.ToString(),
                InvoiceId = invoice.Id,
                paymentType = (int)invoice.Status,
                items = items.Select(i => new
                {
                    productId = i.ProductId,
                    productName = i.Product?.Name ?? "صنف غير معروف",
                    quantity = i.Quantity,
                    unitPrice = i.UnitPrice,
                    discountPct = i.DiscountPercentage
                })
            };

            return Json(result);
        }

        [HttpPost]
        public async Task<IActionResult> Finalize([FromBody] FinalizeInvoiceRequest request)
        {
            try
            {
                var dto = new FinalizeInvoiceDto
                {
                    InvoiceId = request.InvoiceId,
                    PaidAmount = request.PaidAmount
                };

                await _finalizeService.FinalizeAsync(dto);
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        public class FinalizeInvoiceRequest
        {
            public int InvoiceId { get; set; }
            public decimal PaidAmount { get; set; }
        }


       
        [HttpGet]
        public async Task<IActionResult> GetInvoiceForEdit(int id)
        {
            var invoice = (await _uow.Invoices.FindAsync(x => x.Id == id)).FirstOrDefault();
            if (invoice is null) return Json(new { success = false, message = "الفاتورة غير موجودة." });
            if (invoice.Status != InvoiceStatus.Draft) return Json(new { success = false, message = "لا يمكن تعديل فاتورة غير مسودة." });

            var items = await _uow.InvoiceItems.FindAsync(x => x.InvoiceId == id);
            var customer = invoice.CustomerId.HasValue ? await _uow.Customers.GetByIdAsync(invoice.CustomerId.Value) : null;
            var supplier = invoice.SupplierId.HasValue ? await _uow.Suppliers.GetByIdAsync(invoice.SupplierId.Value) : null;

            return Json(new
            {
                success = true,
                customerName = customer?.Name,
                customerPhone = customer?.PhoneNumber,
                supplierName = supplier?.Name ?? supplier?.CompanyName,
                supplierPhone = supplier?.PhoneNumber,
                paymentType = (int)invoice.PaymentType,
                invoiceType = invoice.Type.ToString(),
                invoiceDate = invoice.InvoiceDate.ToString("yyyy-MM-dd HH:mm"),
                items = items.Select(i => new {
                    productId = i.ProductId,
                    productName = i.Product?.Name ?? i.Description,
                    quantity = i.Quantity,
                    unitPrice = i.UnitPrice,
                    discountPct = i.DiscountPercentage
                }).ToList()
            });
        }

        

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var invoice = (await _uow.Invoices.FindAsync(x => x.Id == id)).FirstOrDefault();
            if (invoice is null) return NotFound();
            return View(invoice);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var result = await _deleteService.DeleteAsync(id);
                return Json(new { success = result, message = "تم حذف الفاتورة بنجاح." });
            }
            catch (InvalidOperationException ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "حدث خطأ غير متوقع أثناء الحذف." });
            }
        }
    }
}
