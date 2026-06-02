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


        
    }
}
