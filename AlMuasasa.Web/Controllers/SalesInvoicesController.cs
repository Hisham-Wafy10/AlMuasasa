using AlMuasasa.Application.Features.Invoices.DTOs;
using AlMuasasa.Application.Features.Invoices.SalesInvoice.CreateSalesInvoice;
using AlMuasasa.Domain.Common;
using AlMuasasa.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AlMuasasa.Web.Controllers
{
    public class SalesInvoicesController : BaseController
    {
        private readonly ISalesInvoiceService _salesInvoiceService;
        private readonly IUnitOfWork _uow;

        public SalesInvoicesController(ISalesInvoiceService salesInvoiceService, IUnitOfWork uow)
        {
            _salesInvoiceService = salesInvoiceService;
            _uow = uow;
        }

        [HttpGet]
        public IActionResult Create()
        {
            ViewBag.InvoiceTitle = "فاتورة مبيعات";
            var model = new InvoiceDto
            {
                Type = InvoiceType.Sales,
                InvoiceDate = DateTime.Now
            };
            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Create(
            [FromBody] CreateSalesInvoiceDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                var invoiceId = await _salesInvoiceService.CreateAsync(dto);

                return Json(new
                {
                    success = true,
                    invoiceId = invoiceId,
                    previewUrl = Url.Action("Preview", "SalesInvoices",
                                            new { id = invoiceId })
                });

            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }



        // بيرجع نفس فورم الـ Create، وبيمرر InvoiceId في الـ ViewBag
        // عشان الـ JS يعرف إنه في وضع تعديل ويجيب البيانات من GetInvoiceData
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var invoice = await _uow.Invoices.GetByIdAsync(id);
            if (invoice is null) return NotFound();

            if (invoice.Type != InvoiceType.Sales)
                return BadRequest("هذه الفاتورة ليست فاتورة مبيعات.");

            if (invoice.Status == InvoiceStatus.Finalized)
            {
                TempData["ErrorMessage"] = "لا يمكن تعديل فاتورة نهائية.";
                return RedirectToAction("Preview", new { id });
            }

            ViewBag.InvoiceTitle = "تعديل فاتورة مبيعات";
            ViewBag.InvoiceId = id;
            ViewBag.InvoiceType = "Sales"; // ⚠️ كانت ناقصة - ده سبب أساسي محتمل

            var model = new InvoiceDto
            {
                Type = InvoiceType.Sales,
                InvoiceDate = invoice.CreatedAt
            };
            return View("Create", model);
        }


        [HttpPost]
        public async Task<IActionResult> Update(int id, [FromBody] CreateSalesInvoiceDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                await _salesInvoiceService.UpdateAsync(id, dto);
                return Json(new
                {
                    success = true,
                    invoiceId = id,
                    previewUrl = Url.Action("Preview", "SalesInvoices", new { id })
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }


        // Endpoint بيرجع كل بيانات الفاتورة عشان الـ JS يملي بيها الفورم
        [HttpGet]
        public async Task<IActionResult> GetInvoiceData(int id)
        {
            var invoice = await _uow.Invoices.GetByIdAsync(id);
            if (invoice is null) return NotFound();

            if (invoice.Type != InvoiceType.Sales)
                return BadRequest("هذه الفاتورة ليست فاتورة مبيعات.");

            var items = await _uow.InvoiceItems.FindAsync(x => x.InvoiceId == id);

            string customerName = "";
            string customerPhone = "";
            if (invoice.CustomerId.HasValue)
            {
                var customer = await _uow.Customers.GetByIdAsync(invoice.CustomerId.Value);
                if (customer != null)
                {
                    customerName = customer.Name ?? "";
                    customerPhone = customer.PhoneNumber ?? "";
                }
            }

            return Json(new
            {
                success = true,
                invoiceId = invoice.Id,
                customerName,
                customerPhone,
                paymentType = (int)invoice.PaymentType,
                status = (int)invoice.Status,
                paidAmount = invoice.PaidAmount,
                items = items.Select(i => new
                {
                    productId = i.ProductId,
                    productName = i.Description,
                    quantity = i.Quantity,
                    unitPrice = i.UnitPrice,
                    discountPct = i.DiscountPercentage
                }).ToList()
            });
        }



    }
}
