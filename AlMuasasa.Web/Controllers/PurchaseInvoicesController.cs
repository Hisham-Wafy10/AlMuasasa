using AlMuasasa.Application.Features.Invoices.DTOs;
using AlMuasasa.Application.Features.Invoices.PurchaseInvoice;
using AlMuasasa.Domain.Common;
using AlMuasasa.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AlMuasasa.Web.Controllers
{
    public class PurchaseInvoicesController : BaseController
    {
        private readonly IPurchaseInvoiceService _purchaseService;
        private readonly IUnitOfWork _uow;

        public PurchaseInvoicesController(IPurchaseInvoiceService purchaseService, IUnitOfWork uow)
        {
            _purchaseService = purchaseService;
            _uow = uow;
        }

        [HttpGet]
        public IActionResult Create()
        {
            ViewBag.InvoiceTitle = "فاتورة مشتريات";
            var model = new InvoiceDto
            {
                Type = InvoiceType.Purchase,
                InvoiceDate = DateTime.Now
            };
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreatePurchaseInvoiceDto command)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            try
            {
                var invoiceId = await _purchaseService.CreateAsync(command);
                return Json(new
                {
                    success = true,
                    invoiceId = invoiceId,
                    previewUrl = Url.Action("Preview", "PurchaseInvoices", new { id = invoiceId })
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Preview(int id)
        {
            var invoice = await _uow.Invoices.GetByIdAsync(id);
            if (invoice is null) return NotFound();

            var items = await _uow.InvoiceItems.FindAsync(x => x.InvoiceId == id);

            string sName = "مورد نقدي";
            string sPhone = "---";
            if (invoice.ContactId.HasValue)
            {
                var supplier = await _uow.Suppliers.GetByIdAsync(invoice.ContactId.Value);
                if (supplier != null)
                {
                    sName = supplier.Name;
                    sPhone = supplier.PhoneNumber ?? "---";
                }
            }

            var dto = new InvoicePreviewDto
            {
                Id = invoice.Id,
                InvoiceDate = invoice.InvoiceDate,
                Status = invoice.Status,
                Type = invoice.Type,
                TotalAmount = invoice.TotalAmount,
                SubTotal = invoice.SubTotal,
                DiscountAmount = invoice.DiscountAmount,
                CustomerName = sName,
                CustomerPhone = sPhone,
                Items = items.Select(i => new InvoiceItemDto
                {
                    ProductName = i.Description,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    TotalPrice = i.TotalPrice
                }).ToList()
            };

            return View(dto);
        }

        

    }
}
