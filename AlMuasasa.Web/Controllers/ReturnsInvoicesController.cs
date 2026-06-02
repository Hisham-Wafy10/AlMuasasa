using Microsoft.AspNetCore.Mvc;
using AlMuasasa.Application.Features.Invoices.ReturnInvoice;
using AlMuasasa.Application.Features.Invoices.DTOs;
using AlMuasasa.Domain.Interfaces;
using AlMuasasa.Domain.Common;

namespace AlMuasasa.Web.Controllers
{ 
    public class ReturnInvoicesController : BaseController
    {
        private readonly IReturnInvoiceService _returnService;
        private readonly IUnitOfWork _uow;

        public ReturnInvoicesController(IReturnInvoiceService returnService, IUnitOfWork uow)
        {
            _returnService = returnService;
            _uow = uow;
        }


        [HttpGet]
        public async Task<IActionResult> Create(int? parentInvoiceId)
        {
            ViewBag.InvoiceTitle = "إنشاء فاتورة مرتجع";

            var model = new InvoiceDto
            {
                Type = InvoiceType.Return,
                InvoiceDate = DateTime.Now
            };

            if (parentInvoiceId.HasValue)
            {
                var parentInvoice = await _uow.Invoices.GetByIdAsync(parentInvoiceId.Value);
                if (parentInvoice != null)
                {
                    ViewBag.ParentInvoiceNumber = parentInvoice.Id;
                    model.ParentInvoiceId = parentInvoice.Id;
                }
            }

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateReturnInvoiceDto command)
        {
            if (command == null)
                return Json(new { success = false, message = "فشل استلام بيانات الفاتورة، تأكد من الصيغة المرسلة." });

            if (!command.ParentInvoiceId.HasValue || command.ParentInvoiceId == 0)
            {
                return Json(new { success = false, message = "يجب تحديد الفاتورة الأصلية." });
            }

            try
            {
                var invoiceId = await _returnService.CreateAsync(command);
                return Json(new
                {
                    success = true,
                    invoiceId = invoiceId,
                    previewUrl = Url.Action("Preview", "ReturnInvoices", new { id = invoiceId })
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}
