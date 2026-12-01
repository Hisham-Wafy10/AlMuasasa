using AlMuasasa.Application.Features.Customers;
using AlMuasasa.Web.Models.Customers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using AlMuasasa.Application.Common.Exceptions;

namespace AlMuasasa.Web.Controllers
{
    public class CustomersController : BaseController
    {
        private readonly ILogger<CustomersController> _logger;
        private readonly ICustomerService _customerService;

        public CustomersController(ILogger<CustomersController> logger, ICustomerService customerService)
        {
            _logger = logger;
            _customerService = customerService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var customers = await _customerService.GetAllAsync();

            var viewModel = new CustomerListViewModel
            {
                Customers = customers.Select(c => new CustomerViewModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    PhoneNumber = c.PhoneNumber,
                    Email = c.Email,
                    Address = c.Address,
                    CurrentBalance = c.CurrentDebt
                }).ToList()
            };

            return View(viewModel);
        }

        public async Task<IActionResult> AccountStatement(int id, DateTime? startDate = null, DateTime? endDate = null, int? clearanceId = null)
        {
            try
            {
                var statementDto = await _customerService.GetAccountStatementAsync(id, startDate, endDate, clearanceId: clearanceId);

                // تحويل الـ DTO المرجع من السيرفيس مباشرة إلى الـ ViewModel الخاص بالـ View
                var viewModel = new AccountStatementViewModel
                {
                    CustomerId = statementDto.CustomerId,
                    ClearanceId = statementDto.ClearanceId,
                    CustomerName = statementDto.CustomerName,
                   // CurrentBalance = statementDto.CurrentBalance,
                    StartDate = statementDto.StartDate,
                    EndDate = statementDto.EndDate,
                    OpeningBalance = statementDto.OpeningBalance,
                    TotalDebit = statementDto.TotalDebit,
                    TotalCredit = statementDto.TotalCredit,
                    ClosingBalance = statementDto.ClosingBalance,
                    Lines = statementDto.Items.Select(l => new AccountStatementLineItem
                    {
                        Date = l.Date,
                        Type = l.Type,
                        ReferenceId = (int?)l.Reference,
                        Description = l.Description,
                        TotalAmount = l.TotalAmount,       
                        PaidAmount = l.PaidAmount,          
                        RemainingAmount = l.RemainingAmount,
                        Debit = l.Debit,
                        Credit = l.Credit,
                        RunningBalance = l.RunningBalance,
                        Notes = l.Notes
                    }).ToList()
                };

                return View(viewModel);
            }
            catch (NotFoundException)
            {
                return NotFound();
            }
        }

        public async Task<IActionResult> AccountStatementPrint(int id, DateTime? startDate = null, DateTime? endDate = null, int? clearanceId = null)
        {
            try
            {
                var statement = await _customerService.GetAccountStatementAsync(id, startDate, endDate, clearanceId: clearanceId);
                return View(statement);
            }
            catch (NotFoundException)
            {
                return NotFound();
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SettleAccountStatement(int id)
        {
            try
            {
                await _customerService.SettleAccountStatementAsync(id);
                TempData["Success"] = "تمت تصفية الحساب وحفظ السجل بنجاح.";
            }
            catch (InvalidOperationException ex)
            {
                TempData["Error"] = ex.Message;
            }
            catch (NotFoundException)
            {
                return NotFound();
            }

            return RedirectToAction(nameof(AccountStatement), new { id });
        }

        [HttpGet]
        public async Task<IActionResult> StatementClearanceHistory(int id)
        {
            try
            {
                ViewBag.CustomerId = id;
                ViewBag.CustomerName = (await _customerService.GetByIdAsync(id)).Name;
                var clearances = await _customerService.GetStatementClearancesAsync(id);
                return View(clearances);
            }
            catch (NotFoundException)
            {
                return NotFound();
            }
        }

        [HttpGet]
        public async Task<IActionResult> ProcessPayment(int id)
        {
            try
            {
                await _customerService.GetByIdAsync(id); // للتحقق من وجود العميل

                var pendingInvoices = await _customerService.GetPendingInvoicesAsync(id);

                var viewModel = new ProcessPaymentViewModel
                {
                    CustomerId = id,
                    AvailableInvoices = pendingInvoices.Select(i => new SelectListItem
                    {
                        Value = i.Id.ToString(),
                        Text = $"فاتورة رقم {i.Id} (المتبقي: {i.RemainingAmount} ج.م)"
                    }).ToList()
                };

                return View(viewModel);
            }
            catch (NotFoundException)
            {
                return NotFound();
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessPayment(ProcessPaymentViewModel vm)
        {
            if (!ModelState.IsValid)
            {
                await PopulateAvailableInvoicesAsync(vm);
                return View(vm);
            }

            try
            {
               await _customerService.ProcessCustomerPaymentAsync(vm.CustomerId, vm.InvoiceId, vm.Amount, vm.Notes);
                return RedirectToAction(nameof(AccountStatement), new { id = vm.CustomerId });
            }
            catch (KeyNotFoundException ex)
            {
                ModelState.AddModelError(nameof(vm.InvoiceId), ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(nameof(vm.Amount), ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "حدث خطأ غير متوقع أثناء معالجة الدفع للعميل {CustomerId}", vm.CustomerId);
                ModelState.AddModelError("", "حدث خطأ داخلي أثناء حفظ البيانات.");
            }

            await PopulateAvailableInvoicesAsync(vm);
            return View(vm);
        }

        public IActionResult Create() => View(new CreateCustomerViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateCustomerViewModel viewModel)
        {
            if (!ModelState.IsValid) return View(viewModel);
            try
            {
                await _customerService.CreateAsync(
                    name: viewModel.Name,
                    phoneNumber: viewModel.PhoneNumber,
                    email: viewModel.Email,
                    address: viewModel.Address,
                    notes: viewModel.Notes,
                    openingDebt: viewModel.OpeningDebt
                );
                TempData["Success"] = "تم إنشاء العميل بنجاح";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating customer");
                ModelState.AddModelError("", "حدث خطأ أثناء الحفظ");
                return View(viewModel);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var customer = await _customerService.GetByIdAsync(id);
                return View(new CreateCustomerViewModel
                {
                    Id = customer.Id,
                    Name = customer.Name,
                    PhoneNumber = customer.PhoneNumber,
                    Email = customer.Email,
                    Address = customer.Address,
                    Notes = customer.Notes,
                    OpeningDebt = customer.CurrentDebt
                });
            }
            catch (NotFoundException)
            {
                return NotFound();
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, CreateCustomerViewModel viewModel)
        {
            if (id != viewModel.Id) return BadRequest();
            if (!ModelState.IsValid) return View(viewModel);

            try
            {
                await _customerService.UpdateAsync(
                    id: id,
                    name: viewModel.Name,
                    email: viewModel.Email,
                    phoneNumber: viewModel.PhoneNumber,
                    address: viewModel.Address,
                    notes: viewModel.Notes,
                    currentDebt: viewModel.OpeningDebt,
                    isActive: true
                );

                TempData["Success"] = "تم تحديث البيانات والرصيد بنجاح";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating customer {Id}", id);
                ModelState.AddModelError("", "حدث خطأ أثناء التحديث");
                return View(viewModel);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var customer = await _customerService.GetByIdAsync(id);
                return View(customer);
            }
            catch (NotFoundException)
            {
                return NotFound();
            }
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id, bool permanent = false)
        {
            try
            {
                await _customerService.DeleteAsync(id, permanent);
                TempData["Success"] = "تمت العملية بنجاح";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting customer {Id}", id);
                TempData["Error"] = ex.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        // دالة مساعدة لإعادة ملء قائمة الفواتير المتاحة عند حدوث أخطاء بالـ Validation
        private async Task PopulateAvailableInvoicesAsync(ProcessPaymentViewModel vm)
        {
            var pendingInvoices = await _customerService.GetAllAsync(default);
            vm.AvailableInvoices = pendingInvoices.Select(i => new SelectListItem
            {
                Value = i.Id.ToString(),
                Text = $"فاتورة رقم {i.Id} (المتبقي: {i.RemainingAmount} ج.م)"
            }).ToList();
        }
    }
}
